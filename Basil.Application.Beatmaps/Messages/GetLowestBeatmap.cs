using Basil.Domain.Beatmaps;
using Mediator;

namespace Basil.Application.Beatmaps.Messages;

/// <summary>Gets the lowest difficulty of a set, the one with the lowest id.</summary>
/// <remarks>The answer says whether the set exists, and gives <see langword="null"/> as the beatmap when the set has no difficulty.</remarks>
public sealed record GetLowestBeatmap(int SetId) : IRequest<(bool SetFound, BeatmapRecord? Beatmap)>;
