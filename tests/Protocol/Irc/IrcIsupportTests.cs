namespace Basil.Protocol.Irc.Tests;

public sealed class IrcIsupportTests
{
	[Fact]
	[Trait("Technique", "EP")]
	[Trait("Source", "docs/reference/servers/irc-wire.md; modern.ircdocs.horse RPL_ISUPPORT")]
	public void Tokens_BasilDefaults_MatchDocumentedIrcIsupportTokens()
	{
		var tokens = IrcIsupport.Tokens("Basil", 15);

		tokens.Should().Equal(
			"CASEMAPPING=ascii",
			"CHANTYPES=#",
			"PREFIX=(ov)@+",
			"CHANMODES=,,,",
			"NETWORK=Basil",
			"NICKLEN=15",
			"MODES=1",
			"MAXTARGETS=1",
			"LINELEN=512");
	}

	[Theory]
	[Trait("Technique", "EP")]
	[Trait("Source", "modern.ircdocs.horse RPL_ISUPPORT")]
	[InlineData("CustomNet", 20)]
	[InlineData("osu!", 15)]
	public void Tokens_CustomNetworkAndNickLength_UpdatesTokensWithoutWhitespace(string network, int nickLength)
	{
		var tokens = IrcIsupport.Tokens(network, nickLength);

		tokens.Should().Contain($"NETWORK={network}");
		tokens.Should().Contain($"NICKLEN={nickLength}");
		tokens.Should().Contain($"LINELEN={IrcWire.MaxBodyBytes}");
		tokens.Should().OnlyContain(token => !string.IsNullOrWhiteSpace(token) && !token.Any(char.IsWhiteSpace));
	}
}
