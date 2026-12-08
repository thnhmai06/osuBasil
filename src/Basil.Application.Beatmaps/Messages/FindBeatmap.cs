using Basil.Domain.Beatmaps;
using Mediator;

namespace Basil.Application.Beatmaps.Messages;

public sealed record FindBeatmap(int BeatmapId) : IRequest<BeatmapRecord?>;