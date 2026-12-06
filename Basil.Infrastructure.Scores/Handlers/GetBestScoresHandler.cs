using Basil.Application.Scores.Messages;
using Basil.Application.Scores.Persistence;
using Basil.Domain.Scores;
using Mediator;

namespace Basil.Infrastructure.Scores.Handlers;

internal sealed class GetBestScoresHandler(IScoreRepository scores)
	: IRequestHandler<GetBestScores, IReadOnlyList<ScoreRecord>>
{
	public async ValueTask<IReadOnlyList<ScoreRecord>> Handle(GetBestScores request, CancellationToken ct)
	{
		return request.BeatmapHashes.Count == 0
			? []
			: await scores.ListBestAsync(request.Actor.Record.Id, request.BeatmapHashes, ct);
	}
}
