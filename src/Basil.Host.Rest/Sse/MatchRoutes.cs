using System.Text.Json;
using Basil.Application.Multiplayer.Messages;
using Basil.Application.Multiplayer.Persistence;
using Basil.Application.Shared.Paging;
using Basil.Domain.Game;
using Basil.Domain.Multiplayer.Report.Matches;
using Basil.Domain.Multiplayer.Report.Rounds;
using Basil.Domain.Multiplayer.Room;
using Basil.Gateway.Limits;
using Basil.Host.Rest.Http;
using Basil.Host.Shared.Views;
using Mediator;

namespace Basil.Host.Rest.Sse;

internal static class MatchRoutes
{
	public static void MapMatches(this RouteGroupBuilder v1)
	{
		var matches = v1.MapGroup("/matches").WithTags("Matches");
		matches.MapGet("/", ListAsync).Admitted(WorkClass.Listing).ReturnsList<MatchView>().WithSummary("List Matches")
			.WithDescription("""
			                 Browses the matches that rooms have played, running and ended.

			                 **Business Rules**

			                 - A private match is listed only to those who took part in it or manage it, and to users with the Tournament privilege.
			                 """);
		matches.MapGet("/{id:int}", ReportAsync).Sse().Fails(RestErrors.NoSuchMatch, RestErrors.TooManyStreams)
			.Emits(
				new StreamEvent("snapshot", typeof(ReportView),
					"The match with its report: every round and event so far, in time order, each with the `id` of the last entry in its `id:` line. Sent once, when the stream opens."),
				new StreamEvent("bundle", typeof(MatchEntryView),
					"What happened since the previous bundle, oldest first, sent up to once a second: rounds started, aborted and decided, scores, people joining, leaving and being removed, referee and host changes, and changes of the room's settings. A round is sent whole each time it changes, so a client replaces the round with the same `index`. A `closed` entry ends the stream.",
					true))
			.AnswersEmpty(StatusCodes.Status204NoContent,
				"The match has ended and the client already has its last entry (`Last-Event-ID`); a browser stops reconnecting.")
			.WithSummary("Stream Match Report")
			.WithDescription("""
			                 Follows the report of one match: its rounds, scores and events.

			                 **Behavior**

			                 - A running match keeps the stream open until it ends.
			                 - An ended match sends its report once and closes the stream.
			                 - A client that reconnects to an ended match it has fully read gets no content, so it stops reconnecting.

			                 **Business Rules**

			                 - A private match can be followed only by those who may view it; for everyone else it does not exist.
			                 """);
	}

	/// <param name="query">Filters: <c>ended:</c> and <c>private:</c>, each with <c>yes</c> or <c>no</c>.</param>
	internal static async Task<IResult> ListAsync(HttpContext context, string? query, int? offset, int? limit,
		ISender sender)
	{
		var (page, error) = Targets.Paging(offset, limit);
		if (error is not null) return error;

		var (result, found) = await sender.Send(
			new ListMatches(context.Session(), MatchQuery.Parse(query ?? string.Empty), page!),
			context.RequestAborted);
		return result == RoomActionResult.Ok
			? Api.Paged(new Page<MatchView>([.. found!.Items.Select(MatchView.Of)], found.HasNext), page!)
			: result.Refusal();
	}

	private static RoundVerdictView VerdictOf(RoundResult result)
	{
		var winnerId = (result as HeadToHeadResult)?.WinnerId;
		var team = result as TeamVersusResult;
		return new RoundVerdictView(winnerId, team?.Winner, result.WinMargin, result.IsDraw,
			team?.TeamScores[GameTeam.Red].TotalScore, team?.TeamScores[GameTeam.Blue].TotalScore);
	}

	internal static RoundScoreView ScoreOf(RoundScore s)
	{
		return new RoundScoreView(s.Score.Value.UserId, s.Team, s.Score.Value.LastState.TotalScore,
			s.Score.Value.LastState.MaxCombo, s.Score.Value.Accuracy, s.Score.Value.Grade, s.Score.Value.IsPassed,
			s.Score.Id);
	}

	internal static string KeyOf(int matchId)
	{
		return $"match:{matchId}";
	}

	internal static MatchEntryView EntryOf(MatchReportEntry reported)
	{
		switch (reported.Entry)
		{
			case Round round:
				return new RoundEntryView(round.Index, reported.Entry.Timestamp, round.BeatmapHash.HashValue,
					round.Settings.Mode, round.Settings.Mods, round.Settings.TeamType, round.Aborted,
					round.StartedAt, round.EndedAt, round.Result is { } r ? VerdictOf(r) : null,
					[.. (round.Result?.Scores ?? reported.Scores).Select(ScoreOf)]);
			case MatchEvent e:
				return new EventEntryView(e.Type, e.Timestamp, e.Actor is null ? null : UserRef.Of(e.Actor),
					e.Target is null ? null : UserRef.Of(e.Target), e.Detail);
			default:
				throw new InvalidOperationException("Unknown match entry.");
		}
	}

	/// <param name="id">The id of the match, which is the id of its room.</param>
	internal static async Task<IResult> ReportAsync(HttpContext context, int id, ISender sender)
	{
		var ct = context.RequestAborted;
		var connection = context.Session();
		if (await sender.Send(new GetMatchReport(connection, id), ct) is not { } report)
			return Api.Error(RestErrors.NoSuchMatch);

		var lastId = report.Total == 0 ? null : (report.Total - 1).ToString();
		if (report.Match.Value.EndedAt is not null) return Ended(context, report, lastId);

		return await context.StreamAsync(KeyOf(id), async token =>
		{
			var snapshot = await sender.Send(new GetMatchReport(connection, id), token);
			if (snapshot is null) return (new ReportView(MatchView.Of(report.Match), []), null);

			return (SnapshotOf(snapshot), snapshot.Total == 0 ? null : (snapshot.Total - 1).ToString());
		});
	}

	private static ReportView SnapshotOf(MatchReportSnapshot report)
	{
		return new ReportView(MatchView.Of(report.Match), [.. report.Entries.Select(EntryOf)]);
	}

	// An ended match has no root: its report never changes, so the snapshot is built and the stream ends.
	private static IResult Ended(HttpContext context, MatchReportSnapshot report, string? lastId)
	{
		if (lastId is not null && context.Request.Headers["Last-Event-ID"].ToString() == lastId)
			return Results.StatusCode(StatusCodes.Status204NoContent);

		return new SnapshotOnlyResult(SseHub.Frame("snapshot", lastId,
			JsonSerializer.SerializeToUtf8Bytes(SnapshotOf(report), Api.Json)));
	}
}