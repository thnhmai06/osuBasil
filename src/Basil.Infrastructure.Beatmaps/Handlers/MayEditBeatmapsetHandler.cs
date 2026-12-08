using Basil.Application.Beatmaps.Messages;
using Basil.Application.Beatmaps.Objects;
using Mediator;

namespace Basil.Infrastructure.Beatmaps.Handlers;

internal sealed class MayEditBeatmapsetHandler(Beatmapsets beatmapsets)
	: IRequestHandler<MayEditBeatmapset, BeatmapsetEditResult>
{
	public ValueTask<BeatmapsetEditResult> Handle(MayEditBeatmapset request, CancellationToken ct)
	{
		return ValueTask.FromResult(beatmapsets.ScopeTo(request.Actor, request.SetId).MayEdit());
	}
}
