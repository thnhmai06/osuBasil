using Basil.Domain.Multiplayer.Room;

namespace Basil.Domain.Tests.Multiplayer.Room;

public sealed class CountdownMarksMutationTests
{
	// Source: docs/explanation/bot/basilbot.md, "Countdowns".
	[Fact]
	[Trait("Technique", "Mutation")]
	public void M1_DOM_05_CountdownMarks_OnlyThoseShorterThanTheCountdown()
	{
		CountdownMarks.For(TimeSpan.FromSeconds(31), true).Select(m => m.TotalSeconds)
			.Should().Equal(30, 10, 5, 4, 3, 2, 1);
		CountdownMarks.For(TimeSpan.FromSeconds(30), true).Select(m => m.TotalSeconds)
			.Should().Equal(10, 5, 4, 3, 2, 1);
		// A plain timer has no last-four-seconds marks.
		CountdownMarks.For(TimeSpan.FromSeconds(90), false).Select(m => m.TotalSeconds).Should().Equal(60, 30, 10, 5);
	}
}
