using Basil.Application.Users;
using System.Text.Json;
using System.Text.Json.Nodes;
using Basil.Application.Servers.Messages.Content;
using Basil.Application.Servers.Objects;
using Basil.Application.Users.Messages;
using Basil.Domain.Content;
using Basil.Gateway.Limits;
using Basil.Host.Rest.Http;
using Basil.Host.Shared.Views;
using Mediator;

namespace Basil.Host.Rest.Routes;

internal static class ContentRoutes
{
	public static void MapContent(this RouteGroupBuilder v1)
	{
		var settings = v1.MapGroup("/settings").WithTags("Settings");
		settings.MapGet("/", GetAllAsync).Returns<object>().ReturnsSettings(true).Refuses(ServerActionResult.Denied)
			.WithSummary("Get Settings")
			.WithDescription("""
			                 Shows every server setting, grouped by category.

			                 **Business Rules**
			                 - Only a Developer can read settings.
			                 """);
		settings.MapGet("/{category}", GetCategoryAsync).Returns<object>().ReturnsSettings(false).Refuses(ServerActionResult.Denied)
			.Fails(RestErrors.NoSuchSettingsCategory)
			.WithSummary("Get Settings Category")
			.WithDescription("""
			                 Shows one category of the server settings.

			                 **Business Rules**
			                 - Only a Developer can read settings.
			                 """);
		settings.MapPatch("/{category}", PatchCategoryAsync)
			.Takes<object>().Returns<object>().ReturnsSettings(false).Refuses(ServerActionResult.Denied)
			.Fails(RestErrors.NoSuchSettingsCategory, RestErrors.SettingsInvalid)
			.WithSummary("Update Settings Category")
			.WithDescription("""
			                 Changes server settings; the body holds only the fields to change, and nested objects are merged.

			                 **Business Rules**
			                 - Only a Developer can change settings, every section of them and the locks.

			                 **Side Effects**
			                 - The change applies at once.
			                 """);

		v1.MapPost("/announce", AnnounceAsync).WithTags("Announcements")
			.Takes<AnnounceRequest>().Returns<AnnounceResponse>().Refuses(ServerActionResult.Denied)
			.Fails(RestErrors.TextRequired, RestErrors.NoSuchRecipient)
			.WithSummary("Send Announcement")
			.WithDescription("""
			                 Sends a notice to users' osu! clients.

			                 **Business Rules**
			                 - Only a Moderator can announce.
			                 - `to` lists the recipients; when it is empty or absent the notice goes to every open osu! client and is also posted in the announcement channel as BasilBot. The count in the answer is the osu! clients told.

			                 **Special Cases**
			                 - When any user in `to` does not exist, nothing is sent and the first such user is named.
			                 """);

		var screenshots = v1.MapGroup("/screenshots").WithTags("Screenshots");
		screenshots.MapGet("/", ListScreenshotsAsync).Admitted(WorkClass.Listing)
			.Returns<IReadOnlyList<ScreenshotView>>().Refuses(ServerActionResult.Denied)
			.WithSummary("List Screenshots")
			.WithDescription("""
			                 Lists the screenshots users have uploaded.

			                 **Business Rules**
			                 - Only a Moderator can list them.
			                 """);
		screenshots.MapDelete("/{id}", DeleteScreenshotAsync)
			.Refuses(ServerActionResult.Denied, ServerActionResult.NotFound).WithSummary("Delete Screenshot")
			.WithDescription("""
			                 Removes a screenshot.

			                 **Business Rules**
			                 - Only a Moderator can delete screenshots.
			                 """);
	}

	internal static async Task<IResult> GetAllAsync(HttpContext context, ISender sender)
	{
		var (result, settings) = await sender.Send(new GetSettings(context.Session()), context.RequestAborted);
		return result == ServerActionResult.Ok
			? Api.Ok(SettingsCategories.GetAll(settings!))
			: result.Refusal();
	}

	/// <param name="category">The name of a settings category: <c>general</c>, <c>locks</c>, <c>sessions</c>, <c>rateLimits</c>, <c>uploads</c>, <c>beatmaps</c>, <c>multiplayer</c>, <c>rooms</c>, <c>bot</c> or <c>cors</c>.</param>
	internal static async Task<IResult> GetCategoryAsync(HttpContext context, string category, ISender sender)
	{
		var (result, settings) = await sender.Send(new GetSettings(context.Session()), context.RequestAborted);
		if (result != ServerActionResult.Ok) return result.Refusal();

		return SettingsCategories.Exists(category)
			? Api.Ok(SettingsCategories.Get(category, settings!))
			: Api.Error(RestErrors.NoSuchSettingsCategory);
	}

	/// <param name="category">The name of a settings category: <c>general</c>, <c>locks</c>, <c>sessions</c>, <c>rateLimits</c>, <c>uploads</c>, <c>beatmaps</c>, <c>multiplayer</c>, <c>rooms</c>, <c>bot</c> or <c>cors</c>.</param>
	internal static async Task<IResult> PatchCategoryAsync(HttpContext context, string category, ISender sender)
	{
		var actor = context.Session();
		var (read, _) = await sender.Send(new GetSettings(actor), context.RequestAborted);
		if (read != ServerActionResult.Ok) return read.Refusal();
		if (!SettingsCategories.Exists(category)) return Api.Error(RestErrors.NoSuchSettingsCategory);

		var (patch, refused) = await context.ReadBodyAsync<JsonObject>();
		if (refused is not null) return refused;

		try
		{
			var (stored, changed) = await sender.Send(
				new UpdateSettings(actor, current => SettingsCategories.Patch(category, current, patch!)),
				context.RequestAborted);
			return stored == ServerActionResult.Ok
				? Api.Ok(SettingsCategories.Get(category, changed!), "Updated successfully")
				: stored.Refusal();
		}
		catch (Exception ex) when (ex is ArgumentException or JsonException or InvalidOperationException
			                           or FormatException)
		{
			return Api.Error(RestErrors.SettingsInvalid);
		}
	}

	internal static async Task<IResult> AnnounceAsync(HttpContext context, ISender sender)
	{
		var actor = context.Session();
		if (await sender.Send(new MayAnnounce(actor), context.RequestAborted) is
		    var may and not ServerActionResult.Ok)
			return may.Refusal();

		var (request, refused) = await context.ReadBodyAsync<AnnounceRequest>();
		if (refused is not null) return refused;

		if (string.IsNullOrWhiteSpace(request!.Text)) return Api.Error(RestErrors.TextRequired);

		if (request.To is not { Length: > 0 } ids)
		{
			var (all, sent) = await sender.Send(new NotifyEveryone(actor, request.Text), context.RequestAborted);
			return all == ServerActionResult.Ok ? Api.Ok(new AnnounceResponse(sent)) : all.Refusal();
		}

		var (some, count, missing) = await sender.Send(new NotifyUsers(actor, request.Text, ids), context.RequestAborted);
		if (some != ServerActionResult.Ok) return some.Refusal();

		return missing.Count > 0 ? Api.Error(RestErrors.NoSuchRecipient with { Text = $"No such user: {missing[0]}." }) : Api.Ok(new AnnounceResponse(count));
	}

	internal static async Task<IResult> ListScreenshotsAsync(HttpContext context, ISender sender)
	{
		var (result, list) = await sender.Send(new ListScreenshots(context.Session()), context.RequestAborted);
		return result == ServerActionResult.Ok
			? Api.Ok(list.Items.Select(reference => new ScreenshotView(Path.GetFileName(reference.Value))).ToList())
			: result.Refusal();
	}

	/// <param name="id">The id of the screenshot, as the list gives it.</param>
	internal static async Task<IResult> DeleteScreenshotAsync(HttpContext context, string id, ISender sender)
	{
		return (await sender.Send(new DeleteScreenshot(context.Session(), id), context.RequestAborted)).Answer();
	}

	/// <summary>An announcement to send.</summary>
	/// <param name="Text">What the announcement says.</param>
	/// <param name="To">The ids of the users to send it to; everyone online when empty or absent.</param>
	public sealed record AnnounceRequest(string? Text, int[]? To);

	/// <summary>Who an announcement reached.</summary>
	/// <param name="Sent">The number of users it reached.</param>
	public sealed record AnnounceResponse(int Sent);
}