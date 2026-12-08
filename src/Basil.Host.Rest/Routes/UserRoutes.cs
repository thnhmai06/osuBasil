using System.ComponentModel;
using Basil.Application.Sessions.Messages;
using Basil.Application.Users.Registry;
using Basil.Application.Users;
using System.Text;
using Basil.Application.Sessions.Persistence;
using Basil.Application.Shared.Paging;
using Basil.Application.Shared.Settings;
using Basil.Application.Users.Messages;
using Basil.Application.Users.Persistence;
using Basil.Domain.Content;
using Basil.Domain.Game;
using Basil.Domain.Sessions;
using Basil.Domain.Users;
using Basil.Gateway.Limits;
using Basil.Host.Rest.Http;
using Basil.Host.Rest.Sse;
using Basil.Host.Shared.Http;
using Basil.Host.Shared.Views;
using Basil.Shared.Structures.Cryptography;
using Mediator;
using Session = Basil.Application.Sessions.Objects.Session;

namespace Basil.Host.Rest.Routes;

internal static class UserRoutes
{
	public static void MapUsers(this RouteGroupBuilder v1)
	{
		var users = v1.MapGroup("/users").WithTags("Users");
		var token = users.MapGroup("");

		users.MapGet("/{id:int}", GetAsync).Returns<UserView>().Fails(RestErrors.NoSuchUser)
			.WithSummary("Get User")
			.WithDescription("""
			                 Shows a user with their standing: privileges, silence and rank in each game mode.

			                 **Special Cases**
			                 - A deleted user does not exist for this route.
			                 """);

		token.MapSpectate();
		token.MapGet("/", SearchAsync).Admitted(WorkClass.Listing).ReturnsList<UserView>()
			.WithSummary("Search Users")
			.WithDescription("""
			                 Finds users by name, country, privilege, rank and deletion state.

			                 **Business Rules**
			                 - Deleted users are listed only for a caller with the Moderator privilege.
			                 """);
		token.MapPost("/", CreateAsync).Takes<CreateUserRequest>().Returns<UserView>(201)
			.Refuses(UserActionResult.Denied, UserActionResult.PlayerRequired, UserActionResult.PasswordTooShort,
				UserActionResult.NameTaken)
			.Fails(RestErrors.UsernameAndPasswordRequired).Throws<InvalidUserNameException>()
			.WithSummary("Create User")
			.WithDescription("""
			                 Creates a user from the API; users do not sign themselves up here.

			                 **Business Rules**
			                 - Only a Moderator can create a user; giving the new user a staff privilege (Moderator, Developer, Tournament or Owner) also needs the Owner privilege.
			                 - `privileges` must include Player; left out, the user is a plain player.

			                 **Special Cases**
			                 - A `country` that is not a two-letter code is ignored.
			                 """);
		token.MapPatch("/{id:int}", PatchAsync).Takes<PatchUserRequest>().Returns<UserView>()
			.Refuses(UserActionResult.Denied, UserActionResult.NotOutranking, UserActionResult.SystemAccount,
				UserActionResult.NotFound, UserActionResult.Locked, UserActionResult.NotSelf,
				UserActionResult.PlayerRequired, UserActionResult.InvalidRank, UserActionResult.NameTaken)
			.Fails(RestErrors.NothingToChange, RestErrors.CountryInvalid, RestErrors.NoSuchUser)
			.Throws<InvalidUserNameException>()
			.WithSummary("Update User")
			.WithDescription("""
			                 Changes the profile, privileges or ranks of a user; only the fields sent change.

			                 **Business Rules**
			                 - A user can change their own name and country, and a Moderator can change those of any user; on a staff account (BasilBot included) the caller also needs the Owner privilege.
			                 - Name and country cannot be changed while the profiles are locked, except by a Moderator.
			                 - `away` and `pmPrivate` can be changed by the user alone, and an empty `away` clears the away message.
			                 - Granting or removing Supporter needs the Moderator privilege; granting or removing Moderator, Developer, Tournament or Owner needs the Owner privilege. On a staff account (BasilBot included) the caller also needs the Owner privilege, and Player cannot be removed.
			                 - Changing `ranks` needs the Moderator privilege (and Owner on a staff account) and works on any user except BasilBot. A mode left out keeps its rank, 0 makes the game show no rank, and two users may hold the same rank.
			                 """);
		token.MapPut("/{id:int}/password", PasswordAsync).Takes<PasswordRequest>()
			.Refuses(UserActionResult.Locked, UserActionResult.Denied, UserActionResult.NotFound,
				UserActionResult.SystemAccount, UserActionResult.NotOutranking, UserActionResult.PasswordTooShort,
				UserActionResult.WrongPassword)
			.Fails(RestErrors.NewPasswordRequired)
			.WithSummary("Update User Password")
			.WithDescription("""
			                 Replaces the password of a user.

			                 **Business Rules**
			                 - A user changes their own password with the current one; a Moderator changes the password of a user without it; on a staff account the caller also needs the Owner privilege.
			                 - While the profiles are locked, only a Moderator can change a password.

			                 **Side Effects**
			                 - Changing one's own password closes every other session of the user; with `includeCurrent` the calling session is closed too.
			                 - Changing another user's password closes every session of that user.
			                 - Changing the password is what keeps an osu! client out: closing its session only disconnects it, and it can sign in again.
			                 """);
		token.MapDelete("/{id:int}", DeleteAsync)
			.Refuses(UserActionResult.Denied, UserActionResult.NotFound, UserActionResult.SystemAccount,
				UserActionResult.NotOutranking)
			.WithSummary("Delete User")
			.WithDescription("""
			                 Deletes a user.

			                 **Business Rules**
			                 - Only a Moderator can delete a user; deleting a staff account also needs the Owner privilege.

			                 **Side Effects**
			                 - Every session of the user ends.
			                 - The record of the user is kept, with only the Player privilege.
			                 """);
		token.MapPut("/{id:int}/avatar", PutAvatarAsync).Admitted(WorkClass.Upload).DisableAntiforgery()
			.TakesForm(new FormField("file", "The picture: a PNG or JPEG within the size and pixel limits of avatars.",
				true, true))
			.Refuses(UserActionResult.Locked, UserActionResult.Denied, UserActionResult.NotFound,
				UserActionResult.NotOutranking)
			.Fails(RestErrors.FormRequired, RestErrors.AvatarTooLarge, RestErrors.FileFieldMissing)
			.Throws<UploadTooLargeException>().Throws<InvalidImageException>()
			.Throws<ImageDimensionsTooLargeException>()
			.WithSummary("Upload User Avatar")
			.WithDescription("""
			                 Sets the picture of a user.

			                 **Business Rules**
			                 - A user can change their own avatar, and a Moderator can change that of any user; on a staff account (BasilBot included) the caller also needs the Owner privilege.
			                 - While the profiles are locked, only a Moderator can change an avatar.

			                 **Constraints**
			                 - The picture is a PNG, JPEG, GIF or WebP within the size and pixel limits of avatars. A file over the size limit is cut off while it is sent, and content that is not a picture closes the connection.
			                 """);
		token.MapDelete("/{id:int}/avatar", DeleteAvatarAsync)
			.Refuses(UserActionResult.Locked, UserActionResult.Denied, UserActionResult.NotFound,
				UserActionResult.NotOutranking)
			.WithSummary("Delete User Avatar")
			.WithDescription("""
			                 Removes the picture of a user, who falls back to the default picture.

			                 **Business Rules**
			                 - The same rules as uploading an avatar apply, including the profile lock.

			                 **Special Cases**
			                 - A user without a picture of their own has nothing to delete.
			                 """);

		token.MapGet("/{id:int}/sessions", ListSessionsAsync).Admitted(WorkClass.Listing)
			.ReturnsList<SessionView>()
			.Refuses(UserActionResult.Denied, UserActionResult.NotFound, UserActionResult.NotOutranking,
				UserActionResult.SystemAccount)
			.Fails(RestErrors.SessionStateInvalid)
			.WithSummary("List User Sessions")
			.WithDescription("""
			                 Lists the sessions of a user, filtered by state and type.

			                 **Business Rules**
			                 - A user reads their own sessions; a Moderator reads those of another user; on a staff account the caller also needs the Owner privilege.
			                 """);
		token.MapGet("/{id:int}/sessions/{sid:long}", GetSessionAsync)
			.Returns<SessionView>()
			.Refuses(UserActionResult.Denied, UserActionResult.NotFound, UserActionResult.NotOutranking,
				UserActionResult.SystemAccount)
			.WithSummary("Get User Session")
			.WithDescription("""
			                 Shows one session of a user.

			                 **Business Rules**
			                 - A user reads their own sessions; a Moderator reads those of another user; on a staff account the caller also needs the Owner privilege.
			                 """);
		token.MapDelete("/{id:int}/sessions/{sid:long}", CloseSessionAsync)
			.Refuses(UserActionResult.Denied, UserActionResult.NotFound, UserActionResult.NotOutranking,
				UserActionResult.SystemAccount)
			.WithSummary("Delete User Session")
			.WithDescription("""
			                 Closes one session of a user.

			                 **Business Rules**
			                 - A user closes their own sessions; a Moderator closes those of another user; on a staff account the caller also needs the Owner privilege.

			                 **Side Effects**
			                 - Closing an osu! session only disconnects the client, which can sign in again with the password; change the password to keep it out.
			                 """);
		token.MapDelete("/{id:int}/sessions", CloseSessionsAsync).TakesOptional<CloseSessionsRequest>()
			.Refuses(UserActionResult.Denied, UserActionResult.NotFound, UserActionResult.NotOutranking,
				UserActionResult.SystemAccount)
			.WithSummary("Delete User Sessions")
			.WithDescription("""
			                 Closes every session of a user.

			                 **Business Rules**
			                 - A user closes their own sessions; a Moderator closes those of another user; on a staff account the caller also needs the Owner privilege.

			                 **Special Cases**
			                 - Without a body, the calling session stays open.
			                 """);

		token.MapGet("/{id:int}/friends", FriendsAsync).Admitted(WorkClass.Listing)
			.Returns<IReadOnlyList<UserRef>>().Refuses(UserActionResult.NotSelf, UserActionResult.NotFound)
			.WithSummary("List User Friends")
			.WithDescription("Lists the friends of a user; only that user can read the list.");
		token.MapPut("/{id:int}/friends/{otherId:int}", (HttpContext c,
				[Description("The id of the account.")] int id,
				[Description("The id of the account to add as a friend.")] int otherId) =>
				RelationAsync(c, new AddFriend(c.Session(), id, otherId)))
			.Refuses(UserActionResult.NotSelf, UserActionResult.NotFound, UserActionResult.Self)
			.WithSummary("Add User Friend")
			.WithDescription("Adds a user to one's own friends; only the user can do this, and not for themselves.");
		token.MapDelete("/{id:int}/friends/{otherId:int}", (HttpContext c,
				[Description("The id of the account.")] int id,
				[Description("The id of the friend to remove.")] int otherId) =>
				RelationAsync(c, new RemoveFriend(c.Session(), id, otherId)))
			.Refuses(UserActionResult.NotSelf, UserActionResult.NotFound, UserActionResult.Self,
				UserActionResult.SystemAccount)
			.WithSummary("Remove User Friend")
			.WithDescription("Removes a user from one's own friends; only the user can do this.");
		token.MapGet("/{id:int}/blocks", BlocksAsync).Admitted(WorkClass.Listing)
			.Returns<IReadOnlyList<UserRef>>().Refuses(UserActionResult.NotSelf, UserActionResult.NotFound)
			.WithSummary("List User Blocks")
			.WithDescription("Lists the users a user has blocked; only that user can read the list.");
		token.MapPut("/{id:int}/blocks/{otherId:int}", (HttpContext c,
				[Description("The id of the account.")] int id,
				[Description("The id of the account to block.")] int otherId) =>
				RelationAsync(c, new BlockUser(c.Session(), id, otherId)))
			.Refuses(UserActionResult.NotSelf, UserActionResult.NotFound, UserActionResult.Self,
				UserActionResult.SystemAccount)
			.WithSummary("Add User Block")
			.WithDescription("Blocks a user for one's own account; only the user can do this, and not for themselves.");
		token.MapDelete("/{id:int}/blocks/{otherId:int}", (HttpContext c,
				[Description("The id of the account.")] int id,
				[Description("The id of the blocked account to unblock.")] int otherId) =>
				RelationAsync(c, new UnblockUser(c.Session(), id, otherId)))
			.Refuses(UserActionResult.NotSelf, UserActionResult.NotFound, UserActionResult.Self)
			.WithSummary("Remove User Block")
			.WithDescription("Unblocks a user for one's own account; only the user can do this.");

		token.MapPut("/{id:int}/silence", SilenceAsync)
			.Takes<SilenceRequest>()
			.Refuses(UserActionResult.Denied, UserActionResult.NotFound, UserActionResult.SystemAccount,
				UserActionResult.NotOutranking)
			.Throws<InvalidSilenceException>()
			.WithSummary("Silence User")
			.WithDescription("""
			                 Silences a user until a given time.

			                 **Business Rules**
			                 - Only a Moderator can do this, and on a staff account the caller also needs the Owner privilege. `endsAt` must be in the future.

			                 **Side Effects**
			                 - A silenced user cannot post chat messages and receives no private messages until the silence ends.
			                 """);
		token.MapDelete("/{id:int}/silence", UnsilenceAsync)
			.Refuses(UserActionResult.Denied, UserActionResult.NotFound, UserActionResult.SystemAccount,
				UserActionResult.NotOutranking)
			.WithSummary("Unsilence User")
			.WithDescription("""
			                 Ends the silence of a user at once.

			                 **Business Rules**
			                 - Only a Moderator can do this, and on a staff account the caller also needs the Owner privilege.
			                 """);
	}

	/// <param name="id">The id of the account.</param>
	internal static async Task<IResult> GetAsync(int id, ISender sender, CancellationToken ct)
	{
		var record = await sender.Send(new GetUser(id), ct);
		return record is null
			? Api.Error(RestErrors.NoSuchUser)
			: Api.Ok((await UserView.OfAsync(sender, [record], ct))[0]);
	}

	/// <param name="query">Free text matched against the account name, plus <c>mode:</c> with <c>standard</c>, <c>taiko</c>, <c>catch</c> or <c>mania</c> for the mode whose rank <c>rank</c> compares, <c>country:</c> with two-letter codes, <c>privilege:</c> with privilege names, <c>deleted:</c> with <c>yes</c> or <c>no</c>, and <c>rank</c> compared with <c>:</c>, <c>&lt;</c>, <c>&lt;=</c>, <c>&gt;</c> or <c>&gt;=</c> and a number.</param>
	internal static async Task<IResult> SearchAsync(HttpContext context, string? query, int? offset, int? limit,
		ISender sender, CancellationToken ct)
	{
		var (page, error) = Targets.Paging(offset, limit);
		if (error is not null) return error;

		var found = await sender.Send(new SearchUsers(context.Session(), UserQuery.Parse(query ?? string.Empty),
			page!), ct);
		return Api.Paged(
			new Page<UserView>(await UserView.OfAsync(sender, found.Items, ct), found.HasNext),
			page!);
	}

	internal static async Task<IResult> CreateAsync(HttpContext context, ISender sender)
	{
		if (await context.Sender().Send(new MayCreateAccount(context.Session()), context.RequestAborted) is
		    var may and not UserActionResult.Ok)
			return may.Refusal();

		var (request, refused) = await context.ReadBodyAsync<CreateUserRequest>();
		if (refused is not null) return refused;

		if (string.IsNullOrWhiteSpace(request!.Username) || string.IsNullOrEmpty(request.Password))
			return Api.Error(RestErrors.UsernameAndPasswordRequired);

		var data = new UserData { Name = request.Username };
		if (Targets.ParseCountry(request.Country) is { } country) data.Country = country;

		var (record, result) = await context.Sender().Send(new CreateAccount(context.Session(), data,
			request.Password, request.Privileges), context.RequestAborted);
		return result == UserActionResult.Ok
			? Api.Created((await UserView.OfAsync(sender, [record!], context.RequestAborted))[0])
			: result.Refusal();
	}

	/// <param name="id">The id of the account.</param>
	internal static async Task<IResult> PatchAsync(HttpContext context, int id, ISender sender)
	{
		if (await sender.Send(new MayUpdateUser(context.Session(), id), context.RequestAborted) is
		    var may and not UserActionResult.Ok)
			return may.Refusal();

		var (request, refused) = await context.ReadBodyAsync<PatchUserRequest>();
		if (refused is not null) return refused;

		if (request is { Name: null, Country: null, Away: null, PmPrivate: null, Privileges: null, Ranks: null })
			return Api.Error(RestErrors.NothingToChange);

		var country = Targets.ParseCountry(request!.Country);
		if (request.Country is not null && country is null) return Api.Error(RestErrors.CountryInvalid);

		var ct = context.RequestAborted;
		var result = await sender.Send(new UpdateUser(context.Session(), id,
			new UserChange(request.Name, country, request.Away, request.PmPrivate, request.Privileges, request.Ranks)), ct);
		if (result != UserActionResult.Ok) return result.Refusal();

		var record = await sender.Send(new GetUser(id), ct);
		return record is null
			? Api.Error(RestErrors.NoSuchUser)
			: Api.Ok((await UserView.OfAsync(sender, [record], ct))[0], "Updated successfully");
	}

	/// <param name="id">The id of the account.</param>
	internal static async Task<IResult> PasswordAsync(HttpContext context, int id)
	{
		if (await context.Sender().Send(new MayChangeUserPassword(context.Session(), id), context.RequestAborted) is
		    var may and not UserActionResult.Ok)
			return may.Refusal();

		var (request, refused) = await context.ReadBodyAsync<PasswordRequest>();
		if (refused is not null) return refused;

		if (string.IsNullOrEmpty(request!.New)) return Api.Error(RestErrors.NewPasswordRequired);
		var target = id;

		var current = request.Current is null ? (Md5Hash?)null : new Md5Hash(Encoding.UTF8.GetBytes(request.Current));
		return (await context.Sender().Send(new ChangeUserPassword(context.Session(), target,
				request.New, current, request.IncludeCurrent ?? false),
			context.RequestAborted)).Answer();
	}

	/// <param name="id">The id of the account.</param>
	internal static async Task<IResult> DeleteAsync(HttpContext context, int id)
	{
		return (await context.Sender().Send(new DeleteUser(context.Session(), id),
			context.RequestAborted)).Answer();
	}

	/// <param name="id">The id of the account.</param>
	internal static async Task<IResult> PutAvatarAsync(HttpContext context, int id, ISender sender)
	{
		if (!context.Request.HasFormContentType) return Api.Error(RestErrors.FormRequired);

		var ct = context.RequestAborted;
		var session = context.Session();
		var limit = (await sender.Send(new ReadSettings(), ct)).Uploads.AvatarMaxSize;
		if (!UploadRequest.Accept(context, limit))
			return Api.Error(RestErrors.AvatarTooLarge);

		var early = await sender.Send(new MaySetUserAvatar(session, id), ct);
		if (early != UserActionResult.Ok) return early.Refusal();

		return await UploadRequest.GuardAsync(context, "PUT /v1/users/{id}/avatar", $"user {session.Record.Id}",
			async () =>
			{
				await using var form = await UploadForm.ReadAsync(context, "file", UploadSignature.Image, limit, [],
					false, ct);
				if (form.File is null) return Api.Error(RestErrors.FileFieldMissing);

				return (await sender.Send(new SetUserAvatar(session, id, form.File), ct)).Answer();
			});
	}

	/// <param name="id">The id of the account.</param>
	internal static async Task<IResult> DeleteAvatarAsync(HttpContext context, int id)
	{
		return (await context.Sender().Send(new RemoveUserAvatar(context.Session(), id),
			context.RequestAborted)).Answer();
	}

	/// <param name="id">The id of the account.</param>
	/// <param name="state">Which sessions to list: <c>all</c> (the default), <c>online</c> or <c>offline</c>.</param>
	/// <param name="types">The sum of the session types wanted: 1 for the osu! client, 2 for the tourney client, 4 for IRC and 8 for the API; every type when absent.</param>
	internal static async Task<IResult> ListSessionsAsync(HttpContext context, int id, string? state, int? types,
		int? offset, int? limit)
	{
		var (page, error) = Targets.Paging(offset, limit);
		if (error is not null) return error;

		var sessionState = (state ?? "all").ToLowerInvariant() switch
		{
			"all" => (SessionFilter?)SessionFilter.Any,
			"online" => SessionFilter.Active,
			"offline" => SessionFilter.Ended,
			_ => null
		};
		if (sessionState is null) return Api.Error(RestErrors.SessionStateInvalid);

		var kinds = types is null
			? null
			: Enum.GetValues<SessionType>().Where(t => (types.Value & (int)t) != 0).ToList();
		var target = id;

		var (result, sessions) =
			await context.Sender().Send(
				new ListUserSessions(context.Session(), target, page!, sessionState.Value, kinds),
				context.RequestAborted);
		if (result != UserActionResult.Ok) return result.Refusal();

		return Api.Paged(new Page<SessionView>([.. sessions!.Items.Select(SessionView.Of)], sessions.HasNext), page!);
	}

	/// <param name="id">The id of the account.</param>
	/// <param name="sid">The id of the session.</param>
	internal static async Task<IResult> GetSessionAsync(HttpContext context, int id, long sid)
	{
		var target = id;

		var (result, session) = await context.Sender()
			.Send(new GetUserSession(context.Session(), target, sid), context.RequestAborted);
		return result == UserActionResult.Ok ? Api.Ok(SessionView.Of(session!)) : result.Refusal();
	}

	/// <param name="id">The id of the account.</param>
	/// <param name="sid">The id of the session.</param>
	internal static async Task<IResult> CloseSessionAsync(HttpContext context, int id, long sid)
	{
		return (await context.Sender().Send(new CloseUserSession(context.Session(), id, sid),
			context.RequestAborted)).Answer();
	}

	/// <param name="id">The id of the account.</param>
	internal static async Task<IResult> CloseSessionsAsync(HttpContext context, int id)
	{
		var (request, refusal) = await context.OptionalBodyAsync<CloseSessionsRequest>();
		if (refusal is not null) return refusal;

		return (await context.Sender().Send(
			new CloseUserSessions(context.Session(), id, request?.KeepCurrent ?? true),
			context.RequestAborted)).Answer();
	}

	/// <param name="id">The id of the account.</param>
	internal static async Task<IResult> FriendsAsync(HttpContext context, int id)
	{
		var target = id;

		var (result, list) =
			await context.Sender().Send(new ListFriends(context.Session(), target), context.RequestAborted);
		return result == UserActionResult.Ok ? Api.Ok(list.Select(UserRef.Of).ToList()) : result.Refusal();
	}

	/// <param name="id">The id of the account.</param>
	internal static async Task<IResult> BlocksAsync(HttpContext context, int id)
	{
		var target = id;

		var (result, list) =
			await context.Sender().Send(new ListBlocks(context.Session(), target), context.RequestAborted);
		return result == UserActionResult.Ok ? Api.Ok(list.Select(UserRef.Of).ToList()) : result.Refusal();
	}

	internal static async Task<IResult> RelationAsync(HttpContext context, IRequest<UserActionResult> ask)
	{
		return (await context.Sender().Send(ask, context.RequestAborted)).Answer();
	}

	/// <param name="id">The id of the account.</param>
	internal static async Task<IResult> SilenceAsync(HttpContext context, int id)
	{
		var target = id;
		if (await context.Sender().Send(new MaySilenceUser(context.Session(), target), context.RequestAborted) is
		    var may and not UserActionResult.Ok)
			return may.Refusal();

		var (request, refused) = await context.ReadBodyAsync<SilenceRequest>();
		if (refused is not null) return refused;

		return (await context.Sender().Send(new SilenceUser(context.Session(), target, request!.EndsAt,
			request.Reason), context.RequestAborted)).Answer();
	}

	/// <param name="id">The id of the account.</param>
	internal static async Task<IResult> UnsilenceAsync(HttpContext context, int id)
	{
		var target = id;

		return (await context.Sender().Send(new UnsilenceUser(context.Session(), target, null),
			context.RequestAborted)).Answer();
	}

	/// <summary>The changes to make to an account; a field left out stays as it is.</summary>
	/// <param name="Name">The new name of the account.</param>
	/// <param name="Country">The new country, as a two-letter code.</param>
	/// <param name="Away">The away message; an empty text clears it. Only the account itself can change it.</param>
	/// <param name="PmPrivate">Whether the account accepts private messages from friends only. Only the account itself can change it.</param>
	/// <param name="Privileges">The privileges the account holds from now on; they must include Player.</param>
	/// <param name="Ranks">The new rank in each game mode named; 0 shows no rank.</param>
	public sealed record PatchUserRequest(
		string? Name,
		string? Country,
		string? Away,
		bool? PmPrivate,
		UserPrivileges? Privileges,
		Dictionary<GameMode, int>? Ranks);

	/// <summary>A new password for an account.</summary>
	/// <param name="Current">The current password; needed when the caller changes their own password.</param>
	/// <param name="New">The new password, 8 to 128 characters.</param>
	/// <param name="IncludeCurrent">Whether the calling session is closed too when the caller changes their own password; defaults to false.</param>
	public sealed record PasswordRequest(string? Current, string? New, bool? IncludeCurrent);

	/// <summary>A new account.</summary>
	/// <param name="Username">The name of the account.</param>
	/// <param name="Password">The password of the account, 8 to 128 characters.</param>
	/// <param name="Country">The country, as a two-letter code.</param>
	/// <param name="Privileges">The privileges of the account; they must include Player and only ones the caller holds. A plain player when absent.</param>
	public sealed record CreateUserRequest(
		string? Username,
		string? Password,
		string? Country,
		UserPrivileges? Privileges);

	/// <summary>Which sessions of an account to keep.</summary>
	/// <param name="KeepCurrent">Whether the calling session stays open; defaults to true.</param>
	public sealed record CloseSessionsRequest(bool? KeepCurrent);

	/// <summary>A silence to put on an account.</summary>
	/// <param name="EndsAt">When the silence ends; it must be in the future.</param>
	/// <param name="Reason">Why the account is silenced; recorded for the moderation log.</param>
	public sealed record SilenceRequest(DateTimeOffset EndsAt, string? Reason);
}