using Basil.Application.Beatmaps.Objects;
using Basil.Application.Beatmaps.Persistence;
using Basil.Application.Shared.Actors;
using Basil.Application.Shared.Paging;
using Basil.Domain.Beatmaps;
using Mediator;

namespace Basil.Application.Beatmaps.Messages;

/// <summary>Searches beatmapsets and returns the page with the details of its sets.</summary>
public sealed record SearchBeatmapsetsDirect(IActor Actor, BeatmapQuery Query, PageRequest Page)
	: IRequest<(Page<BeatmapsetRecord> Page, IReadOnlyList<BeatmapsetDetail> Details)>;