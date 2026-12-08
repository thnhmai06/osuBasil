using Basil.Domain.Game;
using Basil.Domain.Scores;

namespace Basil.Host.Shared.Views;

/// <summary>A score a player set on a beatmap.</summary>
/// <param name="Id">The id of the score.</param>
/// <param name="UserId">The id of the player; null when the account no longer exists.</param>
/// <param name="BeatmapHash">The MD5 hash of the beatmap file the score was set on; null when it is not known.</param>
/// <param name="Mode">The game mode the score was set in.</param>
/// <param name="Mods">The mods the player played with.</param>
/// <param name="TotalScore">The total score.</param>
/// <param name="MaxCombo">The highest combo reached.</param>
/// <param name="Accuracy">The accuracy as a percentage from 0 to 100.</param>
/// <param name="Grade">The grade of the play.</param>
/// <param name="Passed">Whether the play was passed.</param>
/// <param name="FullCombo">Whether the play had no combo break.</param>
/// <param name="Timestamp">When the score was set.</param>
/// <param name="Pp">The performance points; null when they are not calculated yet or cannot be.</param>
public sealed record ScoreView(
	int Id,
	int? UserId,
	string? BeatmapHash,
	GameMode Mode,
	GameMods Mods,
	int TotalScore,
	ushort MaxCombo,
	double Accuracy,
	Grade Grade,
	bool Passed,
	bool FullCombo,
	DateTimeOffset Timestamp,
	double? Pp)
{
	public static ScoreView Of(ScoreRecord score)
	{
		var v = score.Value;
		return new ScoreView(score.Id, v.UserId, v.BeatmapHash?.HashValue, v.Mode, v.Mods,
			v.LastState.TotalScore,
			v.LastState.MaxCombo, v.Accuracy, v.Grade, v.IsPassed, v.LastState.IsFullCombo, v.Timestamp,
			v.PerformancePoints);
	}
}