using System.Text;

namespace Basil.Protocol.Irc.Tests;

public sealed class IrcCapabilitiesTests
{
	[Fact]
	[Trait("Technique", "EP")]
	[Trait("Source", "docs/reference/servers/irc-wire.md; IRCv3 SASL")]
	public void Constants_MatchBasilIrcv3Specification()
	{
		IrcCapabilities.SaslMechanism.Should().Be("PLAIN");
		IrcCapabilities.Sasl.Should().Be("sasl");
		IrcCapabilities.AuthenticateChunk.Should().Be(400);
	}

	[Theory]
	[Trait("Technique", "BVA")]
	[Trait("Source", "IRCv3 CAP 302; docs/reference/servers/irc-wire.md")]
	[InlineData(0, "sasl multi-prefix")]
	[InlineData(301, "sasl multi-prefix")]
	[InlineData(302, "sasl=PLAIN multi-prefix")]
	[InlineData(303, "sasl=PLAIN multi-prefix")]
	public void Offer_NegotiationVersionBoundary302_IncludesSaslMechanismValueFrom302(
		int version, string expected)
	{
		var offered = IrcCapabilities.Offer(["sasl", "multi-prefix"], version);

		offered.Should().Be(expected);
	}

	[Fact]
	[Trait("Technique", "EP")]
	[Trait("Source", "IRCv3 CAP 302; docs/reference/servers/irc-wire.md")]
	public void Offer_EmptyCapabilitiesAndAllAdvertisedCapabilities_FormatsExpectedList()
	{
		IrcCapabilities.Offer([], 302).Should().BeEmpty();

		string[] caps =
		[
			"cap-notify", "sasl", "server-time", "message-tags", "account-tag",
			"account-notify", "away-notify", "extended-join", "multi-prefix",
			"userhost-in-names", "echo-message", "standard-replies"
		];

		var offered = IrcCapabilities.Offer(caps, 302);

		offered.Split(' ').Should().ContainInOrder("cap-notify", "sasl=PLAIN", "standard-replies");
		offered.Split(' ').Should().HaveCount(caps.Length);
	}

	[Theory]
	[Trait("Technique", "EP")]
	[Trait("Source", "RFC 4616 SASL PLAIN; docs/reference/servers/irc-wire.md")]
	[InlineData("", "alice", "secret")]
	[InlineData("alice", "alice", "secret")]
	[InlineData("", "Player One", "p@ss_w0rd!2026")]
	[InlineData("", "Tuấn", "mật khẩu")]
	public void TryDecodePlain_ValidRfc4616Payload_ExtractsAccountAndKey(
		string authzid, string authcid, string password)
	{
		var payload = EncodePlain($"{authzid}\0{authcid}\0{password}");

		var decoded = IrcCapabilities.TryDecodePlain(payload, out var account, out var key);

		decoded.Should().BeTrue();
		account.Should().Be(authcid);
		key.Should().Be(password);
	}

	[Theory]
	[Trait("Technique", "EP")]
	[Trait("Source", "RFC 4616 SASL PLAIN")]
	[InlineData("")]
	[InlineData("   ")]
	[InlineData("not-base64!")]
	[InlineData("===")]
	public void TryDecodePlain_MalformedBase64Payload_ReturnsFalse(string payload)
	{
		var decoded = IrcCapabilities.TryDecodePlain(payload, out _, out _);

		decoded.Should().BeFalse();
	}

	[Theory]
	[Trait("Technique", "EP")]
	[Trait("Source", "RFC 4616 SASL PLAIN")]
	[InlineData("alice")]
	[InlineData("alice\0secret")]
	[InlineData("\0alice\0sec\0ret")]
	[InlineData("\0\0secret")]
	[InlineData("alice\0\0secret")]
	[InlineData("\0alice\0")]
	[InlineData("alice\0alice\0")]
	public void TryDecodePlain_InvalidSegmentCountOrEmptyCredentials_ReturnsFalse(string raw)
	{
		var decoded = IrcCapabilities.TryDecodePlain(EncodePlain(raw), out _, out _);

		decoded.Should().BeFalse();
	}

	[Fact]
	[Trait("Technique", "EP")]
	[Trait("Source", "RFC 4616 section 2; docs/explanation/users/identity-and-privileges.md")]
	[Trait("Finding", "F-U2-06")]
	public void TryDecodePlain_MismatchedAuthorizationIdentity_RejectsDelegation()
	{
		var payload = EncodePlain("victim\0attacker\0attackerPass");

		var decoded = IrcCapabilities.TryDecodePlain(payload, out _, out _);

		decoded.Should().BeFalse();
	}

	private static string EncodePlain(string raw)
	{
		return Convert.ToBase64String(Encoding.UTF8.GetBytes(raw));
	}
}
