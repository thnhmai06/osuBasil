using Basil.Domain.Users;

namespace Basil.Domain.Tests.Users;

public sealed class PasswordRulesTests
{
	// U1 BVA 1.2 (BB-21 to BB-28): Basil requires length 8..128 (ACC-7 / PasswordRules).
	[Theory]
	[Trait("Technique", "BVA")]
	[Trait("Story", "ACC-7")]
	[Trait("Source", "tests/Design/black-box.md")]
	[InlineData("BB-21", "", false)]
	[InlineData("BB-22", "aB3$eF7", false)]
	[InlineData("BB-23", "aB3$eF78", true)]
	[InlineData("BB-24", "aB3$eF789", true)]
	[InlineData("BB-28", "aaaaaaaa", true)]
	[InlineData("BB-28", "        ", true)]
	public void BB_21_To_28_PasswordRules_ShortAndMinBoundaries(string caseId, string password, bool expected)
	{
		PasswordRules.IsValid(password).Should().Be(expected, caseId);
	}

	[Theory]
	[Trait("Technique", "BVA")]
	[Trait("Story", "ACC-7")]
	[Trait("Source", "tests/Design/black-box.md")]
	[InlineData("BB-25", 127, true)]
	[InlineData("BB-26", 128, true)]
	[InlineData("BB-27", 129, false)]
	public void BB_25_To_27_PasswordRules_MaxLengthBoundaries(string caseId, int length, bool expected)
	{
		PasswordRules.IsValid(new string('a', length)).Should().Be(expected, caseId);
	}
}
