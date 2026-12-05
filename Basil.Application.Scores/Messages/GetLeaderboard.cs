using Basil.Application.Shared.Actors;
using Basil.Domain.Beatmaps;
using Basil.Domain.Game;
using Basil.Domain.Scores;
using Basil.Shared.Structures.Cryptography;
using Mediator;

namespace Basil.Application.Scores.Messages;

/// <summary>Asks for the leaderboard of a beatmap as <paramref name="Actor"/> sees it; <paramref name="Mods"/> matters only for <see cref="LeaderboardType.Mods"/>.</summary>
public sealed record GetLeaderboard(IActor Actor, Md5Hash BeatmapHash, GameMode Mode, GameMods Mods, LeaderboardType Type)
	: IRequest<Leaderboard?>;

/// <summary>The leaderboard of a beatmap; <see cref="HasLeaderboard"/> is false when the beatmap's status lists none, and then there are no entries; <see cref="PersonalBest"/> is the asking player's own best score on it, or <see langword="null"/> when there is none.</summary>
public sealed record Leaderboard(BeatmapRecord Beatmap, IReadOnlyList<LeaderboardEntry> Entries,
	PersonalBest? PersonalBest = null)
{
	/// <summary>True when scores on the beatmap are listed.</summary>
	public bool HasLeaderboard => Beatmap.Beatmapset.Status.HasLeaderboard();
}

public sealed record LeaderboardEntry(ScoreRecord Score, string PlayerName);

/// <summary>The asking player's own best score; <paramref name="Rank"/> is its place on the board, or one past the last listed place when it is not among the listed scores.</summary>
public sealed record PersonalBest(LeaderboardEntry Entry, int Rank);