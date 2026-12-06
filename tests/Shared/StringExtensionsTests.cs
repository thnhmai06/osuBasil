using Basil.Shared.Utilities;

namespace Basil.Shared.Tests;

public sealed class StringExtensionsTests
{
	[Theory]
	[Trait("Technique", "EP")]
	[Trait("Source", "StringExtensions contract")]
	[InlineData("")]
	[InlineData("hello")]
	[InlineData("line1\r\nline2\t")]
	[InlineData("Tuấn Phong あいう")]
	public void HasNul_WithoutNulCharacter_ReturnsFalseAndThrowIfHasNulReturnsOriginal(string input)
	{
		input.HasNul().Should().BeFalse();
		input.ThrowIfHasNul().Should().BeSameAs(input);
	}

	[Theory]
	[Trait("Technique", "EP")]
	[Trait("Source", "StringExtensions contract")]
	[InlineData("\0")]
	[InlineData("\0abc")]
	[InlineData("ab\0cd")]
	[InlineData("abc\0")]
	public void HasNul_WithNulCharacter_ReturnsTrueAndThrowIfHasNulThrowsArgumentException(string input)
	{
		input.HasNul().Should().BeTrue();

		var candidateText = input;
		Action act = () => candidateText.ThrowIfHasNul();

		act.Should().Throw<ArgumentException>()
			.Which.ParamName.Should().Be(nameof(candidateText));
	}
}
