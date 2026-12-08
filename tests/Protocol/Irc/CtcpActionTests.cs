namespace Basil.Protocol.Irc.Tests;

public sealed class CtcpActionTests
{
	[Theory]
	[Trait("Technique", "EP")]
	[Trait("Source", "modern.ircdocs.horse CTCP ACTION")]
	[InlineData("waves hello", "\u0001ACTION waves hello\u0001")]
	[InlineData("", "\u0001ACTION \u0001")]
	[InlineData("scores 100% SS!", "\u0001ACTION scores 100% SS!\u0001")]
	public void Write_PlainBody_WrapsWithCtcpActionFraming(string body, string expectedWire)
	{
		CtcpAction.Write(body).Should().Be(expectedWire);
	}

	[Theory]
	[Trait("Technique", "EP")]
	[Trait("Source", "modern.ircdocs.horse CTCP ACTION")]
	[InlineData("\u0001ACTION waves hello\u0001", "waves hello")]
	[InlineData("\u0001ACTION \u0001", "")]
	public void TryRead_ValidActionMessage_ReturnsTrueAndExtractsBody(string wire, string expectedBody)
	{
		var isAction = CtcpAction.TryRead(wire, out var body);

		isAction.Should().BeTrue();
		body.Should().Be(expectedBody);
	}

	[Fact]
	[Trait("Technique", "EP")]
	[Trait("Source", "CtcpAction round-trip contract")]
	public void WriteThenTryRead_PreservesOriginalBody()
	{
		const string text = "picks NM1 for the tiebreaker";

		var isAction = CtcpAction.TryRead(CtcpAction.Write(text), out var body);

		isAction.Should().BeTrue();
		body.Should().Be(text);
	}

	[Theory]
	[Trait("Technique", "EP")]
	[Trait("Source", "modern.ircdocs.horse CTCP ACTION")]
	[InlineData("")]
	[InlineData("hello")]
	[InlineData("\u0001VERSION\u0001")]
	[InlineData("\u0001ACTION")]
	[InlineData(" \u0001ACTION waves\u0001")]
	[InlineData("\u0001action waves\u0001")]
	public void TryRead_NonActionMessages_ReturnsFalseAndPreservesInput(string wire)
	{
		var isAction = CtcpAction.TryRead(wire, out var body);

		isAction.Should().BeFalse();
		body.Should().Be(wire);
	}
}
