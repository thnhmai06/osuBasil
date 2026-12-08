using Basil.Domain.Game;
using Basil.Domain.Spectating;
using Basil.Domain.Users;

namespace Basil.Host.Shared.Views;

/// <summary>What a spectate stream sends when it opens: the player and what they are doing.</summary>
/// <param name="User">The player.</param>
/// <param name="Status">What the player is doing in the game.</param>
public sealed record SpectateSnapshotView(SpectatedUserView User, SpectatedStatusView Status);

/// <summary>The player a spectate stream follows.</summary>
/// <param name="Id">The id of the account.</param>
/// <param name="Name">The name of the account.</param>
/// <param name="Country">The two-letter country code, in lower case.</param>
public sealed record SpectatedUserView(int Id, string Name, string Country);

/// <summary>What a player is doing in the game.</summary>
/// <param name="Activity">The kind of activity.</param>
/// <param name="Text">What the player shows, such as the beatmap being played; empty when there is none.</param>
/// <param name="BeatmapId">The id of the beatmap the activity is about; null when there is none.</param>
/// <param name="Mods">The mods the player chose; none when the activity has no beatmap.</param>
/// <param name="Mode">The game mode of the activity; standard when the activity has no beatmap.</param>
public sealed record SpectatedStatusView(
	UserActivity Activity,
	string Text,
	int? BeatmapId,
	GameMods Mods,
	GameMode Mode);

/// <summary>What the player's game client sent while a play went on: its replay frames and the latest score update.</summary>
/// <param name="Action">What the client reported with the frames.</param>
/// <param name="Sequence">The number of the update, which grows with each one the client sends.</param>
/// <param name="Frames">The replay frames, oldest first. Each frame is an array of five numbers: the key state bits, the drum state bits, the x and y position, and the time in milliseconds.</param>
/// <param name="Score">The latest score update.</param>
public sealed record SpectateReplayView(
	SpectatorAction Action,
	int Sequence,
	IReadOnlyList<object[]> Frames,
	SpectateScoreView Score);

/// <summary>A score update of the player who is being watched.</summary>
/// <param name="Time">The time in the play, in milliseconds.</param>
/// <param name="Total">The total score so far.</param>
/// <param name="Combo">The combo running now.</param>
/// <param name="MaxCombo">The highest combo so far.</param>
/// <param name="N300">The count of 300s.</param>
/// <param name="N100">The count of 100s.</param>
/// <param name="N50">The count of 50s.</param>
/// <param name="Geki">The count of gekis, the perfect 300s of mania.</param>
/// <param name="Katu">The count of katus.</param>
/// <param name="Miss">The count of misses.</param>
/// <param name="Hp">The health left.</param>
public sealed record SpectateScoreView(
	int Time,
	int Total,
	ushort Combo,
	ushort MaxCombo,
	int N300,
	int N100,
	int N50,
	int Geki,
	int Katu,
	int Miss,
	int Hp);
