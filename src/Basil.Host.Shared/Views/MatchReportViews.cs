using System.Text.Json.Serialization;
using Basil.Domain.Game;
using Basil.Domain.Multiplayer.Report.Matches;
using Basil.Domain.Scores;

namespace Basil.Host.Shared.Views;

/// <summary>The report of a match: the match and what happened in it, in time order.</summary>
/// <param name="Match">The match.</param>
/// <param name="Entries">The rounds and events of the match, oldest first.</param>
public sealed record ReportView(MatchView Match, IReadOnlyList<MatchEntryView> Entries);

/// <summary>One thing that happened in a match; its <c>type</c> tells which kind it is.</summary>
[JsonDerivedType(typeof(RoundEntryView))]
[JsonDerivedType(typeof(EventEntryView))]
[JsonDerivedType(typeof(ScoreEntryView))]
[JsonDerivedType(typeof(SettingsEntryView))]
[JsonDerivedType(typeof(ClosedEntryView))]
public abstract record MatchEntryView;

/// <summary>The values of <c>type</c> of a match entry.</summary>
public static class MatchEntryTypes
{
	public const string Round = "round";

	public const string Event = "event";

	public const string Score = "score";

	public const string Settings = "settings";

	public const string Closed = "closed";
}

/// <summary>A round of a match, with its scores and verdict.</summary>
/// <param name="Index">The number of the round in the match, from 0.</param>
/// <param name="Timestamp">When the entry was recorded, which is when the round started.</param>
/// <param name="BeatmapHash">The MD5 hash of the beatmap file the round was played on.</param>
/// <param name="Mode">The game mode of the round.</param>
/// <param name="Mods">The mods every player played with.</param>
/// <param name="TeamType">How the players were grouped.</param>
/// <param name="Aborted">Whether the round was aborted.</param>
/// <param name="StartedAt">When the round started.</param>
/// <param name="EndedAt">When the round ended; null while it is being played.</param>
/// <param name="Verdict">Who won; null until the round has a result.</param>
/// <param name="Scores">The scores of the round, best first once the round has a result.</param>
public sealed record RoundEntryView(
	int Index,
	DateTimeOffset Timestamp,
	string BeatmapHash,
	GameMode Mode,
	GameMods Mods,
	GameTeamType TeamType,
	bool Aborted,
	DateTimeOffset StartedAt,
	DateTimeOffset? EndedAt,
	RoundVerdictView? Verdict,
	IReadOnlyList<RoundScoreView> Scores) : MatchEntryView
{
	/// <summary>The kind of entry: <c>round</c>.</summary>
	[JsonPropertyOrder(-1)]
	public string Type => MatchEntryTypes.Round;
}

/// <summary>Who won a round and by how much.</summary>
/// <param name="WinnerId">The id of the winning player in a round where players compete alone; null for a draw or a team round.</param>
/// <param name="Winner">The winning team in a team round; null for a draw or a round where players compete alone.</param>
/// <param name="Margin">How far the winner is ahead in the metric of the win condition; 0 for a draw.</param>
/// <param name="IsDraw">Whether no side won.</param>
/// <param name="RedScore">The total of the red team in a team round; null otherwise.</param>
/// <param name="BlueScore">The total of the blue team in a team round; null otherwise.</param>
public sealed record RoundVerdictView(
	int? WinnerId,
	GameTeam? Winner,
	double Margin,
	bool IsDraw,
	double? RedScore,
	double? BlueScore);

/// <summary>A score a player set in a round.</summary>
/// <param name="UserId">The id of the player; null when the account no longer exists.</param>
/// <param name="Team">The team of the player; null in a round where players compete alone.</param>
/// <param name="TotalScore">The total score.</param>
/// <param name="MaxCombo">The highest combo reached.</param>
/// <param name="Accuracy">The accuracy as a percentage from 0 to 100.</param>
/// <param name="Grade">The grade of the play.</param>
/// <param name="Passed">Whether the play was passed.</param>
/// <param name="ScoreId">The id of the score, which <c>GET /v1/scores/{id}</c> reads.</param>
public sealed record RoundScoreView(
	int? UserId,
	GameTeam? Team,
	int TotalScore,
	ushort MaxCombo,
	double Accuracy,
	Grade Grade,
	bool Passed,
	int ScoreId);

/// <summary>Something that happened in a match outside a round: a player joining, a referee added, the room closing.</summary>
/// <param name="EventType">What happened.</param>
/// <param name="Timestamp">When it happened.</param>
/// <param name="Actor">The account that caused it; null when no account did.</param>
/// <param name="Target">The account it happened to; null when it concerns no one in particular.</param>
/// <param name="Detail">Further text about the event; null when there is none.</param>
public sealed record EventEntryView(
	MatchEventType EventType,
	DateTimeOffset Timestamp,
	UserRef? Actor,
	UserRef? Target,
	string? Detail) : MatchEntryView
{
	/// <summary>The kind of entry: <c>event</c>.</summary>
	[JsonPropertyOrder(-1)]
	public string Type => MatchEntryTypes.Event;
}

/// <summary>A score submitted in a round that is being played; it arrives in a live stream only.</summary>
/// <param name="Round">The number of the round the score belongs to.</param>
/// <param name="Score">The score.</param>
public sealed record ScoreEntryView(int Round, RoundScoreView Score) : MatchEntryView
{
	/// <summary>The kind of entry: <c>score</c>.</summary>
	[JsonPropertyOrder(-1)]
	public string Type => MatchEntryTypes.Score;
}

/// <summary>The settings of the room changed; it arrives in a live stream only.</summary>
/// <param name="Room">The room as it is after the change.</param>
public sealed record SettingsEntryView(RoomView Room) : MatchEntryView
{
	/// <summary>The kind of entry: <c>settings</c>.</summary>
	[JsonPropertyOrder(-1)]
	public string Type => MatchEntryTypes.Settings;
}

/// <summary>The match ended because its room closed; it is the last item of a live stream.</summary>
public sealed record ClosedEntryView : MatchEntryView
{
	/// <summary>The kind of entry: <c>closed</c>.</summary>
	[JsonPropertyOrder(-1)]
	public string Type => MatchEntryTypes.Closed;
}
