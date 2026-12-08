using Basil.Protocol.Game.Stable.Models.Web;
using Basil.Protocol.Game.Stable.Wire.Web;

namespace Basil.Protocol.Game.Stable.Tests.Wire.Web;

// Source: bancho.py app/api/domains/osu.py (format_scores_response, SCORE_LISTING_FMTSTR, DIRECT_*, chart_entry,
// the submission charts) and docs/reference/servers/osu-stable-wire.md. Basil keeps no play counts, rating (10.0)
// or chart URLs.
[Trait("Technique", "Mutation")]
public sealed class OsuWebWriterTests
{
	private static readonly LeaderboardRow Full = new(11, "ann", 1000, 50, 1, 2, 3, 4, 5, 6, true, 64, 7, 1, 1700000000);
	private static readonly LeaderboardRow Broken = new(12, "bob", 900, 40, 0, 0, 9, 1, 0, 0, false, 0, 8, 2, 1700000001);

	private const string FullText = "11|ann|1000|50|1|2|3|4|5|6|1|64|7|1|1700000000|1";
	private const string BrokenText = "12|bob|900|40|0|0|9|1|0|0|0|0|8|2|1700000001|1";

	private static LeaderboardReply Reply(IReadOnlyList<LeaderboardRow> rows, LeaderboardRow? best)
	{
		return new LeaderboardReply(2, 100, 200, "Song [Hard]", rows, best);
	}

	[Fact]
	public void M1_GS_01_Leaderboard_WithPersonalBest_ListsItBeforeTheScores()
	{
		OsuWebWriter.Leaderboard(Reply([Full, Broken], Broken)).Should().Be(
			$"2|false|100|200|2|0|\n0\nSong [Hard]\n10.0\n{BrokenText}\n{FullText}\n{BrokenText}");
	}

	[Fact]
	public void M1_GS_02_Leaderboard_WithoutPersonalBest_LeavesItsLineEmpty()
	{
		OsuWebWriter.Leaderboard(Reply([Full], null)).Should().Be(
			$"2|false|100|200|1|0|\n0\nSong [Hard]\n10.0\n\n{FullText}");
	}

	[Fact]
	public void M1_GS_03_Leaderboard_WithoutScores_EndsWithTwoEmptyLines()
	{
		OsuWebWriter.Leaderboard(Reply([], Full)).Should().Be("2|false|100|200|0|0|\n0\nSong [Hard]\n10.0\n\n");
	}

	[Fact]
	public void M1_GS_04_FriendsAndBeatmapInfo_WriteOneLinePerEntry()
	{
		OsuWebWriter.Friends([3, 4]).Should().Be("3\n4");
		OsuWebWriter.BeatmapInfo([new BeatmapInfoLine(1, 10, 20, "abc", 2, ["N", "A", "S", "X"])])
			.Should().Be("1|10|20|abc|2|N|A|S|X");
	}

	private static DirectSet Set(bool video, IReadOnlyList<DirectDifficulty>? difficulties)
	{
		return new DirectSet(5, "a|b", "title", "maker", 1,
			new DateTimeOffset(2024, 3, 4, 5, 6, 7, TimeSpan.Zero), video, difficulties);
	}

	[Theory]
	[InlineData(false, "5.osz|aIb|title|maker|1|10.0|2024-03-04 05:06:07|5|0|0|0|0|0")]
	[InlineData(true, "5.osz|aIb|title|maker|1|10.0|2024-03-04 05:06:07|5|0|1|0|0|0")]
	public void M1_GS_05_DirectList_PutsTheHeaderFirstThenEachSet(bool video, string line)
	{
		OsuWebWriter.DirectList(101, [Set(video, null)]).Should().Be("101\n" + line);
	}

	[Fact]
	public void M1_GS_06_DirectLine_AppendsCommaSeparatedDifficulties()
	{
		var line = OsuWebWriter.DirectLine(Set(false,
			[new DirectDifficulty(1.5, "Easy", 2, 3, 4, 5, 0), new DirectDifficulty(6.25, "x|y", 4, 8, 9, 6, 3)]));

		// bancho.py writes the difficulty keys in lower case, so the case is not pinned.
		line.Should().BeEquivalentTo(
			"5.osz|aIb|title|maker|1|10.0|2024-03-04 05:06:07|5|0|0|0|0|0|" +
			"[1.50⭐] Easy {CS: 2 / OD: 3 / AR: 4 / HP: 5}@0,[6.25⭐] xIy {CS: 4 / OD: 8 / AR: 9 / HP: 6}@3");
	}

	[Fact]
	public void M1_GS_07_Submission_WritesBothChartsWithEmptyZeroValues()
	{
		var beatmap = new SubmissionChart("beatmap", "Beatmap Ranking",
		[
			new ChartEntry("rank", null, 3),
			new ChartEntry("maxCombo", 0, 120),
			new ChartEntry("accuracy", 0.001, 98.123, ChartValueKind.Fixed),
			new ChartEntry("pp", null, 100, ChartValueKind.Fixed)
		], 77);
		var overall = new SubmissionChart("overall", "Overall Ranking", [new ChartEntry("rank", 5, 4)], null);

		var text = OsuWebWriter.Submission(new SubmissionReply(100, 200,
			new DateTimeOffset(2024, 3, 4, 5, 6, 7, TimeSpan.Zero), beatmap, overall));

		text.Should().Be(
			"beatmapId:100|beatmapSetId:200|beatmapPlaycount:0|beatmapPasscount:0|approvedDate:2024-03-04 05:06:07|\n|" +
			"chartId:beatmap|chartName:Beatmap Ranking|rankBefore:|rankAfter:3|maxComboBefore:|maxComboAfter:120|" +
			"accuracyBefore:|accuracyAfter:98.12|ppBefore:|ppAfter:100.0|onlineScoreId:77|\n|" +
			"chartId:overall|chartName:Overall Ranking|rankBefore:5|rankAfter:4|achievements-new:");
	}
}
