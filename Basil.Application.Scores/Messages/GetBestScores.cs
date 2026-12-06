using Basil.Application.Shared.Actors;
using Basil.Domain.Scores;
using Basil.Shared.Structures.Cryptography;
using Mediator;

namespace Basil.Application.Scores.Messages;

/// <summary>Asks for the best passed play of <paramref name="Actor"/> on each of the beatmaps, one per beatmap and ruleset; beatmaps never played have none.</summary>
public sealed record GetBestScores(IActor Actor, IReadOnlyCollection<Md5Hash> BeatmapHashes)
	: IRequest<IReadOnlyList<ScoreRecord>>;
