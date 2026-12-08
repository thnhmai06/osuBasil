using System.Globalization;
using Basil.Application.Content.Messages;
using Basil.Application.Servers.Messages.Content;
using Basil.Application.Servers.Objects;
using Basil.Application.Shared.Settings;
using Basil.Domain.Content;
using Basil.Gateway.Limits;
using Basil.Application.Sessions.Objects;
using Basil.Host.Rest.Http;
using Basil.Host.Shared.Http;
using Basil.Host.Shared.Views;
using Mediator;

namespace Basil.Host.Rest.Routes;

internal static class MenuRoutes
{
	public static void MapMenu(this RouteGroupBuilder v1)
	{
		var faqs = v1.MapGroup("/faqs").WithTags("Faqs");
		faqs.MapGet("/",
				async (ISender sender, CancellationToken ct) => Api.Ok(await sender.Send(new ListFaqs(), ct)))
			.Admitted(WorkClass.Listing)
			.Returns<IReadOnlyList<string>>()
			.WithSummary("List FAQ Entries")
			.WithDescription("Lists the names of the FAQ entries; an entry in a folder has the folder in its name, separated by `:`.");
		faqs.MapGet("/{entry}", GetFaqAsync).Returns<FaqView>().Fails(RestErrors.NoSuchFaqEntry)
			.Throws<InvalidFaqNameException>()
			.WithSummary("Get FAQ Entry")
			.WithDescription("Reads the text of one FAQ entry.");
		faqs.MapPut("/{entry}", SaveFaqAsync).Takes<FaqRequest>().Refuses(ServerActionResult.Denied)
			.Fails(RestErrors.TextRequired).Throws<InvalidFaqNameException>()
			.WithSummary("Replace FAQ Entry")
			.WithDescription("""
			                 Saves the text of a FAQ entry.

			                 **Business Rules**
			                 - Only a Moderator can change FAQ entries.

			                 **Special Cases**
			                 - An entry that does not exist yet is created.
			                 """);
		faqs.MapDelete("/{entry}", DeleteFaqAsync)
			.Refuses(ServerActionResult.Denied, ServerActionResult.NotFound).Throws<InvalidFaqNameException>()
			.WithSummary("Delete FAQ Entry")
			.WithDescription("""
			                 Removes a FAQ entry.

			                 **Business Rules**
			                 - Only a Moderator can delete entries; anyone else is refused whether or not the entry exists.
			                 """);

		var menu = v1.MapGroup("/menu").WithTags("Menu");
		menu.MapGet("/banners", ListBannersAsync).Admitted(WorkClass.Listing)
			.Returns<IReadOnlyList<BannerView>>()
			.WithSummary("List Menu Banners")
			.WithDescription("Lists the banners of the osu! main menu; each says whether it is current.");
		menu.MapPost("/banners", AddBannerAsync).Admitted(WorkClass.Upload).DisableAntiforgery()
			.TakesForm(
				new FormField("image", "The high-resolution picture of the banner: a PNG, JPEG, GIF or WebP.", true, true),
				new FormField("url", "The HTTP or HTTPS address the banner opens.", true),
				new FormField("begins", "An ISO 8601 time; the banner shows from then. Without it the banner has no start."),
				new FormField("expires", "An ISO 8601 time; the banner stops showing then. Without it the banner has no end."))
			.Returns<BannerView>(201).Refuses(ServerActionResult.Denied)
			.Fails(RestErrors.MenuFormRequired, RestErrors.MenuImageTooLarge, RestErrors.ImageFieldMissing,
				RestErrors.UrlInvalid, RestErrors.BannerTimesInvalid)
			.Throws<InvalidFileNameException>().Throws<InvalidAddressException>()
			.Throws<InvalidBannerWindowException>()
			.WithSummary("Create Menu Banner")
			.WithDescription("""
			                 Adds a banner to the osu! main menu.

			                 **Business Rules**
			                 - Only a Moderator can add banners.
			                 - `begins` and `expires` bound when the banner shows; a banner without them is always current.

			                 **Constraints**
			                 - The image is a PNG, JPEG, GIF or WebP within the size limit for menu images.
			                 - Upload the picture at double resolution; the game shows it at half its size, and the server makes the
			                   standard copy of a PNG or JPEG. A GIF or WebP is kept as uploaded.
			                 - A `@2x` in the uploaded name is dropped from the banner name.
			                 """);
		menu.MapDelete("/banners/{image}", DeleteBannerAsync)
			.Refuses(ServerActionResult.Denied, ServerActionResult.NotFound)
			.WithSummary("Delete Menu Banner")
			.WithDescription("""
			                 Removes a banner from the osu! main menu.

			                 **Business Rules**
			                 - Only a Moderator can remove banners.
			                 """);
		menu.MapGet("/seasonals", async (ISender sender, CancellationToken ct) =>
				Api.Ok((await sender.Send(new ListSeasonals(), ct)).Select(r => Path.GetFileName(r.Value)).ToList()))
			.Admitted(WorkClass.Listing)
			.Returns<IReadOnlyList<string>>()
			.WithSummary("List Seasonal Backgrounds")
			.WithDescription("Lists the seasonal backgrounds of the osu! client, by file name.");
		menu.MapPost("/seasonals", AddSeasonalAsync).Admitted(WorkClass.Upload).DisableAntiforgery()
			.TakesForm(new FormField("image", "The background: a PNG, JPEG, GIF or WebP.", true, true))
			.Returns<string>(201, "The file name of the new background.").Refuses(ServerActionResult.Denied)
			.Fails(RestErrors.MenuFormRequired, RestErrors.MenuImageTooLarge, RestErrors.ImageFieldMissing)
			.Throws<InvalidFileNameException>()
			.WithSummary("Create Seasonal Background")
			.WithDescription("""
			                 Adds a seasonal background to the osu! client.

			                 **Business Rules**
			                 - Only a Moderator can add backgrounds.

			                 **Constraints**
			                 - The image is a PNG, JPEG, GIF or WebP within the size limit for menu images.
			                 """);
		menu.MapDelete("/seasonals/{image}", DeleteSeasonalAsync)
			.Refuses(ServerActionResult.Denied, ServerActionResult.NotFound)
			.WithSummary("Delete Seasonal Background")
			.WithDescription("""
			                 Removes a seasonal background.

			                 **Business Rules**
			                 - Only a Moderator can remove backgrounds.
			                 """);
		menu.MapGet("/icon", async (ISender sender, CancellationToken ct) =>
		{
			var icon = (await sender.Send(new ReadSettings(), ct)).MenuIcon;
			return Api.Ok(new IconView(icon.Image is { } image ? Path.GetFileName(image.Value) : null,
				icon.Url?.AbsoluteUri));
		}).Returns<IconView>().WithSummary("Get Menu Icon")
			.WithDescription("Shows the icon of the osu! main menu; `image` and `url` are `null` when the icon has none.");
		menu.MapPut("/icon", SetIconAsync).Admitted(WorkClass.Upload).DisableAntiforgery()
			.TakesForm(
				new FormField("image", "The picture of the icon: a PNG, JPEG, GIF or WebP. Without it the current picture stays.",
					false, true),
				new FormField("url", "The HTTP or HTTPS address the icon opens. Without it the icon has no link."))
			.Refuses(ServerActionResult.Denied)
			.Fails(RestErrors.MenuFormRequired, RestErrors.MenuImageTooLarge, RestErrors.UrlInvalid)
			.Throws<InvalidFileNameException>().Throws<InvalidAddressException>()
			.WithSummary("Replace Menu Icon")
			.WithDescription("""
			                 Sets the picture and link of the osu! main menu icon.

			                 **Business Rules**
			                 - Only a Moderator can change the icon.
			                 - Without `image` the current picture stays; without `url` the icon has no link.

			                 **Constraints**
			                 - The image is a PNG, JPEG, GIF or WebP within the size limit for menu images.
			                 """);
		menu.MapDelete("/icon", async (HttpContext context, ISender sender) =>
				(await sender.Send(new ClearMenuIcon(context.Session()), context.RequestAborted)).Answer())
			.Refuses(ServerActionResult.Denied, ServerActionResult.NotFound)
			.WithSummary("Delete Menu Icon")
			.WithDescription("""
			                 Clears the picture and the link of the osu! main menu icon.

			                 **Business Rules**
			                 - Only a Moderator can clear the icon.

			                 **Special Cases**
			                 - An icon with neither picture nor link has nothing to clear.
			                 """);
	}

	/// <param name="entry">The name of the entry; an entry in a folder has the folder in its name, separated by <c>:</c>.</param>
	internal static async Task<IResult> GetFaqAsync(string entry, ISender sender, CancellationToken ct)
	{
		return await sender.Send(new ReadFaq(entry), ct) is { } text
			? Api.Ok(new FaqView(entry, text))
			: Api.Error(RestErrors.NoSuchFaqEntry);
	}

	/// <param name="entry">The name of the entry; an entry in a folder has the folder in its name, separated by <c>:</c>.</param>
	internal static async Task<IResult> SaveFaqAsync(HttpContext context, string entry, ISender sender)
	{
		if (await sender.Send(new MayChangeFaq(context.Session()), context.RequestAborted) is
		    var may and not ServerActionResult.Ok)
			return may.Refusal();

		var (request, refused) = await context.ReadBodyAsync<FaqRequest>();
		if (refused is not null) return refused;

		if (request!.Text is null) return Api.Error(RestErrors.TextRequired);
		return (await sender.Send(new SaveFaq(context.Session(), entry, request.Text), context.RequestAborted))
			.Answer();
	}

	/// <param name="entry">The name of the entry; an entry in a folder has the folder in its name, separated by <c>:</c>.</param>
	internal static async Task<IResult> DeleteFaqAsync(HttpContext context, string entry, ISender sender)
	{
		return (await sender.Send(new DeleteFaq(context.Session(), entry), context.RequestAborted)).Answer();
	}

	internal static async Task<IResult> ListBannersAsync(ISender sender, TimeProvider clock,
		CancellationToken ct)
	{
		var now = clock.GetUtcNow();
		return Api.Ok((await sender.Send(new ListBanners(), ct)).Select(b =>
			BannerView.Of(b, now)).ToList());
	}

	// Judges a menu upload before its body is read: the size it declares, then who asks.
	private static async Task<IResult?> EarlyAsync(HttpContext context, ISender sender, ApiSession session)
	{
		var limit = (await sender.Send(new ReadSettings(), context.RequestAborted)).Uploads.MenuImageMaxSize;
		if (!UploadRequest.Accept(context, limit))
			return Api.Error(RestErrors.MenuImageTooLarge);

		var early = await sender.Send(new MayChangeMenu(session), context.RequestAborted);
		return early == ServerActionResult.Ok ? null : early.Refusal();
	}

	private static async Task<UploadForm> ReadImageAsync(HttpContext context, ISender sender, params string[] fields)
	{
		var limit = (await sender.Send(new ReadSettings(), context.RequestAborted)).Uploads.MenuImageMaxSize;
		return await UploadForm.ReadAsync(context, "image", UploadSignature.Image, limit, fields, false,
			context.RequestAborted);
	}

	internal static async Task<IResult> AddBannerAsync(HttpContext context, ISender sender, TimeProvider clock)
	{
		if (!context.Request.HasFormContentType) return Api.Error(RestErrors.MenuFormRequired);

		var session = context.Session();
		if (await EarlyAsync(context, sender, session) is { } refused) return refused;

		return await UploadRequest.GuardAsync(context, "POST /v1/menu/banners", $"user {session.Record.Id}",
			async () =>
			{
				await using var form = await ReadImageAsync(context, sender, "url", "begins", "expires");
				if (form.File is null) return Api.Error(RestErrors.ImageFieldMissing);
				if (!Uri.TryCreate(form.Field("url"), UriKind.Absolute, out var url))
					return Api.Error(RestErrors.UrlInvalid);
				if (!TryTime(form.Field("begins"), out var begins) || !TryTime(form.Field("expires"), out var expires))
					return Api.Error(RestErrors.BannerTimesInvalid);

				var (result, banner) = await sender.Send(
					new AddMenuBanner(session, form.FileName!, form.File, url, begins, expires),
					context.RequestAborted);
				return result == ServerActionResult.Ok
					? Api.Created(BannerView.Of(banner!, clock.GetUtcNow()))
					: result.Refusal();
			});
	}

	private static bool TryTime(string text, out DateTimeOffset? value)
	{
		value = null;
		if (text.Length == 0) return true;

		var ok = DateTimeOffset.TryParse(text, null, DateTimeStyles.RoundtripKind, out var parsed);
		value = ok ? parsed : null;
		return ok;
	}

	/// <param name="image">The file name of the banner's image.</param>
	internal static async Task<IResult> DeleteBannerAsync(HttpContext context, string image, ISender sender)
	{
		return (await sender.Send(new DeleteMenuBanner(context.Session(), image), context.RequestAborted)).Answer();
	}

	internal static async Task<IResult> AddSeasonalAsync(HttpContext context, ISender sender)
	{
		if (!context.Request.HasFormContentType) return Api.Error(RestErrors.MenuFormRequired);

		var session = context.Session();
		if (await EarlyAsync(context, sender, session) is { } refused) return refused;

		return await UploadRequest.GuardAsync(context, "POST /v1/menu/seasonals", $"user {session.Record.Id}",
			async () =>
			{
				await using var form = await ReadImageAsync(context, sender);
				if (form.File is null) return Api.Error(RestErrors.ImageFieldMissing);

				var (result, image) = await sender.Send(new AddMenuSeasonal(session, form.FileName!, form.File),
					context.RequestAborted);
				return result == ServerActionResult.Ok
					? Api.Created(Path.GetFileName(image!.Value.Value))
					: result.Refusal();
			});
	}

	/// <param name="image">The file name of the background.</param>
	internal static async Task<IResult> DeleteSeasonalAsync(HttpContext context, string image, ISender sender)
	{
		return (await sender.Send(new DeleteMenuSeasonal(context.Session(), image), context.RequestAborted)).Answer();
	}

	internal static async Task<IResult> SetIconAsync(HttpContext context, ISender sender)
	{
		if (!context.Request.HasFormContentType) return Api.Error(RestErrors.MenuFormRequired);

		var session = context.Session();
		if (await EarlyAsync(context, sender, session) is { } refused) return refused;

		return await UploadRequest.GuardAsync(context, "PUT /v1/menu/icon", $"user {session.Record.Id}",
			async () =>
			{
				await using var form = await ReadImageAsync(context, sender, "url");
				Uri? url = null;
				if (form.Field("url") is { Length: > 0 } text && !Uri.TryCreate(text, UriKind.Absolute, out url))
					return Api.Error(RestErrors.UrlInvalid);

				return (await sender.Send(new SetMenuIcon(session, form.FileName, form.File, url),
					context.RequestAborted)).Answer();
			});
	}

	/// <summary>The text of a help entry.</summary>
	/// <param name="Text">The new text of the entry.</param>
	public sealed record FaqRequest(string? Text);
}