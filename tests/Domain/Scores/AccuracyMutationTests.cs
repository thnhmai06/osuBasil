using Basil.Domain.Game;
using Basil.Domain.Scores;

namespace Basil.Domain.Tests.Scores;

public sealed class AccuracyMutationTests
{
	// Source: osu! mania accuracy (bancho.py app/objects/score.py calculate_accuracy). One of every judgement:
	// v1 = (50+100+200+300+300)/(6*300); ScoreV2 = (50+100+200+300+305)/(6*305).
	[Theory]
	[Trait("Technique", "Mutation")]
	[InlineData(GameMods.NoMod, 100.0 * 950 / 1800)]
	[InlineData(GameMods.ScoreV2, 100.0 * 955 / 1830)]
	public void M1_DOM_03_ManiaAccuracy_WeighsEveryJudgement(GameMods mods, double expected)
	{
		new HitCounts(1, 1, 1, 1, 1, 1).CalculateAccuracy(GameMode.Mania, mods).Should().BeApproximately(expected, 1e-9);
	}
}
