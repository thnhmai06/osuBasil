using Basil.Domain.Chat;
using Basil.Domain.Game;
using Basil.Domain.Multiplayer.Report.Matches;
using Basil.Domain.Multiplayer.Room;
using Basil.Domain.Scores;
using Basil.Domain.Users;
using Basil.Host.Shared.Views;

namespace Basil.Host.Rest.Http.Samples;

/// <summary>The scores, the tournament room and the match of the sample world: the semifinal of a fictional tournament, where Mirai (the creator) and Hoshino_Aki play against Nimbus and pixel_fox with kuroneko as referee.</summary>
internal static class SampleRooms
{
	public const int RoomId = 812;

	public const string RoomName = "Basil Cup 2026: Semifinal 1";

	public const string Password = "k7m2q9xd";

	/// <summary>The number of the room on the osu! wire, which the invite link carries.</summary>
	public const int WireId = 27;

	private static readonly DateTimeOffset MatchStart = SampleUsers.Now.AddHours(-3);

	private static readonly DateTimeOffset RoundStart = MatchStart.AddMinutes(18).AddSeconds(28);

	private static readonly DateTimeOffset ScoreTime = RoundStart.AddSeconds(148);

	private const GameMods RoundMods = GameMods.DoubleTime;

	public static readonly ScoreView MiraiScore = Score(9301, SampleUsers.Mirai, new HitCounts(574, 21, 2, 0, 0, 1), 9812447, 418,
		238.4);

	public static readonly ScoreView AkiScore = Score(9302, SampleUsers.Aki, new HitCounts(581, 16, 1, 0, 0, 0), 12031586,
		SampleBeatmaps.InsaneMaxCombo, 402.6);

	public static readonly ScoreView NimbusScore = Score(9303, SampleUsers.Nimbus, new HitCounts(566, 29, 3, 0, 0, 0), 11204933,
		SampleBeatmaps.InsaneMaxCombo, 351.8);

	public static readonly ScoreView PixelFoxScore = Score(9304, SampleUsers.PixelFox, new HitCounts(551, 38, 4, 0, 0, 5), 8945210,
		396, 214.9);

	/// <summary>A play of Hoshino_Aki outside the match, on another difficulty and with no mods.</summary>
	public static readonly ScoreView SoloScore = Score(9188, SampleUsers.Aki, new HitCounts(402, 9, 0, 0, 0, 0), 6120334, 586, 165.2,
		SampleBeatmaps.Hard.Id, GameMods.NoMod, SampleUsers.Now.AddDays(-3).AddHours(-4).AddMinutes(-12));

	private static readonly Dictionary<int, GameTeam> Teams = new()
	{
		[SampleUsers.Mirai.Id] = GameTeam.Red, [SampleUsers.Aki.Id] = GameTeam.Red,
		[SampleUsers.Nimbus.Id] = GameTeam.Blue, [SampleUsers.PixelFox.Id] = GameTeam.Blue
	};

	public static readonly ScoreView[] RoundScores = [AkiScore, NimbusScore, MiraiScore, PixelFoxScore];

	public static readonly IReadOnlyList<ScoreView> Scores = [PixelFoxScore, NimbusScore, AkiScore, MiraiScore, SoloScore];

	private static readonly RoundScoreView[] RoundScoreViews = [.. RoundScores.Select(OfRound)];

	public static readonly RoundEntryView Round = BuildRound();

	public static readonly RoomView Room = BuildRoom();

	public static readonly CreatedRoomView Created = BuildCreated();

	public static readonly ReportView Report = BuildReport();

	/// <summary>The match that ended before this one: a normal finished tournament match.</summary>
	public static readonly MatchView EarlierMatch = new(790, "Basil Cup 2026: Quarterfinal 3", false,
		SampleUsers.Now.AddDays(-2).AddHours(-5).AddMinutes(-30), SampleUsers.Now.AddDays(-2).AddHours(-4).AddMinutes(-5),
		SampleUsers.Ref(SampleUsers.Mirai));

	public static readonly IReadOnlyList<MatchView> Matches = [Report.Match, EarlierMatch];

	private static ScoreView Score(int id, UserRecord player, HitCounts hits, int total, int maxCombo, double pp,
		int beatmapId = 3851004, GameMods mods = RoundMods, DateTimeOffset? at = null)
	{
		var mode = GameMode.Standard;
		var fullCombo = hits.NumMiss == 0 && maxCombo == SampleBeatmaps.InsaneMaxCombo;
		return new ScoreView(id, player.Id, SampleBeatmaps.HashOf(beatmapId), mode, mods, total, (ushort)maxCombo,
			hits.CalculateAccuracy(mode, mods), GradeOf(hits, mods), true, fullCombo, at ?? ScoreTime, pp);
	}

	// The grade the osu! client gives a pass in the standard mode.
	private static Grade GradeOf(HitCounts hits, GameMods mods)
	{
		var total = hits.Num300 + hits.Num100 + hits.Num50 + hits.NumMiss;
		var ratio300 = (double)hits.Num300 / total;
		var ratio50 = (double)hits.Num50 / total;
		var silver = (mods & (GameMods.Hidden | GameMods.Flashlight | GameMods.FadeIn)) != GameMods.NoMod;
		if (hits.Num100 == 0 && hits.Num50 == 0 && hits.NumMiss == 0) return silver ? Grade.Xh : Grade.X;
		if (ratio300 > 0.9 && ratio50 <= 0.01 && hits.NumMiss == 0) return silver ? Grade.Sh : Grade.S;
		if ((ratio300 > 0.8 && hits.NumMiss == 0) || ratio300 > 0.9) return Grade.A;
		if ((ratio300 > 0.7 && hits.NumMiss == 0) || ratio300 > 0.8) return Grade.B;
		return ratio300 > 0.6 ? Grade.C : Grade.D;
	}

	private static RoundScoreView OfRound(ScoreView score)
	{
		return new RoundScoreView(score.UserId, Teams[score.UserId!.Value], score.TotalScore, score.MaxCombo, score.Accuracy,
			score.Grade, score.Passed, score.Id);
	}

	private static RoundEntryView BuildRound()
	{
		var red = RoundScoreViews.Where(score => score.Team == GameTeam.Red).Sum(score => (double)score.TotalScore);
		var blue = RoundScoreViews.Where(score => score.Team == GameTeam.Blue).Sum(score => (double)score.TotalScore);
		var verdict = new RoundVerdictView(null, red > blue ? GameTeam.Red : GameTeam.Blue, Math.Abs(red - blue), false, red, blue);
		return new RoundEntryView(0, RoundStart, SampleBeatmaps.InsaneHash, GameMode.Standard, RoundMods, GameTeamType.TeamVs,
			false, RoundStart, ScoreTime.AddSeconds(31), verdict, RoundScoreViews);
	}

	private static SlotView Seat(int index, UserRecord player, GameTeam team, RoomSlotStatus status, bool host)
	{
		return new SlotView(index, false, status, team, null, SampleUsers.Ref(player), host);
	}

	private static SlotView Empty(int index, bool locked)
	{
		return new SlotView(index, locked, null, null, null, null, false);
	}

	private static RoomView BuildRoom()
	{
		RoundMods.ThrowIfInvalid(GameMode.Standard);
		return new RoomView(RoomId, RoomName, false, true, false, false, SampleUsers.Ref(SampleUsers.Mirai),
			SampleUsers.Ref(SampleUsers.Mirai), [SampleUsers.Ref(SampleUsers.Kuroneko)],
			[SampleUsers.Ref(SampleUsers.TrollVex), SampleUsers.Ref(SampleUsers.Ghost)], SampleBeatmaps.Insane.Id,
			GameMode.Standard, RoundMods, false, GameTeamType.TeamVs, GameWinCondition.Score,
			[
				Seat(1, SampleUsers.Mirai, GameTeam.Red, RoomSlotStatus.Ready, true),
				Seat(2, SampleUsers.Aki, GameTeam.Red, RoomSlotStatus.Ready, false),
				Seat(3, SampleUsers.Nimbus, GameTeam.Blue, RoomSlotStatus.Ready, false),
				Seat(4, SampleUsers.PixelFox, GameTeam.Blue, RoomSlotStatus.NotReady, false),
				.. Enumerable.Range(5, 4).Select(index => Empty(index, false)),
				.. Enumerable.Range(9, 8).Select(index => Empty(index, true))
			]);
	}

	/// <summary>The room a request to open one answers with: only its creator is in it, as the host.</summary>
	private static CreatedRoomView BuildCreated()
	{
		const int id = 813;
		const string password = "p3w8n5hc";
		var room = new RoomView(id, "Basil Cup 2026: Semifinal 2", false, true, false, false, SampleUsers.Ref(SampleUsers.Mirai),
			SampleUsers.Ref(SampleUsers.Mirai), [], [], null, GameMode.Standard, GameMods.NoMod, false, GameTeamType.HeadToHead,
			GameWinCondition.Score,
			[
				new SlotView(1, false, RoomSlotStatus.NoMap, null, null, SampleUsers.Ref(SampleUsers.Mirai), true),
				.. Enumerable.Range(2, 15).Select(index => Empty(index, false))
			]);
		return new CreatedRoomView(room, password, $"osump://{WireId + 1}/{password}", RoomChannelRules.NameFor(id));
	}

	private static ReportView BuildReport()
	{
		var match = new MatchView(RoomId, RoomName, false, MatchStart, null, SampleUsers.Ref(SampleUsers.Mirai));
		var join = (UserRecord user, int minute, int second) =>
			new EventEntryView(MatchEventType.PlayerJoined, MatchStart.AddMinutes(minute).AddSeconds(second),
				SampleUsers.Ref(user), null, null);
		MatchEntryView[] entries =
		[
			new EventEntryView(MatchEventType.Created, MatchStart, SampleUsers.Ref(SampleUsers.Mirai), null, null),
			new EventEntryView(MatchEventType.HostGranted, MatchStart, SampleUsers.Ref(SampleUsers.Mirai),
				SampleUsers.Ref(SampleUsers.Mirai), null),
			new EventEntryView(MatchEventType.RefAdded, MatchStart.AddSeconds(28), SampleUsers.Ref(SampleUsers.Mirai),
				SampleUsers.Ref(SampleUsers.Kuroneko), null),
			join(SampleUsers.Aki, 2, 50), join(SampleUsers.Nimbus, 3, 7), join(SampleUsers.PixelFox, 3, 53),
			join(SampleUsers.TrollVex, 5, 50),
			new EventEntryView(MatchEventType.Kicked, MatchStart.AddMinutes(6).AddSeconds(32),
				SampleUsers.Ref(SampleUsers.Kuroneko), SampleUsers.Ref(SampleUsers.TrollVex), null),
			Round
		];
		return new ReportView(match, entries);
	}

	/// <summary>The entries a live stream of the match sends after the report: the room's beatmap changing for the next round.</summary>
	public static readonly IReadOnlyList<MatchEntryView> Bundle =
	[
		new SettingsEntryView(Room with { BeatmapId = SampleBeatmaps.Hard.Id })
	];
}
