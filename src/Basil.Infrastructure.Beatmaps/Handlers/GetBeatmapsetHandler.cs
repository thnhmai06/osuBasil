using Basil.Application.Beatmaps.Messages;
using Basil.Application.Beatmaps.Persistence;
using Mediator;

namespace Basil.Infrastructure.Beatmaps.Handlers;

internal sealed class GetBeatmapsetHandler(IBeatmapsetRepository sets, IBeatmapRepository beatmaps)
	: IRequestHandler<GetBeatmapset, BeatmapsetDetail?>
{
	public async ValueTask<BeatmapsetDetail?> Handle(GetBeatmapset request, CancellationToken ct)
	{
		if (await sets.GetAsync(request.SetId, ct) is not { } set)
			return null;

		var list = await beatmaps.ListAsync(set, ct);
		return new BeatmapsetDetail(set,
			[.. list.OrderBy(map => map.Id)]);
	}
}