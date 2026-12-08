using Basil.Protocol.Game.Stable.Wire.Chat;

namespace Basil.Protocol.Game.Stable.Tests.Wire.Chat;

// The CTCP ACTION form of "/me": 0x01 "ACTION " body 0x01.
[Trait("Technique", "Mutation")]
public sealed class ChatActionTests
{
	[Fact]
	public void M1_GS_40_Action_IsWrittenAndReadBack()
	{
		ChatAction.Write("waves").Should().Be("\u0001ACTION waves\u0001");
		ChatAction.TryRead("\u0001ACTION waves\u0001", out var body).Should().BeTrue();
		body.Should().Be("waves");
	}

	[Fact]
	public void M1_GS_41_PlainText_IsNotAnAction()
	{
		ChatAction.TryRead("hello", out var body).Should().BeFalse();
		body.Should().Be("hello");
	}
}
