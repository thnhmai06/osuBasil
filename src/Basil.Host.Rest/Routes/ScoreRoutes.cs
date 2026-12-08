using Basil.Host.Shared.Http;
using Basil.Application.Scores.Messages;
using Basil.Application.Scores.Objects;
using Basil.Application.Shared.Paging;
using Basil.Gateway.Limits;
using Basil.Host.Rest.Http;
using Basil.Host.Shared.Views;
using Mediator;

namespace Basil.Host.Rest.Routes;

internal static class ScoreRoutes
{
	public static void MapScores(this RouteGroupBuilder v1)
	{
		var scores = v1.MapGroup("/scores").WithTags("Scores");
		scores.MapGet("/", ListAsync).Admitted(WorkClass.Listing).ReturnsList<ScoreView>()
			.Fails(RestErrors.NoSuchBeatmap, RestErrors.NoSuchUser).WithSummary("List Scores")
			.WithDescription("""
			                 Browses the scores players have set.

			                 **Business Rules**

			                 - Without `beatmap`, the newest score comes first.
			                 - With `beatmap`, the highest total score comes first; of equal scores, the earlier one.
			                 - Leave out `beatmap` and `user` to list every score.
			                 """);
		scores.MapPost("/performance/recalculate", RecalculateAsync)
			.Returns<object>(202).Refuses(ScoreRecalculationResult.Denied, ScoreRecalculationResult.Busy)
			.WithSummary("Recalculate Score Performance")
			.WithDescription("""
			                 Calculates the pp of scores.

			                 **Preconditions**

			                 - The caller has the Developer privilege.

			                 **Business Rules**

			                 - It covers the scores that have no pp, or every score when `all` is `true`.
			                 - A score whose beatmap or difficulty file the server does not have keeps the pp it has.
			                 - Running it again gives the same result.

			                 **Behavior**

			                 - The work continues after the answer; only one calculation runs at a time.
			                 """);
		scores.MapGet("/{id:int}", GetAsync).Returns<ScoreView>().Fails(RestErrors.NoSuchScore)
			.WithSummary("Get Score");
		scores.MapGet("/{id:int}/replay", ReplayAsync).Fails(RestErrors.NoSuchScore, RestErrors.ScoreHasNoReplay)
			.ReturnsFile("The replay as an `.osr` file.", "application/octet-stream")
			.WithSummary("Download Score Replay");
	}

	/// <param name="beatmap">Only the scores on this beatmap, by its id.</param>
	/// <param name="user">Only the scores of this player, by their id.</param>
	internal static async Task<IResult> ListAsync(HttpContext context, int? beatmap, int? user, int? offset, int? limit,
		ISender sender)
	{
		var (page, error) = Targets.Paging(offset, limit);
		if (error is not null) return error;

		var listing = await sender.Send(new ListScores(beatmap, user, page!), context.RequestAborted);
		return listing.Outcome switch
		{
			ScoreListResult.NoBeatmap => Api.Error(RestErrors.NoSuchBeatmap),
			ScoreListResult.NoUser => Api.Error(RestErrors.NoSuchUser),
			_ => Api.Paged(
				new Page<ScoreView>([.. listing.Scores!.Items.Select(ScoreView.Of)],
					listing.Scores.HasNext), page!)
		};
	}

	/// <param name="all">Whether to recalculate every score, not only those without pp. Defaults to false.</param>
	internal static async Task<IResult> RecalculateAsync(HttpContext context, bool? all, ISender sender)
	{
		var result = await sender.Send(new RecalculateScorePerformance(context.Session(),
			all == true ? ScorePerformanceScope.All : ScorePerformanceScope.Missing), context.RequestAborted);
		return result == ScoreRecalculationResult.Ok ? Api.Accepted("Calculation started") : result.Refusal();
	}

	/// <param name="id">The id of the score.</param>
	internal static async Task<IResult> GetAsync(HttpContext context, int id, ISender sender)
	{
		return await sender.Send(new GetScore(id), context.RequestAborted) is { } score
			? Api.Ok(ScoreView.Of(score))
			: Api.Error(RestErrors.NoSuchScore);
	}

	/// <param name="id">The id of the score.</param>
	internal static async Task<IResult> ReplayAsync(HttpContext context, int id, ISender sender)
	{
		if (await sender.Send(new GetScore(id), context.RequestAborted) is null) return Api.Error(RestErrors.NoSuchScore);

		var stream = await sender.Send(new OpenReplay(id), context.RequestAborted);
		return stream is null
			? Api.Error(RestErrors.ScoreHasNoReplay)
			: StoredFile.Send(context, stream, "application/octet-stream", $"{id}.osr");
	}
}