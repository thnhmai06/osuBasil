using System.Text;

namespace Basil.Protocol.Irc.Tests;

public sealed class IrcTextTests
{
	[Fact]
	[Trait("Technique", "BVA")]
	[Trait("Source", "IrcWire.MaxChunkBytes")]
	public void BB_11_To_12_Lines_AsciiWithin400Bytes_ReturnsSingleChunk()
	{
		var len399 = new string('a', 399);
		var len400 = new string('b', 400);

		IrcText.Lines(len399).Should().Equal([len399], "BB-11");
		IrcText.Lines(len400).Should().Equal([len400], "BB-12");
	}

	[Fact]
	[Trait("Technique", "BVA")]
	[Trait("Source", "IrcWire.MaxChunkBytes")]
	public void BB_13_Lines_Ascii401Bytes_SplitsInto400And1()
	{
		var input = new string('a', 400) + "z";

		var chunks = IrcText.Lines(input).ToArray();

		chunks.Should().Equal([new string('a', 400), "z"], "BB-13");
	}

	[Fact]
	[Trait("Technique", "BVA")]
	[Trait("Source", "IrcText contract; UTF-8 safety")]
	public void BB_14_Lines_397AsciiPlus3ByteUtf8RuneExact400Bytes_ReturnsSingleChunk()
	{
		var input = new string('a', 397) + "ệ";

		var chunks = IrcText.Lines(input).ToArray();

		chunks.Should().Equal([input], "BB-14");
		Encoding.UTF8.GetByteCount(chunks[0]).Should().Be(400, "BB-14");
	}

	[Fact]
	[Trait("Technique", "BVA")]
	[Trait("Source", "IrcText contract; UTF-8 safety")]
	public void BB_15_Lines_398AsciiPlus3ByteUtf8Rune401Bytes_SplitsBeforeRune()
	{
		var prefix = new string('a', 398);
		var input = prefix + "ệ";

		var chunks = IrcText.Lines(input).ToArray();

		chunks.Should().Equal([prefix, "ệ"], "BB-15");
		chunks.Should().OnlyContain(chunk => Encoding.UTF8.GetByteCount(chunk) <= IrcWire.MaxChunkBytes);
	}

	[Fact]
	[Trait("Technique", "BVA")]
	[Trait("Source", "IrcText contract; UTF-8 safety")]
	public void BB_16_Lines_399AsciiPlus4ByteEmojiAndChar_KeepsSurrogatePairIntact()
	{
		var prefix = new string('a', 399);
		const string suffix = "\U0001F600x";

		var chunks = IrcText.Lines(prefix + suffix).ToArray();

		chunks.Should().Equal([prefix, suffix], "BB-16");
		chunks.Should().OnlyContain(chunk =>
			!chunk.Contains('\uFFFD') && Encoding.UTF8.GetString(Encoding.UTF8.GetBytes(chunk)) == chunk);
	}

	[Theory]
	[Trait("Technique", "BVA")]
	[Trait("Source", "IrcText.Lines contract")]
	[InlineData("BB-17", "", new string[0])]
	[InlineData("BB-17", "\r\n\n\r", new string[0])]
	[InlineData("BB-17", "a\r\n\nb", new[] { "a", "b" })]
	[InlineData("BB-17", "first\rsecond\nthird", new[] { "first", "second", "third" })]
	public void BB_17_Lines_LineEndingsAndEmptyLines_RemovesEmptyLines(
		string caseId, string input, string[] expected)
	{
		IrcText.Lines(input).Should().Equal(expected, caseId);
	}

	[Theory]
	[Trait("Technique", "BVA")]
	[Trait("Source", "docs/reference/servers/irc-wire.md; IrcWire.MaxMessageLength")]
	[InlineData("BB-18", 449, 449)]
	[InlineData("BB-18", 450, 450)]
	[InlineData("BB-18", 451, 450)]
	public void BB_18_Limit_AsciiLengthBoundaries_CapsAt450(string caseId, int length, int expectedLength)
	{
		var input = new string('a', length);

		var limited = IrcText.Limit(input);

		limited.Length.Should().Be(expectedLength, caseId);
		limited.Should().Be(input[..expectedLength], caseId);
	}

	[Fact]
	[Trait("Technique", "BVA")]
	[Trait("Source", "UTF-16 / Unicode safety")]
	[Trait("Finding", "F-U2-04")]
	public void BB_19_Limit_SurrogatePairAtBoundary450_DoesNotLeaveUnpairedHighSurrogate()
	{
		var input = new string('a', 449) + "\U0001F600";

		var limited = IrcText.Limit(input);

		limited.Length.Should().BeLessThanOrEqualTo(IrcWire.MaxMessageLength);
		char.IsHighSurrogate(limited[^1]).Should().BeFalse("BB-19");
		Encoding.UTF8.GetString(Encoding.UTF8.GetBytes(limited)).Should().Be(limited);
	}

	[Fact]
	[Trait("Technique", "BVA")]
	[Trait("Source", "IrcWire.MaxChunkBytes")]
	public void BB_20_Pack_EmptySingleExact400AndMultiLineEntries_PacksWithinLimit()
	{
		IrcText.Pack([]).Should().BeEmpty();
		IrcText.Pack(["#osu"]).Should().Equal(["#osu"]);

		var exact = IrcText.Pack([new string('a', 395), new string('b', 4)]).ToArray();
		exact.Should().Equal([new string('a', 395) + " " + new string('b', 4)]);
		exact[0].Length.Should().Be(400);

		var first = new string('a', 395);
		var second = new string('b', 10);
		IrcText.Pack([first, second]).Should().Equal([first, second]);
	}

	[Fact]
	[Trait("Technique", "BVA")]
	[Trait("Source", "IrcWire.MaxChunkBytes")]
	[Trait("Finding", "F-U2-05")]
	public void BB_20_Pack_EntriesTotal401WithSeparatingSpace_SplitsIntoTwoLines()
	{
		var first = new string('a', 395);
		var second = new string('b', 5);

		var packed = IrcText.Pack([first, second]).ToArray();

		packed.Should().Equal([first, second], "BB-20");
		packed.Should().OnlyContain(line => line.Length <= IrcWire.MaxChunkBytes, "BB-20");
	}
}
