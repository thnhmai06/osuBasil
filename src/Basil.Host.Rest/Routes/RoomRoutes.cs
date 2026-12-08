using System.ComponentModel;
using System.Text.Json;
using Basil.Application.Multiplayer.Messages;
using Basil.Application.Multiplayer.Objects;
using Basil.Application.Multiplayer.Registry;
using Basil.Application.Shared.Paging;
using Basil.Domain;
using Basil.Domain.Multiplayer.Room;
using Basil.Gateway.Limits;
using Basil.Host.Rest.Http;
using Basil.Host.Rest.Sse;
using Basil.Host.Shared.Views;
using Mediator;
using Room = Basil.Application.Multiplayer.Objects.Rooms.Room;

namespace Basil.Host.Rest.Routes;

internal static class RoomRoutes
{
	public static void MapRooms(this RouteGroupBuilder v1)
	{
		var rooms = v1.MapGroup("/rooms").WithTags("Rooms");

		rooms.MapGet("/", ListAsync).Admitted(WorkClass.Listing).ReturnsList<RoomView>().WithSummary("List Rooms")
			.WithDescription("""
			                 Browses the open tournament rooms.

			                 **Business Rules**

			                 - Rooms are ordered by the id of their match, which is also the id used everywhere else in the API.
			                 - A private room is listed only to those who may view it: those who take part in it and users with the Tournament privilege.
			                 """);
		rooms.MapPost("/", CreateAsync).Takes<CreateRoomRequest>().Returns<CreatedRoomView>(201)
			.Refuses(LobbyResult.Denied, LobbyResult.Locked, LobbyResult.TooManyRooms, LobbyResult.NoRoomId)
			.Fails(RestErrors.NameRequired).Throws<InvalidRoomSettingsException>().WithSummary("Create Room")
			.WithDescription("""
			                 Opens a tournament room that referees and players run a match in.

			                 **Preconditions**

			                 - The caller has the Player and Tournament privileges.

			                 **Business Rules**

			                 - The caller becomes the creator of the room, whatever the way it was opened.
			                 - The creator is seated as the host when their osu! client is online and in no room; one already in another room stays there and is not the host.
			                 - A room without a password is given a random one.
			                 """);
		rooms.MapGet("/{id:int}", GetAsync).Sse().Fails(RestErrors.NoSuchRoom, RestErrors.TooManyStreams)
			.Emits(
				new StreamEvent("snapshot", typeof(RoomView),
					"The room with its slots, referees and bans; sent once, when the stream opens."),
				new StreamEvent("bundle", typeof(RoomStreamItem),
					"The changes of the last second, oldest first, sent each second in which the room changed. Each carries the room as it is after the change; a `closed` item ends the stream.",
					true))
			.WithSummary("Stream Room")
			.WithDescription("""
			                 Follows one open tournament room live, as it changes.

			                 **Business Rules**

			                 - A private room can be followed only by those who may view it.
			                 - The stream carries no gameplay or scores; they are in the match report.
			                 """);

		foreach (var command in RoomCommands.All) Command(rooms, command);
	}

	private static void Command(RouteGroupBuilder rooms, RoomCommand command)
	{
		rooms.MapPost("/{id:int}/" + command.Name, async (HttpContext context,
			[Description("The id of the room.")] int id, ISender sender) =>
		{
			if (await Find(context, sender, id) is not { } room) return Api.Error(RestErrors.NoSuchRoom);

			if (await sender.Send(new MayCommandRoom(context.Session(), room, command.Roles), context.RequestAborted) is
			    var may and not RoomActionResult.Ok)
				return may.Refusal();

			object? body = null;
			if (command.Body is { } type)
			{
				var (read, refusal) = await context.ReadBodyAsync(type);
				if (refusal is not null) return refusal;

				body = read;
			}

			var result = await command.Run(new RoomCall(sender, context.Session(), room), body,
				context.RequestServices, context.RequestAborted);
			return command.AnswersPassword
				? result.Answer(() => RoomPasswordView.Of(room))
				: result.Answer(() => RoomView.Of(room));
		}).WithSummary(command.Title).WithDescription(RoomCommands.Describe(command)).WithTags("Rooms")
			.WithMetadata(new ResponseData(command.AnswersPassword ? typeof(RoomPasswordView) : typeof(RoomView), false))
			.WithMetadata(command.Body is { } body ? new RequestBody(body) : new object())
			.Refuses([.. command.Refuses]).Fails(RestErrors.NoSuchRoom).Throws(command.Throws);
	}

	private static async Task<Room?> Find(HttpContext context, ISender sender, int id)
	{
		return await sender.Send(new FindRoom(context.Session(), id), context.RequestAborted);
	}

	/// <param name="query">Free text matched against the room's name, plus <c>host:</c>, <c>creator:</c> and <c>player:</c> with an account name or id, <c>status:</c> with <c>open</c>, <c>locked</c> or <c>playing</c>, <c>mode:</c> with <c>standard</c>, <c>taiko</c>, <c>catch</c> or <c>mania</c>, and <c>password:</c> with <c>yes</c> or <c>no</c>.</param>
	internal static async Task<IResult> ListAsync(HttpContext context, ISender sender, string? query, int? offset,
		int? limit)
	{
		var (page, error) = Targets.Paging(offset, limit);
		if (error is not null) return error;

		var found = await sender.Send(
			new ListRooms(context.Session(), RoomQuery.Parse(query ?? string.Empty), page!),
			context.RequestAborted);
		return Api.Paged(new Page<RoomView>([.. found.Items.Select(RoomView.Of)], found.HasNext), page!);
	}

	/// <param name="id">The id of the room.</param>
	internal static async Task<IResult> GetAsync(HttpContext context, ISender sender, int id)
	{
		if (await Find(context, sender, id) is not { } room) return Api.Error(RestErrors.NoSuchRoom);

		return await context.StreamAsync(KeyOf(id), _ => Task.FromResult<(object, string?)>((RoomView.Of(room), null)));
	}

	internal static string KeyOf(int roomId)
	{
		return $"room:{roomId}";
	}

	internal static async Task<IResult> CreateAsync(HttpContext context, ISender sender)
	{
		if (await sender.Send(new MayOpenTournamentRoom(context.Session()), context.RequestAborted) is
		    var may and not LobbyResult.Ok)
			return may.Refusal();

		var (request, refused) = await context.ReadBodyAsync<CreateRoomRequest>();
		if (refused is not null) return refused;

		if (string.IsNullOrWhiteSpace(request!.Name)) return Api.Error(RestErrors.NameRequired);

		var (room, result) = await sender.Send(new OpenRoom(context.Session(),
				request.Name, request.Password ?? string.Empty, RoomSource.Api,
				request.IsPrivate ?? false),
			context.RequestAborted);
		return result == LobbyResult.Ok ? Api.Created(CreatedRoomView.Of(room!)) : result.Refusal();
	}
}