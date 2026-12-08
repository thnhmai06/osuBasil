using Basil.Application.Beatmaps.Objects;
using Basil.Application.Shared.Actors;
using Mediator;

namespace Basil.Application.Beatmaps.Messages;

/// <summary>Asks whether an actor may edit a beatmapset, so a refused edit is not read.</summary>
public sealed record MayEditBeatmapset(IActor Actor, int SetId) : IRequest<BeatmapsetEditResult>;
