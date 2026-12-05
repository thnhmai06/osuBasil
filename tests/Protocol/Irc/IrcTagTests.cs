using Basil.Protocol.Irc.Models;

namespace Basil.Protocol.Irc.Tests;

public sealed class IrcTagTests
{
	[Fact]
	[Trait("Story", "U4")]
	[Trait("Technique", "CFT")]
	[Trait("Source", "IrcTag")]
	public void IT_P_01_Parse_BareKeyWithoutEquals_ReturnsNullValue()
	{
		AssertTag("draft/flag", "draft/flag", null, "IT-P-01");
	}

	[Theory]
	[Trait("Story", "U4")]
	[Trait("Technique", "CFT")]
	[Trait("Source", "IrcTag")]
	[InlineData("key=")]
	[InlineData("key=\\")]
	public void IT_P_02_Parse_EmptyOrTrailingBackslashValue_NormalizesToNull(string raw)
	{
		AssertTag(raw, "key", null, "IT-P-02");
	}

	[Fact]
	[Trait("Story", "U4")]
	[Trait("Technique", "CFT")]
	[Trait("Source", "IrcTag")]
	public void IT_P_03_Parse_KeyWithNonEmptyValue_ReturnsKeyAndValue()
	{
		AssertTag("time=2026-01-01T00:00:00.000Z", "time", "2026-01-01T00:00:00.000Z", "IT-P-03");
	}

	[Fact]
	[Trait("Story", "U4")]
	[Trait("Technique", "CFT")]
	[Trait("Source", "IrcTag; IRCv3 message-tags")]
	public void IT_U_02_Parse_PlainValue_ReturnsUnchangedText()
	{
		AssertTag("k=plain", "k", "plain", "IT-U-02");
	}

	[Fact]
	[Trait("Story", "U4")]
	[Trait("Technique", "CFT")]
	[Trait("Source", "IrcTag; IRCv3 message-tags")]
	public void IT_U_03_Parse_TrailingBackslash_DropsDanglingBackslash()
	{
		AssertTag("k=abc\\", "k", "abc", "IT-U-03");
	}

	[Fact]
	[Trait("Story", "U4")]
	[Trait("Technique", "CFT")]
	[Trait("Source", "IrcTag; IRCv3 message-tags")]
	public void IT_U_04_Parse_EscapedColon_UnescapesToSemicolon()
	{
		AssertTag("k=a\\:b", "k", "a;b", "IT-U-04");
	}

	[Fact]
	[Trait("Story", "U4")]
	[Trait("Technique", "CFT")]
	[Trait("Source", "IrcTag; IRCv3 message-tags")]
	public void IT_U_05_Parse_EscapedLowercaseS_UnescapesToSpace()
	{
		AssertTag("k=a\\sb", "k", "a b", "IT-U-05");
	}

	[Fact]
	[Trait("Story", "U4")]
	[Trait("Technique", "CFT")]
	[Trait("Source", "IrcTag; IRCv3 message-tags")]
	public void IT_U_06_Parse_EscapedLowercaseR_UnescapesToCarriageReturn()
	{
		AssertTag("k=a\\rb", "k", "a\rb", "IT-U-06");
	}

	[Fact]
	[Trait("Story", "U4")]
	[Trait("Technique", "CFT")]
	[Trait("Source", "IrcTag; IRCv3 message-tags")]
	public void IT_U_07_Parse_EscapedLowercaseN_UnescapesToLineFeed()
	{
		AssertTag("k=a\\nb", "k", "a\nb", "IT-U-07");
	}

	[Theory]
	[Trait("Story", "U4")]
	[Trait("Technique", "CFT")]
	[Trait("Source", "IrcTag; IRCv3 message-tags")]
	[InlineData("k=a\\\\b\\x", "a\\bx")]
	[InlineData("k=\\:\\s\\\\\\r\\n\\z", "; \\\r\nz")]
	public void IT_U_08_Parse_OtherEscapedCharacters_DropsBackslash(string raw, string expectedValue)
	{
		AssertTag(raw, "k", expectedValue, "IT-U-08");
	}

	[Theory]
	[Trait("Story", "U4")]
	[Trait("Technique", "Branch")]
	[Trait("Source", "IrcTag; IRCv3 message-tags")]
	[InlineData("flag", null, "flag")]
	[InlineData("flag", "", "flag")]
	[InlineData("k", "plain", "k=plain")]
	[InlineData("k", "; \\\r\n", "k=\\:\\s\\\\\\r\\n")]
	public void ToString_FormatsAndEscapesAllCharacters(string key, string? value, string expected)
	{
		var tag = new IrcTag(key, value);

		tag.ToString().Should().Be(expected);
	}

	[Fact]
	[Trait("Story", "U4")]
	[Trait("Technique", "Branch")]
	[Trait("Source", "IrcTag")]
	public void ToString_ThenParse_RoundTripsSpecialCharacters()
	{
		var original = new IrcTag("account", "a; b\\c\r\nd");

		IrcTag.Parse(original.ToString()).Should().Be(original);
	}

	private static void AssertTag(string raw, string expectedKey, string? expectedValue, string caseId)
	{
		var tag = IrcTag.Parse(raw);

		tag.Key.Should().Be(expectedKey, caseId);
		tag.Value.Should().Be(expectedValue, caseId);
	}
}
