using System.ComponentModel;
using Basil.Application.Diagnostics.Messages;
using Basil.Application.Diagnostics.Objects;
using Basil.Application.Diagnostics.Services;
using Basil.Gateway.Admission;
using Basil.Gateway.RateLimiting;
using Basil.Host.Rest.Http;
using Mediator;

namespace Basil.Host.Rest.Sse;

internal static class DiagnosticsRoutes
{
	private static readonly string[] Categories = [.. DiagnosticsSample.Categories];

	private static readonly string[] Actions = ["gc/collect", "caches/clear", "exceptions/reset"];

	public static void MapDiagnostics(this RouteGroupBuilder v1)
	{
		var diagnostics = v1.MapGroup("/diagnostics").WithTags("Diagnostics");
		diagnostics.MapGet("/",
				(HttpContext c, ISender sender, IDiagnosticsIntake intake) => StreamAsync(c, sender, intake, null))
			.Sse().Refuses(DiagnosticsCommandResult.Denied).Fails(RestErrors.TooManyStreams)
			.Emits(Sample("The sample of every category; sent once, when the stream opens."), Bundle("each of every category"))
			.WithSummary("Stream Diagnostics")
			.WithDescription("""
			                 Follows what the server measures about itself, every category at once.

			                 **Preconditions**

			                 - The caller has the Developer privilege.
			                 """);
		diagnostics.MapGet("/{category}",
				(HttpContext c, [Description(CategoryText)] string category, ISender sender, IDiagnosticsIntake intake) =>
					StreamAsync(c, sender, intake, category)).Sse()
			.Refuses(DiagnosticsCommandResult.Denied).Fails(RestErrors.NoSuchDiagnosticsCategory, RestErrors.TooManyStreams)
			.Emits(Sample("The sample of the category; sent once, when the stream opens."), Bundle("of the category"))
			.WithSummary("Stream Diagnostics Category")
			.WithDescription("""
			                 Follows what the server measures about itself for one category.

			                 **Preconditions**

			                 - The caller has the Developer privilege.
			                 """);
		diagnostics.MapPost("/{category}/{**action}", ActionAsync)
			.Returns<ClearedCachesView>(description: "What `caches/clear` deleted; null for the other actions.",
				nullable: true)
			.Refuses(DiagnosticsCommandResult.Denied).Fails(RestErrors.NoSuchDiagnosticsAction, RestErrors.GcRateLimited)
			.WithSummary("Run Maintenance Action")
			.WithDescription("""
			                 Runs a maintenance action on the server.

			                 **Preconditions**

			                 - The caller has the Developer privilege.

			                 **Special Cases**

			                 - `gc/collect` collects garbage and can run once every 30 seconds.
			                 - `caches/clear` deletes cached files, which are rebuilt on demand, and answers with the number of files deleted.
			                 - `exceptions/reset` clears the tally of exceptions the server counted.
			                 """);
	}

	private const string CategoryText =
		"The category: process, gc, threadpool, runtime, exceptions, http, application, database, stable, irc, events, sessions or connections.";

	private static StreamEvent Sample(string description)
	{
		return new StreamEvent("snapshot", typeof(Dictionary<string, object>), description);
	}

	private static StreamEvent Bundle(string scope)
	{
		return new StreamEvent("bundle", typeof(Dictionary<string, object>),
			$"The newest sample {scope}, sent each second; the data is a list with one sample.", true);
	}

	private static async Task<object> SampleAsync(IDiagnosticsIntake intake, string? category,
		CancellationToken ct)
	{
		var sample = await intake.TakeSampleAsync(ct);
		return category is null ? sample.All : sample[category];
	}

	private static async Task<IResult> StreamAsync(HttpContext context, ISender sender, IDiagnosticsIntake intake,
		string? category)
	{
		var access = await sender.Send(new CheckDiagnosticsAccess(context.Session()), context.RequestAborted);
		if (access != DiagnosticsCommandResult.Ok) return access.Refusal();
		if (category is not null && !Categories.Contains(category, StringComparer.OrdinalIgnoreCase))
			return Api.Error(RestErrors.NoSuchDiagnosticsCategory);

		category = category?.ToLowerInvariant();
		return await context.StreamAsync($"diagnostics:{category ?? "all"}",
			async ct => (await SampleAsync(intake, category, ct), null), null,
			async ct => new SsePoll([new SseEvent(await SampleAsync(intake, category, ct))]));
	}

	/// <param name="category">The first part of the run: <c>gc</c>, <c>caches</c> or <c>exceptions</c>.</param>
	/// <param name="action">The rest of the run: <c>collect</c>, <c>clear</c> or <c>reset</c>.</param>
	internal static async Task<IResult> ActionAsync(HttpContext context, string category, string action, ISender sender,
		Admission admission)
	{
		var access = await sender.Send(new CheckDiagnosticsAccess(context.Session()), context.RequestAborted);
		if (access != DiagnosticsCommandResult.Ok) return access.Refusal();

		var actor = context.Session();
		switch ($"{category}/{action}".ToLowerInvariant())
		{
			case "gc/collect":
				if (admission.Admit(RateRule.GcCollect) is { Allowed: false } refused)
				{
					context.Response.Headers.RetryAfter = AdmissionRefusals.RetryAfterOf(refused);
					return Api.Error(RestErrors.GcRateLimited);
				}

				var collected = await sender.Send(new CollectGarbage(actor), context.RequestAborted);
				return collected == DiagnosticsCommandResult.Ok ? Api.Done("Garbage collected") : collected.Refusal();
			case "caches/clear":
				var (cleared, deleted) = await sender.Send(new ClearCaches(actor), context.RequestAborted);
				return cleared == DiagnosticsCommandResult.Ok ? Api.Ok(new ClearedCachesView(deleted), "Cache cleared") : cleared.Refusal();
			case "exceptions/reset":
				var reset = await sender.Send(new ResetExceptions(actor), context.RequestAborted);
				return reset == DiagnosticsCommandResult.Ok ? Api.Done("Exceptions reset") : reset.Refusal();
			default:
				return Api.Error(RestErrors.NoSuchDiagnosticsAction);
		}
	}
}

/// <summary>What clearing the caches removed.</summary>
/// <param name="Deleted">The number of cached files deleted.</param>
public sealed record ClearedCachesView(int Deleted);