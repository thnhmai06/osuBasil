using Basil.Domain.Beatmaps;
using Basil.Domain.Game;

namespace Basil.Host.Shared.Views;

/// <summary>A beatmapset: the beatmaps of one song by one mapper.</summary>
/// <param name="Id">The id of the beatmapset.</param>
/// <param name="Artist">The artist of the song.</param>
/// <param name="Title">The title of the song.</param>
/// <param name="Creator">The name of the mapper.</param>
/// <param name="Status">The ranking status of the beatmapset.</param>
/// <param name="Visible">Whether the beatmapset is shown to everyone; a hidden one, and its beatmaps, are shown only to those who manage beatmapsets.</param>
/// <param name="Locked">Whether the beatmapset is locked, which also locks its beatmaps; a locked beatmapset cannot be deleted.</param>
/// <param name="HasStoryboard">Whether the beatmapset has a storyboard.</param>
/// <param name="CreatedAt">When the beatmapset was added.</param>
/// <param name="UpdatedAt">When the beatmapset was last changed.</param>
public sealed record SetView(
	int Id,
	string Artist,
	string Title,
	string Creator,
	BeatmapsetStatus Status,
	bool Visible,
	bool Locked,
	bool HasStoryboard,
	DateTimeOffset CreatedAt,
	DateTimeOffset UpdatedAt)
{
	public static SetView Of(BeatmapsetRecord set)
	{
		return new SetView(set.Id, set.Metadata.Artist, set.Metadata.Title, set.Metadata.Creator, set.Status,
			set.Visible,
			set.Locked, set.Assets.HasStoryboard, set.CreatedAt, set.UpdatedAt);
	}
}

/// <summary>One beatmap: a difficulty of a beatmapset.</summary>
/// <param name="Id">The id of the beatmap.</param>
/// <param name="Version">The name of the difficulty.</param>
/// <param name="Mode">The game mode the beatmap is played in.</param>
/// <param name="Stars">The star rating; null when it is not calculated yet.</param>
/// <param name="Bpm">The beats per minute; null when it is not known.</param>
/// <param name="Ar">The approach rate; null when it is not known.</param>
/// <param name="Cs">The circle size, or the key count in mania; null when it is not known.</param>
/// <param name="Od">The overall difficulty; null when it is not known.</param>
/// <param name="Hp">The HP drain; null when it is not known.</param>
/// <param name="LengthSeconds">The length of the playable part in seconds; null when it is not known.</param>
/// <param name="Visible">Whether the beatmap itself is shown to everyone; it is also hidden when its beatmapset is.</param>
/// <param name="Locked">Whether the beatmap itself is locked; it is also locked when its beatmapset is.</param>
/// <param name="Set">The beatmapset the beatmap belongs to; null when the answer does not carry it.</param>
public sealed record BeatmapView(
	int Id,
	string Version,
	GameMode Mode,
	double? Stars,
	double? Bpm,
	double? Ar,
	double? Cs,
	double? Od,
	double? Hp,
	double? LengthSeconds,
	bool Visible,
	bool Locked,
	SetView? Set)
{
	public static BeatmapView Of(BeatmapRecord map, bool withSet)
	{
		var d = map.Metadata.Difficulty;
		return new BeatmapView(map.Id, map.Metadata.VersionName, map.Metadata.Mode, d?.Star, d?.Bpm, d?.Ar, d?.Cs,
			d?.Od, d?.Hp, d?.Length.TotalSeconds, map.Visible, map.Locked, withSet ? SetView.Of(map.Beatmapset) : null);
	}
}

/// <summary>A beatmapset together with its beatmaps.</summary>
/// <param name="Set">The beatmapset.</param>
/// <param name="Beatmaps">The beatmaps of the set.</param>
public sealed record SetDetailView(SetView Set, IReadOnlyList<BeatmapView> Beatmaps);