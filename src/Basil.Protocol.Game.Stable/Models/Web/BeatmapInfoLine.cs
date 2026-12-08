namespace Basil.Protocol.Game.Stable.Models.Web;

/// <summary>One beatmap of the answer to a beatmap info request.</summary>
/// <param name="Index">The place of the beatmap's file name in the request.</param>
/// <param name="MapId">The beatmap id.</param>
/// <param name="MapSetId">The beatmapset id.</param>
/// <param name="Checksum">The MD5 of the beatmap.</param>
/// <param name="RankedStatus">The ranked status number of the beatmapset, in the osu!api numbering.</param>
/// <param name="Grades">The player's best grade in each of the four rulesets, in the client's mode order; "N" when none.</param>
public sealed record BeatmapInfoLine(
	short Index,
	int MapId,
	int MapSetId,
	string Checksum,
	int RankedStatus,
	IReadOnlyList<string> Grades);
