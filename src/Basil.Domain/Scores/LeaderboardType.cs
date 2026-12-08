namespace Basil.Domain.Scores;

/// <summary>Which scores a beatmap leaderboard lists; the values carry the game numbering.</summary>
public enum LeaderboardType : byte
{
	/// <summary>The global list.</summary>
	Local = 0,

	/// <summary>The global list.</summary>
	Top = 1,

	/// <summary>Only scores set with the mods the player asked for.</summary>
	Mods = 2,

	/// <summary>Only the scores of the player and the player's friends.</summary>
	Friends = 3,

	/// <summary>Only the scores of players from the player's country.</summary>
	Country = 4
}
