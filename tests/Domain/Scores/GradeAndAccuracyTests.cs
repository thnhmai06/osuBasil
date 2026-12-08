using Basil.Domain.Game;
using Basil.Domain.Scores;

namespace Basil.Domain.Tests.Scores;

public sealed class GradeAndAccuracyTests
{
	// Hand-written input/output pairs derived from osu! wiki accuracy rules (never copying the implementation formula).
	[Theory]
	[Trait("Technique", "EP")]
	[Trait("Story", "SCORE-1")]
	[Trait("Source", "osu! wiki - Accuracy")]
	// Standard: 100 * (300*n300 + 100*n100 + 50*n50) / (300 * (n300 + n100 + n50 + nmiss)); geki/katu ignored.
	[InlineData(GameMode.Standard, GameMods.NoMod, 100, 0, 0, 0, 0, 0, 100.0)]
	[InlineData(GameMode.Standard, GameMods.NoMod, 0, 0, 0, 0, 0, 10, 0.0)]
	[InlineData(GameMode.Standard, GameMods.NoMod, 0, 0, 0, 0, 0, 0, 0.0)]
	[InlineData(GameMode.Standard, GameMods.NoMod, 6, 3, 0, 0, 0, 1, 70.0)]
	[InlineData(GameMode.Standard, GameMods.NoMod, 8, 1, 1, 0, 0, 0, 85.0)]
	[InlineData(GameMode.Standard, GameMods.NoMod, 60, 15, 15, 99, 88, 10, 67.5)]
	// Taiko: 100 * (n300 + 0.5*n100) / (n300 + n100 + nmiss); n50/geki/katu ignored.
	[InlineData(GameMode.Taiko, GameMods.NoMod, 100, 0, 0, 0, 0, 0, 100.0)]
	[InlineData(GameMode.Taiko, GameMods.NoMod, 0, 0, 0, 0, 0, 0, 0.0)]
	[InlineData(GameMode.Taiko, GameMods.NoMod, 7, 2, 5, 9, 8, 1, 80.0)]
	[InlineData(GameMode.Taiko, GameMods.NoMod, 0, 4, 0, 0, 0, 0, 50.0)]
	// Catch: 100 * (n300 + n100 + n50) / (n300 + n100 + n50 + nkatu + nmiss); geki ignored.
	[InlineData(GameMode.Catch, GameMods.NoMod, 50, 25, 25, 10, 0, 0, 100.0)]
	[InlineData(GameMode.Catch, GameMods.NoMod, 0, 0, 0, 0, 0, 0, 0.0)]
	[InlineData(GameMode.Catch, GameMods.NoMod, 70, 10, 5, 99, 10, 5, 85.0)]
	[InlineData(GameMode.Catch, GameMods.NoMod, 9801, 0, 0, 0, 0, 199, 98.01)]
	// Mania ScoreV1: MAX(geki)=300, 300=300, 200(katu)=200, 100=100, 50=50, miss=0.
	[InlineData(GameMode.Mania, GameMods.NoMod, 50, 0, 0, 50, 0, 0, 100.0)]
	[InlineData(GameMode.Mania, GameMods.NoMod, 0, 0, 0, 0, 0, 0, 0.0)]
	[InlineData(GameMode.Mania, GameMods.NoMod, 1, 3, 0, 1, 3, 2, 50.0)]
	// Mania ScoreV2: MAX(geki)=305, 300=300, 200(katu)=200, 100=100, 50=50, miss=0; denominator = 305*total.
	[InlineData(GameMode.Mania, GameMods.ScoreV2, 0, 0, 0, 100, 0, 0, 100.0)]
	[InlineData(GameMode.Mania, GameMods.ScoreV2, 0, 0, 0, 0, 0, 0, 0.0)]
	[InlineData(GameMode.Mania, GameMods.ScoreV2, 1, 0, 0, 99, 0, 0, 99.98360655737704)]
	[InlineData(GameMode.Mania, GameMods.ScoreV2, 61, 0, 0, 0, 0, 0, 98.36065573770492)]
	public void HitCounts_CalculateAccuracy_MatchesHandWrittenPairsAcrossFourModes(
		GameMode mode, GameMods mods,
		int n300, int n100, int n50, int ngeki, int nkatu, int nmiss,
		double expectedAccuracy)
	{
		var hits = new HitCounts(n300, n100, n50, ngeki, nkatu, nmiss);

		hits.CalculateAccuracy(mode, mods).Should().BeApproximately(expectedAccuracy, 1e-9);
	}

	[Fact]
	[Trait("Technique", "BVA")]
	[Trait("Story", "SCORE-1")]
	[Trait("Source", "tests/Design/black-box.md")]
	public void BB_275_276_Mania_Normal300Gives100InScoreV1_AndLessThan100InScoreV2()
	{
		var hits = new HitCounts(Num300: 1, Num100: 0, Num50: 0, NumGeki: 99, NumKatu: 0, NumMiss: 0);

		hits.CalculateAccuracy(GameMode.Mania, GameMods.NoMod).Should().Be(100.0, "BB-275");
		hits.CalculateAccuracy(GameMode.Mania, GameMods.ScoreV2).Should().BeLessThan(100.0, "BB-276");
	}

	[Theory]
	[Trait("Technique", "BVA")]
	[Trait("Story", "SCORE-1")]
	[Trait("Source", "HitCounts.cs")]
	[InlineData(-1, 0, 0, 0, 0, 0)]
	[InlineData(0, -1, 0, 0, 0, 0)]
	[InlineData(0, 0, -1, 0, 0, 0)]
	[InlineData(0, 0, 0, -1, 0, 0)]
	[InlineData(0, 0, 0, 0, -1, 0)]
	[InlineData(0, 0, 0, 0, 0, -1)]
	public void HitCounts_NegativeCount_ThrowsArgumentOutOfRange(
		int n300, int n100, int n50, int ngeki, int nkatu, int nmiss)
	{
		var act = () => new HitCounts(n300, n100, n50, ngeki, nkatu, nmiss);

		act.Should().Throw<ArgumentOutOfRangeException>();
	}

	[Fact]
	[Trait("Technique", "EP")]
	[Trait("Story", "SCORE-1")]
	[Trait("Source", "HitCounts.cs")]
	public void HitCounts_UndefinedMode_ThrowsArgumentOutOfRange()
	{
		var hits = new HitCounts(10, 0, 0, 0, 0, 0);

		var act = () => hits.CalculateAccuracy((GameMode)99, GameMods.NoMod);

		act.Should().Throw<ArgumentOutOfRangeException>();
	}

	// Basil Domain Grade contract: Grade enum is strictly ordered from worst (N=0) to best (Xh=9),
	// and ScoreData rejects undefined Grade/Mode values while exposing Accuracy from HitCounts.
	[Fact]
	[Trait("Technique", "EP")]
	[Trait("Story", "SCORE-1")]
	[Trait("Source", "Grade.cs")]
	public void Grade_EnumIsOrderedFromWorstToBest()
	{
		Grade[] expectedOrder =
		[
			Grade.N, Grade.F, Grade.D, Grade.C, Grade.B, Grade.A, Grade.S, Grade.Sh, Grade.X, Grade.Xh
		];

		Enum.GetValues<Grade>().Should().Equal(expectedOrder);
		for (var i = 1; i < expectedOrder.Length; i++)
			((byte)expectedOrder[i]).Should().BeGreaterThan((byte)expectedOrder[i - 1]);
	}

	[Theory]
	[Trait("Technique", "EP")]
	[Trait("Story", "SCORE-1")]
	[Trait("Source", "ScoreRecord.cs")]
	[InlineData(Grade.N)]
	[InlineData(Grade.F)]
	[InlineData(Grade.D)]
	[InlineData(Grade.C)]
	[InlineData(Grade.B)]
	[InlineData(Grade.A)]
	[InlineData(Grade.S)]
	[InlineData(Grade.Sh)]
	[InlineData(Grade.X)]
	[InlineData(Grade.Xh)]
	public void ScoreData_AcceptsEveryDefinedGrade_AndExposesCalculatedAccuracy(Grade grade)
	{
		var state = new ScoreState(new HitCounts(8, 1, 1, 0, 0, 0), TotalScore: 10_000, MaxCombo: 10, CurrentCombo: 10, IsFullCombo: true);
		var score = new ScoreData(UserId: 2, BeatmapHash: null, GameMode.Standard, GameMods.NoMod, state, grade,
			IsPassed: grade is not (Grade.F or Grade.N), Timestamp: new DateTimeOffset(2026, 12, 8, 0, 0, 0, TimeSpan.Zero));

		score.Grade.Should().Be(grade);
		score.Accuracy.Should().BeApproximately(85.0, 1e-9);
	}

	[Fact]
	[Trait("Technique", "BVA")]
	[Trait("Story", "SCORE-1")]
	[Trait("Source", "ScoreRecord.cs")]
	public void ScoreData_UndefinedGradeOrNegativePerformancePoints_ThrowsArgumentOutOfRange()
	{
		var state = new ScoreState(new HitCounts(10, 0, 0, 0, 0, 0), TotalScore: 1000, MaxCombo: 10, CurrentCombo: 10, IsFullCombo: true);
		var ts = new DateTimeOffset(2026, 12, 8, 0, 0, 0, TimeSpan.Zero);

		var badGrade = () => new ScoreData(2, null, GameMode.Standard, GameMods.NoMod, state, (Grade)10, true, ts);
		badGrade.Should().Throw<ArgumentOutOfRangeException>();

		var valid = new ScoreData(2, null, GameMode.Standard, GameMods.NoMod, state, Grade.X, true, ts);
		var negativePp = () => valid.PerformancePoints = -0.1;
		var nanPp = () => valid.PerformancePoints = double.NaN;
		var infPp = () => valid.PerformancePoints = double.PositiveInfinity;

		negativePp.Should().Throw<ArgumentOutOfRangeException>();
		nanPp.Should().Throw<ArgumentOutOfRangeException>();
		infPp.Should().Throw<ArgumentOutOfRangeException>();
	}
}
