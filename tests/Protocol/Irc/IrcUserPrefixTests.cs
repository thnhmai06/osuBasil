using Basil.Protocol.Irc.Models;

namespace Basil.Protocol.Irc.Tests;

public sealed class IrcUserPrefixTests
{
	[Theory]
	[Trait("Story", "U4")]
	[Trait("Technique", "CFT")]
	[Trait("Source", "IrcUserPrefix")]
	[InlineData(null)]
	[InlineData("")]
	public void IP_TP_01_TryParse_NullOrEmpty_ReturnsFalse(string? raw)
	{
		AssertInvalidPrefix(raw, "IP-TP-01");
	}

	[Theory]
	[Trait("Story", "U4")]
	[Trait("Technique", "CFT")]
	[Trait("Source", "IrcUserPrefix")]
	[InlineData("Alice")]
	[InlineData("irc.basil.local")]
	public void IP_TP_02_TryParse_NickOnly_ExtractsNick(string raw)
	{
		AssertValidPrefix(raw, raw, null, null, "IP-TP-02");
	}

	[Fact]
	[Trait("Story", "U4")]
	[Trait("Technique", "CFT")]
	[Trait("Source", "IrcUserPrefix")]
	public void IP_TP_03_TryParse_LeadingAtWithoutNick_ReturnsFalse()
	{
		AssertInvalidPrefix("@osu.ppy.sh", "IP-TP-03");
	}

	[Fact]
	[Trait("Story", "U4")]
	[Trait("Technique", "CFT")]
	[Trait("Source", "IrcUserPrefix")]
	public void IP_TP_04_TryParse_NickWithTrailingAt_ReturnsFalse()
	{
		AssertInvalidPrefix("Alice@", "IP-TP-04");
	}

	[Fact]
	[Trait("Story", "U4")]
	[Trait("Technique", "CFT")]
	[Trait("Source", "IrcUserPrefix")]
	public void IP_TP_05_TryParse_NickAndHost_ExtractsNickAndHost()
	{
		AssertValidPrefix("Alice@osu.ppy.sh", "Alice", null, "osu.ppy.sh", "IP-TP-05");
	}

	[Theory]
	[Trait("Story", "U4")]
	[Trait("Technique", "CFT")]
	[Trait("Source", "IrcUserPrefix")]
	[InlineData("Alice!ident")]
	[InlineData("Alice!@osu.ppy.sh")]
	[InlineData("Alice@osu.ppy.sh!ident")]
	public void IP_TP_06_TryParse_MissingOrMisorderedUserAndHost_ReturnsFalse(string raw)
	{
		AssertInvalidPrefix(raw, "IP-TP-06");
	}

	[Fact]
	[Trait("Story", "U4")]
	[Trait("Technique", "CFT")]
	[Trait("Source", "IrcUserPrefix")]
	public void IP_TP_07_TryParse_LeadingBangWithoutNick_ReturnsFalse()
	{
		AssertInvalidPrefix("!ident@osu.ppy.sh", "IP-TP-07");
	}

	[Fact]
	[Trait("Story", "U4")]
	[Trait("Technique", "CFT")]
	[Trait("Source", "IrcUserPrefix")]
	public void IP_TP_08_TryParse_FullMaskWithTrailingAt_ReturnsFalse()
	{
		AssertInvalidPrefix("Alice!ident@", "IP-TP-08");
	}

	[Fact]
	[Trait("Story", "U4")]
	[Trait("Technique", "CFT")]
	[Trait("Source", "IrcUserPrefix")]
	public void IP_TP_09_TryParse_FullNickUserHost_ExtractsAllComponents()
	{
		AssertValidPrefix("Alice!ident@osu.ppy.sh", "Alice", "ident", "osu.ppy.sh", "IP-TP-09");
	}

	[Fact]
	[Trait("Story", "U4")]
	[Trait("Technique", "CFT")]
	[Trait("Source", "IrcUserPrefix")]
	public void IP_P_01_Parse_ValidPrefix_ReturnsPrefix()
	{
		var valid = IrcUserPrefix.Parse("Alice!ident@host", null);

		valid.Should().Be(new IrcUserPrefix("Alice", "ident", "host"), "IP-P-01");
	}

	[Fact]
	[Trait("Story", "U4")]
	[Trait("Technique", "CFT")]
	[Trait("Source", "IrcUserPrefix")]
	public void IP_P_02_Parse_InvalidPrefix_ThrowsFormatException()
	{
		Action parseInvalid = () => IrcUserPrefix.Parse("Alice!", null);

		parseInvalid.Should().Throw<FormatException>("IP-P-02");
	}

	[Fact]
	[Trait("Story", "U4")]
	[Trait("Technique", "Branch")]
	[Trait("Source", "IrcUserPrefix")]
	public void Constructor_UserWithoutHost_ThrowsArgumentException()
	{
		Action construct = () => _ = new IrcUserPrefix("Alice", "ident", null);

		construct.Should().Throw<ArgumentException>()
			.WithParameterName("host");
	}

	[Theory]
	[Trait("Story", "U4")]
	[Trait("Technique", "Branch")]
	[Trait("Source", "IrcUserPrefix")]
	[InlineData("Alice", null, null, "Alice")]
	[InlineData("Alice", null, "osu.ppy.sh", "Alice@osu.ppy.sh")]
	[InlineData("Alice", "ident", "osu.ppy.sh", "Alice!ident@osu.ppy.sh")]
	public void ToString_FormatsAllPrefixShapes(string nick, string? user, string? host, string expected)
	{
		var prefix = new IrcUserPrefix(nick, user, host);

		prefix.ToString().Should().Be(expected);
		prefix.ToString(null, null).Should().Be(expected);
		((object)prefix).ToString().Should().Be(expected);
	}

	private static void AssertValidPrefix(string raw, string nick, string? user, string? host, string caseId)
	{
		var parsed = IrcUserPrefix.TryParse(raw, null, out var result);

		parsed.Should().BeTrue(caseId);
		result.Nick.Should().Be(nick, caseId);
		result.User.Should().Be(user, caseId);
		result.Host.Should().Be(host, caseId);
	}

	private static void AssertInvalidPrefix(string? raw, string caseId)
	{
		var parsed = IrcUserPrefix.TryParse(raw, null, out var result);

		parsed.Should().BeFalse(caseId);
		result.Should().Be(default(IrcUserPrefix), caseId);
	}
}
