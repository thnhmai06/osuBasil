using System.ComponentModel;
using Basil.Host.Shared.Http;
using Basil.Application.Beatmaps.Messages;
using Basil.Application.Beatmaps.Objects;
using Basil.Application.Beatmaps.Persistence;
using Basil.Application.Beatmaps.Storage;
using Basil.Application.Servers.Messages.Content;
using Basil.Application.Servers.Objects;
using Basil.Application.Shared.Paging;
using Basil.Application.Shared.Settings;
using Basil.Domain.Beatmaps;
using Basil.Domain.Content;
using Basil.Gateway.Limits;
using Basil.Host.Rest.Http;
using Basil.Host.Shared.Views;
using Mediator;

namespace Basil.Host.Rest.Routes;

internal static class BeatmapRoutes
{
	private const string OpaqueType = "application/octet-stream";

	private const string SetId = "The id of the beatmapset.";

	private const string UploadRoute = "POST /v1/beatmapsets";

	private static readonly Dictionary<BeatmapsetFileType, Dictionary<string, string>> AllowedTypes = new()
	{
		[BeatmapsetFileType.Background] = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
			{ [".jpg"] = "image/jpeg", [".jpeg"] = "image/jpeg", [".png"] = "image/png" },
		[BeatmapsetFileType.Audio] = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
			{ [".mp3"] = "audio/mpeg", [".ogg"] = "audio/ogg", [".wav"] = "audio/wav" },
		[BeatmapsetFileType.Preview] = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
			{ [".mp3"] = "audio/mpeg" },
		[BeatmapsetFileType.Video] = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
			{ [".mp4"] = "video/mp4", [".avi"] = "video/x-msvideo", [".flv"] = "video/x-flv", [".webm"] = "video/webm" }
	};

	public static void MapBeatmaps(this RouteGroupBuilder v1)
	{
		var sets = v1.MapGroup("/beatmapsets").WithTags("Beatmapsets");
		var maps = v1.MapGroup("/beatmaps").WithTags("Beatmaps");

		sets.MapGet("/", SearchAsync).Admitted(WorkClass.Listing).ReturnsList<SetView>().WithSummary("Search Beatmapsets")
			.WithDescription("""
			                 Browses the beatmapsets the server has.

			                 **Business Rules**

			                 - A hidden beatmapset is listed only to users with the Tournament or Moderator privilege.
			                 - A hidden beatmapset can still be fetched by its id.
			                 """);
		sets.MapGet("/{id:int}", GetSetAsync).Returns<SetDetailView>().Fails(RestErrors.NoSuchBeatmapset)
			.WithSummary("Get Beatmapset").WithDescription("""
			                 Gets one beatmapset with its beatmaps.

			                 **Business Rules**

			                 - A hidden beatmapset is returned to anyone who asks for it by id.
			                 """);
		maps.MapGet("/{id:int}", GetBeatmapAsync).Returns<BeatmapView>().Fails(RestErrors.NoSuchBeatmap)
			.WithSummary("Get Beatmap").WithDescription("""
			                 Gets one beatmap with its beatmapset.
			                 """);
		sets.MapPost("/", UploadAsync).Admitted(WorkClass.Upload).DisableAntiforgery()
			.Returns<SetDetailView>(201).Refuses(ServerActionResult.Denied, ServerActionResult.Locked)
			.Fails(RestErrors.FormRequired, RestErrors.FileFieldMissing, RestErrors.ArchiveTooLarge,
				RestErrors.UnreadableArchive, RestErrors.SetAlreadyExists, RestErrors.SetLocked)
			.Throws<UploadTooLargeException>().WithSummary("Upload Beatmapset")
			.WithDescription("""
			                 Adds a beatmapset from an `.osz` archive.

			                 **Preconditions**

			                 - The caller has the Moderator privilege.
			                 - While the beatmapsets area is locked, only a Moderator can upload.

			                 **Business Rules**

			                 - The content of a beatmapset is never replaced: uploading one the server already has is refused.

			                 **Side Effects**

			                 - The difficulty of its beatmaps is calculated.
			                 """);
		sets.MapPost("/reload", ReloadAsync)
			.Returns<object>(202).Refuses(BeatmapReloadResult.Denied, BeatmapReloadResult.Busy)
			.WithSummary("Reload Beatmaps")
			.WithDescription("""
			                 Recomputes every stored beatmap, star rating included, with the rulesets in use.

			                 **Preconditions**

			                 - The caller has the Developer privilege.

			                 **Behavior**

			                 - The work continues after the answer; only one reload runs at a time.
			                 """);
		sets.MapDelete("/{id:int}", DeleteAsync)
			.Refuses(BeatmapsetEditResult.Denied, BeatmapsetEditResult.NotFound, BeatmapsetEditResult.Locked)
			.WithSummary("Delete Beatmapset")
			.WithDescription("""
			                 Removes a beatmapset and its content from the server.

			                 **Preconditions**

			                 - The caller has the Moderator privilege.

			                 **Business Rules**

			                 - A locked beatmapset cannot be deleted.
			                 """);
		sets.MapPatch("/{id:int}", PatchAsync)
			.Takes<PatchSetRequest>().Returns<SetView>()
			.Refuses(BeatmapsetEditResult.Denied, BeatmapsetEditResult.NotFound)
			.Fails(RestErrors.NothingToChange, RestErrors.StatusNotValid).WithSummary("Update Beatmapset")
			.WithDescription("""
			                 Changes the status, the visibility or the lock of a beatmapset.

			                 **Preconditions**

			                 - The caller has the Moderator privilege.

			                 **Business Rules**

			                 - The content of a beatmapset never changes.
			                 - A hidden beatmapset is not listed in searches, but it can still be fetched by its id.
			                 - A locked beatmapset cannot be deleted.

			                 **Special Cases**

			                 - Changing the status can change how clients submit scores and replays; use a status with a leaderboard (ranked, approved, qualified, loved) so those functions keep working.
			                 """);

		sets.MapGet("/{id:int}/audiopreview", (HttpContext c, [Description(SetId)] int id, ISender s) =>
				SetFileAsync(c, id, s, BeatmapsetFileType.Preview, RestErrors.SetHasNoPreview))
			.Fails(RestErrors.SetHasNoPreview)
			.ReturnsFile("The preview clip; ranges are supported.", TypesOf(BeatmapsetFileType.Preview))
			.WithSummary("Download Beatmapset Audio Preview");
		sets.MapGet("/{id:int}/storyboard", (HttpContext c, [Description(SetId)] int id, ISender s) =>
				SetFileAsync(c, id, s, BeatmapsetFileType.Storyboard, RestErrors.SetHasNoStoryboard))
			.Fails(RestErrors.SetHasNoStoryboard)
			.ReturnsFile("The storyboard file; ranges are supported.", TypesOf(BeatmapsetFileType.Storyboard))
			.WithSummary("Download Beatmapset Storyboard");
		sets.MapGet("/{id:int}/download", DownloadAsync).Fails(RestErrors.SetHasNoArchive)
			.ReturnsFile("The beatmapset as an `.osz` archive.", "application/x-osu-beatmap-archive")
			.WithSummary("Download Beatmapset");
		foreach (var name in new[] { "audio", "video", "background" })
		{
			sets.MapGet("/{id:int}/" + name,
					(HttpContext c, [Description(SetId)] int id, ISender s) => RedirectToLowestAsync(c, id, name, s))
				.Fails(RestErrors.NoSuchBeatmapset, RestErrors.SetHasNoBeatmaps)
				.Redirects($"The {name} of the lowest beatmap of the beatmapset, at `GET /v1/beatmaps/{{id}}/{name}`.")
				.WithSummary($"Download Beatmapset {Capital(name)}");
		}

		AssetRoute(maps, "audio", BeatmapsetFileType.Audio, RestErrors.BeatmapHasNoAudio);
		AssetRoute(maps, "video", BeatmapsetFileType.Video, RestErrors.BeatmapHasNoVideo);
		AssetRoute(maps, "background", BeatmapsetFileType.Background, RestErrors.BeatmapHasNoBackground);
	}

	private static void AssetRoute(RouteGroupBuilder maps, string name, BeatmapsetFileType type, ApiError missing)
	{
		maps.MapGet("/{id:int}/" + name, async (HttpContext c, [Description("The id of the beatmap.")] int id,
				ISender sender) =>
			Serve(c, await sender.Send(new OpenBeatmapFile(id, type), c.RequestAborted), type, missing))
			.Fails(missing).ReturnsFile($"The {name} file; ranges are supported.", TypesOf(type))
			.WithSummary($"Download Beatmap {Capital(name)}");
	}

	// A route name as a word of a title: "audio" becomes "Audio".
	private static string Capital(string name)
	{
		return char.ToUpperInvariant(name[0]) + name[1..];
	}

	// The media types a file of the kind is sent with: those of its allowlist, else the opaque type.
	private static string[] TypesOf(BeatmapsetFileType type)
	{
		return [.. AllowedTypes.GetValueOrDefault(type)?.Values.Distinct() ?? [], OpaqueType];
	}

	private static IResult Serve(HttpContext context, BeatmapFile? file, BeatmapsetFileType type, ApiError missing)
	{
		if (file is null) return Api.Error(missing);

		// A file name comes from an uploaded archive, so it never decides the type beyond the allowlist of its kind.
		var contentType = AllowedTypes.TryGetValue(type, out var allowed) &&
		                  allowed.TryGetValue(Path.GetExtension(file.Name), out var known)
			? known
			: OpaqueType;
		context.Response.Headers.XContentTypeOptions = "nosniff";
		return StoredFile.Send(context, file.Content, contentType, enableRangeProcessing: true);
	}

	private static IResult NoSniff(HttpContext context, IResult result)
	{
		context.Response.Headers.XContentTypeOptions = "nosniff";
		return result;
	}

	/// <param name="query">The beatmap search syntax: free text, plus filters such as <c>mode:</c>, <c>status:</c>, <c>stars&gt;5</c>, <c>ar</c>, <c>cs</c>, <c>od</c>, <c>hp</c>, <c>bpm</c>, <c>length</c>, <c>creator:</c>, <c>artist:</c>, <c>title:</c>, <c>difficulty:</c>, <c>created</c> and <c>updated</c>.</param>
	internal static async Task<IResult> SearchAsync(HttpContext context, string? query, int? offset, int? limit,
		ISender sender)
	{
		var (page, error) = Targets.Paging(offset, limit);
		if (error is not null) return error;

		var found = await sender.Send(new SearchBeatmapsets(context.Session(),
			BeatmapQuery.Parse(query ?? string.Empty), page!), context.RequestAborted);
		return Api.Paged(new Page<SetView>([.. found.Items.Select(SetView.Of)], found.HasNext), page!);
	}

	/// <param name="id">The id of the beatmapset.</param>
	internal static async Task<IResult> GetSetAsync(HttpContext context, int id, ISender sender)
	{
		var detail = await sender.Send(new GetBeatmapset(id), context.RequestAborted);
		return detail is null
			? Api.Error(RestErrors.NoSuchBeatmapset)
			: Api.Ok(new SetDetailView(SetView.Of(detail.Set),
				[.. detail.Beatmaps.Select(b => BeatmapView.Of(b, false))]));
	}

	/// <param name="id">The id of the beatmap.</param>
	internal static async Task<IResult> GetBeatmapAsync(HttpContext context, int id, ISender sender)
	{
		var map = await sender.Send(new FindBeatmap(id), context.RequestAborted);
		return map is null ? Api.Error(RestErrors.NoSuchBeatmap) : Api.Ok(BeatmapView.Of(map, true));
	}

	private static async Task<IResult> UploadAsync(HttpContext context, ISender sender)
	{
		if (!context.Request.HasFormContentType) return Api.Error(RestErrors.FormRequired);

		var ct = context.RequestAborted;
		var session = context.Session();
		var limit = (await sender.Send(new ReadSettings(), ct)).Uploads.OszMaxSize;
		if (!UploadRequest.Accept(context, limit))
			return Api.Error(RestErrors.ArchiveTooLarge);

		var early = await sender.Send(new MayUploadBeatmapset(session), ct);
		if (early != ServerActionResult.Ok) return early.Refusal();

		return await UploadRequest.GuardAsync(context, UploadRoute, $"user {session.Record.Id}", async () =>
		{
			await using var form = await UploadForm.ReadAsync(context, "file", UploadSignature.Archive, limit, [],
				false, ct);
			if (form.File is null) return Api.Error(RestErrors.FileFieldMissing);

			var (result, import) = await sender.Send(new UploadBeatmapset(session, form.File), ct);
			if (result != ServerActionResult.Ok) return result.Refusal();

			return import!.Failure switch
			{
				null => Api.Created(new SetDetailView(SetView.Of(import.Set!),
					[.. import.Beatmaps.Select(b => BeatmapView.Of(b, false))])),
				BeatmapsetImportFailure.AlreadyExists => Api.Error(RestErrors.SetAlreadyExists),
				BeatmapsetImportFailure.Locked => Api.Error(RestErrors.SetLocked),
				_ => Api.Error(RestErrors.UnreadableArchive)
			};
		});
	}

	private static async Task<IResult> ReloadAsync(HttpContext context, ISender sender)
	{
		var result = await sender.Send(new ReloadBeatmaps(context.Session()), context.RequestAborted);
		return result == BeatmapReloadResult.Ok ? Api.Accepted("Reload started") : result.Refusal();
	}

	/// <param name="id">The id of the beatmapset.</param>
	internal static async Task<IResult> DeleteAsync(HttpContext context, int id, ISender sender)
	{
		return (await sender.Send(new DeleteBeatmapset(context.Session(), id), context.RequestAborted)).Answer();
	}

	/// <param name="id">The id of the beatmapset.</param>
	internal static async Task<IResult> PatchAsync(HttpContext context, int id, ISender sender)
	{
		if (await sender.Send(new MayEditBeatmapset(context.Session(), id), context.RequestAborted) is
		    var may and not BeatmapsetEditResult.Ok)
			return may.Refusal();

		var (request, refused) = await context.ReadBodyAsync<PatchSetRequest>();
		if (refused is not null) return refused;

		if (request is { Status: null, Visible: null, Locked: null })
			return Api.Error(RestErrors.NothingToChange);
		if (request!.Status is { } status && !Enum.IsDefined(status)) return Api.Error(RestErrors.StatusNotValid);

		var result = await sender.Send(
			new PatchBeatmapset(context.Session(), id, request.Status, request.Visible, request.Locked),
			context.RequestAborted);
		if (result != BeatmapsetEditResult.Ok) return result.Refusal();

		var detail = await sender.Send(new GetBeatmapset(id), context.RequestAborted);
		return detail is null
			? Api.Error(RestErrors.NoSuchBeatmapset)
			: Api.Ok(SetView.Of(detail.Set), "Updated successfully");
	}

	private static async Task<IResult> SetFileAsync(HttpContext context, int id, ISender sender,
		BeatmapsetFileType type, ApiError missing)
	{
		return Serve(context,
			await sender.Send(new OpenBeatmapsetFile(id, type), context.RequestAborted),
			type, missing);
	}

	/// <param name="id">The id of the beatmapset.</param>
	/// <param name="noVideo"><c>1</c> or <c>true</c> leaves the video out of the archive.</param>
	internal static async Task<IResult> DownloadAsync(HttpContext context, int id, ISender sender, string? noVideo)
	{
		var leavesVideoOut = noVideo is not null &&
		                     (noVideo == "1" || (bool.TryParse(noVideo, out var parsed) && parsed));
		var archive = await sender.Send(new OpenBeatmapsetArchive(id, !leavesVideoOut),
			context.RequestAborted);
		return archive is null
			? Api.Error(RestErrors.SetHasNoArchive)
			: NoSniff(context, StoredFile.Send(context, archive, "application/x-osu-beatmap-archive", $"{id}.osz"));
	}

	private static async Task<IResult> RedirectToLowestAsync(HttpContext context, int id, string name,
		ISender sender)
	{
		var (found, lowest) = await sender.Send(new GetLowestBeatmap(id),
			context.RequestAborted);
		if (!found) return Api.Error(RestErrors.NoSuchBeatmapset);

		return lowest is null
			? Api.Error(RestErrors.SetHasNoBeatmaps)
			: Results.Redirect($"/v1/beatmaps/{lowest.Id}/{name}", false, true);
	}

	/// <summary>The properties of a beatmapset to change; send at least one.</summary>
	/// <param name="Status">The new ranking status.</param>
	/// <param name="Visible">Whether the beatmapset is shown to everyone.</param>
	/// <param name="Locked">Whether the beatmapset is locked.</param>
	public sealed record PatchSetRequest(BeatmapsetStatus? Status, bool? Visible, bool? Locked);
}