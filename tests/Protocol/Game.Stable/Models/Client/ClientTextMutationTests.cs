using Basil.Domain.Client;
using Basil.Protocol.Game.Stable.Models.Client;

namespace Basil.Protocol.Game.Stable.Tests.Models.Client;

[Trait("Technique", "Mutation")]
public sealed class ClientTextMutationTests
{
	[Fact]
	public void M1_GS_50_ClientSerial_ReadsBothPartsAndWritesThemBack()
	{
		var serial = ClientSerial.Parse("uninstall|disk");

		serial.Should().Be(new ClientSerial("uninstall", "disk"));
		serial.ToString().Should().Be("uninstall|disk");
		ClientSerial.TryParse("uninstall|disk", out _).Should().BeTrue();
	}

	[Theory]
	[InlineData(null)]
	[InlineData("nopipe")]
	public void M1_GS_51_ClientSerial_WithoutTwoParts_IsRejected(string? text)
	{
		ClientSerial.TryParse(text, out var serial).Should().BeFalse();
		serial.Should().BeNull();
	}

	[Fact]
	public void M1_GS_52_ClientSerial_Parse_Malformed_Throws()
	{
		FluentActions.Invoking(() => ClientSerial.Parse("nopipe")).Should().Throw<FormatException>();
	}

	[Theory]
	[InlineData(null)]
	[InlineData("notabuild")]
	[InlineData("b20231340")]
	public void M1_GS_53_OsuVersion_Invalid_IsRejected(string? text)
	{
		OsuVersionExtensions.TryParse(text, out _).Should().BeFalse();
	}

	[Theory]
	[InlineData(null, OsuVersionStream.Stable, "b20240102")]
	[InlineData(3, OsuVersionStream.CuttingEdge, "b20240102.3cuttingedge")]
	public void M1_GS_54_OsuVersion_ToText_WritesTheBuildString(int? revision, OsuVersionStream stream, string text)
	{
		new OsuVersion(new DateOnly(2024, 1, 2), revision, stream).ToText().Should().Be(text);
	}

	[Theory]
	[InlineData(null)]
	[InlineData("a:b:c:d:")]
	public void M1_GS_55_ClientFingerprint_WrongShape_IsRejected(string? text)
	{
		ClientFingerprintExtensions.TryParse(text, out _).Should().BeFalse();
	}
}
