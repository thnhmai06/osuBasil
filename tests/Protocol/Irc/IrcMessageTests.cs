using Basil.Protocol.Irc.Models;

namespace Basil.Protocol.Irc.Tests;

public sealed class IrcMessageTests
{
	// RFC 1459, 2.3.1: the trailing parameter after " :" may contain spaces.
	[Fact]
	public void Parse_TrailingParameter_KeepsSpaces()
	{
		var message = IrcMessage.Parse("PRIVMSG #osu :hello there", null);

		message.Command.Should().Be("PRIVMSG");
		message.Parameters.Should().Equal("#osu", "hello there");
	}

	[Fact]
	[Trait("Story", "U4")]
	[Trait("Technique", "CFT")]
	[Trait("Source", "IrcMessage")]
	public void IM_TP_01_TryParse_MinimalCommand_UppercasesCommand()
	{
		AssertValidParse("ping", null, "PING", [], 0, "IM-TP-01");
	}

	[Theory]
	[Trait("Story", "U4")]
	[Trait("Technique", "CFT")]
	[Trait("Source", "IrcMessage")]
	[InlineData(null)]
	[InlineData("")]
	public void IM_TP_02_TryParse_NullOrEmpty_ReturnsFalseAndNull(string? raw)
	{
		AssertInvalidParse(raw, "IM-TP-02");
	}

	[Theory]
	[Trait("Story", "U4")]
	[Trait("Technique", "CFT")]
	[Trait("Source", "IrcMessage")]
	[InlineData("PING\r1")]
	[InlineData("PING\n1")]
	[InlineData("PING\0")]
	public void IM_TP_03_TryParse_ControlCharacters_ReturnFalseAndNull(string raw)
	{
		AssertInvalidParse(raw, "IM-TP-03");
	}

	[Fact]
	[Trait("Story", "U4")]
	[Trait("Technique", "CFT")]
	[Trait("Source", "IrcMessage")]
	public void IM_TP_04_TryParse_TagsWithoutSpace_ReturnsFalseAndNull()
	{
		AssertInvalidParse("@time=2026", "IM-TP-04");
	}

	[Fact]
	[Trait("Story", "U4")]
	[Trait("Technique", "CFT")]
	[Trait("Source", "IrcMessage")]
	public void IM_TP_05_TryParse_TagsWithOnlyTrailingSpaces_ReturnsFalseAndNull()
	{
		AssertInvalidParse("@time=2026   ", "IM-TP-05");
	}

	[Fact]
	[Trait("Story", "U4")]
	[Trait("Technique", "CFT")]
	[Trait("Source", "IrcMessage")]
	public void IM_TP_06_TryParse_TagsAndCommand_ParsesTagsAndCommand()
	{
		AssertValidParse("@time=2026;flag   PING", null, "PING", [], 2, "IM-TP-06");
	}

	[Theory]
	[Trait("Story", "U4")]
	[Trait("Technique", "CFT")]
	[Trait("Source", "IrcMessage")]
	[InlineData(":irc.example")]
	[InlineData(": PING")]
	public void IM_TP_07_TryParse_MalformedPrefix_ReturnsFalseAndNull(string raw)
	{
		AssertInvalidParse(raw, "IM-TP-07");
	}

	[Fact]
	[Trait("Story", "U4")]
	[Trait("Technique", "CFT")]
	[Trait("Source", "IrcMessage")]
	public void IM_TP_08_TryParse_PrefixAndCommand_ParsesPrefixAndCommand()
	{
		AssertValidParse(":irc.basil.local MOTD", "irc.basil.local", "MOTD", [], 0, "IM-TP-08");
	}

	[Theory]
	[Trait("Story", "U4")]
	[Trait("Technique", "CFT")]
	[Trait("Source", "IrcMessage")]
	[InlineData("QUIT :Gone to sleep", "QUIT", new[] { "Gone to sleep" })]
	[InlineData("QUIT :", "QUIT", new[] { "" })]
	public void IM_TP_09_TryParse_CommandAndTrailing_ParsesTrailingParameter(
		string raw, string expectedCommand, string[] expectedParameters)
	{
		AssertValidParse(raw, null, expectedCommand, expectedParameters, 0, "IM-TP-09");
	}

	[Fact]
	[Trait("Story", "U4")]
	[Trait("Technique", "CFT")]
	[Trait("Source", "IrcMessage")]
	public void IM_TP_10_TryParse_CommandAndMiddleParameters_ParsesParameters()
	{
		AssertValidParse("MODE #osu +o", null, "MODE", ["#osu", "+o"], 0, "IM-TP-10");
	}

	[Theory]
	[Trait("Story", "U4")]
	[Trait("Technique", "CFT")]
	[Trait("Source", "IrcMessage")]
	[InlineData("@a=1 :alice!a@h PRIVMSG #osu :hello there", "alice!a@h", "PRIVMSG", new[] { "#osu", "hello there" }, 1)]
	[InlineData("@a=1 :alice!a@h PRIVMSG #osu ::hello", "alice!a@h", "PRIVMSG", new[] { "#osu", ":hello" }, 1)]
	public void IM_TP_11_TryParse_TagsPrefixMiddleAndTrailing_ParsesAllParts(
		string raw, string? expectedPrefix, string expectedCommand,
		string[] expectedParameters, int expectedTagCount)
	{
		AssertValidParse(raw, expectedPrefix, expectedCommand, expectedParameters, expectedTagCount, "IM-TP-11");
	}

	[Theory]
	[Trait("Story", "U4")]
	[Trait("Technique", "CFT")]
	[Trait("Source", "IrcMessage")]
	[InlineData("   ")]
	[InlineData(":irc.basil.local ")]
	[InlineData(" :onlytrailing")]
	public void IM_TP_12_TryParse_NoCommandTokens_ReturnsFalseAndNull(string raw)
	{
		AssertInvalidParse(raw, "IM-TP-12");
	}

	[Fact]
	[Trait("Story", "U4")]
	[Trait("Technique", "CFT")]
	[Trait("Source", "IrcMessage")]
	public void IM_TP_13_TryParse_PrefixFollowedDirectlyByColonTrailing_ReturnsFalseAndNull()
	{
		AssertInvalidParse(":irc.basil.local :trailingWithoutCmd", "IM-TP-13");
	}

	[Fact]
	[Trait("Story", "U4")]
	[Trait("Technique", "CFT")]
	[Trait("Source", "IrcMessage")]
	public void IM_P_01_Parse_ValidLine_ReturnsMessage()
	{
		var valid = IrcMessage.Parse("PING :token", null);

		valid.Should().Be(new IrcMessage("PING", null, "token"), "IM-P-01");
	}

	[Fact]
	[Trait("Story", "U4")]
	[Trait("Technique", "CFT")]
	[Trait("Source", "IrcMessage")]
	public void IM_P_02_Parse_MalformedLine_ThrowsFormatException()
	{
		Action parseInvalid = () => IrcMessage.Parse("@broken", null);

		parseInvalid.Should().Throw<FormatException>("IM-P-02");
	}

	[Theory]
	[Trait("Story", "U4")]
	[Trait("Technique", "Branch")]
	[Trait("Source", "IrcMessage")]
	[InlineData("PING", null, new string[0], false, null, null, "PING")]
	[InlineData("PRIVMSG", "alice!a@h", new[] { "#osu", "hello" }, false, null, null, ":alice!a@h PRIVMSG #osu hello")]
	[InlineData("PRIVMSG", "alice", new[] { "#osu", "hello there" }, false, null, null, ":alice PRIVMSG #osu :hello there")]
	[InlineData("PRIVMSG", null, new[] { "#osu", ":hi" }, false, null, null, "PRIVMSG #osu ::hi")]
	[InlineData("PRIVMSG", null, new[] { "#osu", "" }, false, null, null, "PRIVMSG #osu :")]
	[InlineData("PING", null, new[] { "token" }, true, "a", "1;2", "@a=1\\:2 PING :token")]
	public void ToString_FormatsTagsPrefixAndParameters(
		string command, string? prefix, string[] parameters, bool forceTrailing,
		string? tagKey, string? tagValue, string expected)
	{
		var message = new IrcMessage(command, prefix, parameters)
		{
			ForceTrailing = forceTrailing,
			Tags = tagKey is null ? [] : [new IrcTag(tagKey, tagValue)]
		};

		message.ToString(null, null).Should().Be(expected);
		message.ToString().Should().Be(expected);
		((object)message).ToString().Should().Be(expected);
	}

	[Theory]
	[Trait("Story", "U4")]
	[Trait("Technique", "Branch")]
	[Trait("Source", "IrcMessage")]
	[InlineData("PI\rNG", null, new string[0], "Command")]
	[InlineData("PI\nNG", null, new string[0], "Command")]
	[InlineData("PI\0NG", null, new string[0], "Command")]
	[InlineData("PING", "bad\rprefix", new string[0], "Prefix")]
	[InlineData("PRIVMSG", null, new[] { "#osu", "bad\nline" }, "Parameters")]
	public void ToString_ControlCharacters_ThrowArgumentException(
		string command, string? prefix, string[] parameters, string expectedParam)
	{
		var message = new IrcMessage(command, prefix, parameters);

		Action format = () => _ = message.ToString(null, null);

		format.Should().Throw<ArgumentException>()
			.WithParameterName(expectedParam);
	}

	[Theory]
	[Trait("Story", "U4")]
	[Trait("Technique", "Branch")]
	[Trait("Source", "IrcMessage")]
	[InlineData("", "last")]
	[InlineData("two words", "last")]
	[InlineData(":leadingColon", "last")]
	public void ToString_InvalidNonLastParameter_ThrowsArgumentException(string middle, string last)
	{
		var message = new IrcMessage("PRIVMSG", null, middle, last);

		Action format = () => _ = message.ToString(null, null);

		format.Should().Throw<ArgumentException>();
	}

	[Fact]
	[Trait("Story", "U4")]
	[Trait("Technique", "Branch")]
	[Trait("Source", "IrcMessage")]
	public void Tag_And_WithTag_ReadAndAppendWithoutMutatingOriginal()
	{
		var baseMessage = new IrcMessage("PING");

		var withFlag = baseMessage.WithTag("flag");
		var withTime = withFlag.WithTag("time", "2026");

		baseMessage.Tag("flag").Should().BeNull();
		withFlag.Tag("flag").Should().Be(string.Empty);
		withTime.Tag("time").Should().Be("2026");
		withTime.Tag("missing").Should().BeNull();
	}

	[Fact]
	[Trait("Story", "U4")]
	[Trait("Technique", "Branch")]
	[Trait("Source", "IrcMessage")]
	public void Equals_And_GetHashCode_CompareCommandPrefixTagsAndParameters()
	{
		var baseline = new IrcMessage("PRIVMSG", "alice", "#osu", "hi") { Tags = [new IrcTag("a", "1")] };
		var same = new IrcMessage("PRIVMSG", "alice", "#osu", "hi") { Tags = [new IrcTag("a", "1")] };

		var differentCommand = baseline with { Command = "NOTICE" };
		var differentPrefix = baseline with { Prefix = "bob" };
		var differentTags = baseline with { Tags = [new IrcTag("a", "2")] };
		var differentParams = new IrcMessage("PRIVMSG", "alice", "#osu", "bye") { Tags = [new IrcTag("a", "1")] };

		baseline.Equals(same).Should().BeTrue();
		baseline.GetHashCode().Should().Be(same.GetHashCode());
		baseline.Equals(differentCommand).Should().BeFalse();
		baseline.Equals(differentPrefix).Should().BeFalse();
		baseline.Equals(differentTags).Should().BeFalse();
		baseline.Equals(differentParams).Should().BeFalse();
		baseline.Equals((IrcMessage?)null).Should().BeFalse();
	}

	[Fact]
	[Trait("Story", "U4")]
	[Trait("Technique", "Branch")]
	[Trait("Source", "IrcMessage")]
	public void Factories_CreateExpectedCommandsPrefixesAndParameters()
	{
		var user = new IrcUserPrefix("Alice", "ident", "host");

		IrcMessage.Numeric("srv", IrcNumericReply.RplWelcome, "Alice", "hi").ToString(null, null)
			.Should().Be(":srv 001 Alice hi");
		IrcMessage.Privmsg(user, "#osu", "hello world").ToString(null, null)
			.Should().Be(":Alice!ident@host PRIVMSG #osu :hello world");
		IrcMessage.Notice(user, "Bob", "hi").ToString(null, null)
			.Should().Be(":Alice!ident@host NOTICE Bob hi");
		IrcMessage.Join(user, "#osu").ToString(null, null)
			.Should().Be(":Alice!ident@host JOIN #osu");
		IrcMessage.Join(user, "#osu", "acct", "Alice").ToString(null, null)
			.Should().Be(":Alice!ident@host JOIN #osu acct Alice");
		IrcMessage.Part(user, "#osu").Parameters.Should().Equal("#osu");
		IrcMessage.Part(user, "#osu", "bye").Parameters.Should().Equal("#osu", "bye");
		IrcMessage.Topic(user, "#osu", "new topic").ToString(null, null)
			.Should().Be(":Alice!ident@host TOPIC #osu :new topic");
		IrcMessage.Quit(user, "leaving").ToString(null, null)
			.Should().Be(":Alice!ident@host QUIT leaving");
		IrcMessage.Ping("tok").ToString(null, null).Should().Be("PING tok");
		IrcMessage.Pong("tok").ToString(null, null).Should().Be("PONG tok");
		IrcMessage.Kick("srv", "#osu", "Bob", "rule").ToString(null, null)
			.Should().Be(":srv KICK #osu Bob rule");
		IrcMessage.NickChange("Alice", "Alice2").ToString(null, null)
			.Should().Be(":Alice NICK Alice2");
		IrcMessage.Away(user, null).Parameters.Should().BeEmpty();
		IrcMessage.Away(user, "afk").ToString(null, null)
			.Should().Be(":Alice!ident@host AWAY :afk");
		IrcMessage.Error("closing").ToString(null, null).Should().Be("ERROR closing");
		IrcMessage.Cap("srv", "*", "LS", "sasl=PLAIN").ToString(null, null)
			.Should().Be(":srv CAP * LS :sasl=PLAIN");
		IrcMessage.Authenticate("+").ToString(null, null).Should().Be("AUTHENTICATE +");
		IrcMessage.Fail("srv", "PRIVMSG", "RATE_LIMITED", "#osu", "slow down").ToString(null, null)
			.Should().Be(":srv FAIL PRIVMSG RATE_LIMITED #osu :slow down");
		IrcMessage.ServerNotice("srv", "*", "hi").ToString(null, null)
			.Should().Be(":srv NOTICE * hi");
		IrcMessage.ServerPing("srv").ToString(null, null).Should().Be("PING :srv");
		IrcMessage.ServerPong("srv", "tok").ToString(null, null).Should().Be(":srv PONG srv :tok");
	}

	private static void AssertValidParse(
		string raw, string? expectedPrefix, string expectedCommand,
		string[] expectedParameters, int expectedTagCount, string caseId)
	{
		var parsed = IrcMessage.TryParse(raw, null, out var message);

		parsed.Should().BeTrue(caseId);
		message.Should().NotBeNull(caseId);
		message!.Prefix.Should().Be(expectedPrefix, caseId);
		message.Command.Should().Be(expectedCommand, caseId);
		message.Parameters.Should().Equal(expectedParameters, caseId);
		message.Tags.Should().HaveCount(expectedTagCount, caseId);
	}

	private static void AssertInvalidParse(string? raw, string caseId)
	{
		var parsed = IrcMessage.TryParse(raw, null, out var message);

		parsed.Should().BeFalse(caseId);
		message.Should().BeNull(caseId);
	}
}
