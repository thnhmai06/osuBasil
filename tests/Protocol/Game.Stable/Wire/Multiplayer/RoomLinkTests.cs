using Basil.Protocol.Game.Stable.Wire.Multiplayer;

namespace Basil.Protocol.Game.Stable.Tests.Wire.Multiplayer;

public sealed class RoomLinkTests
{
	// bancho.py app/objects/match.py: url is "osump://{id}/{passwd}" and embed is "[{url} {name}]";
	// tests/unit/packets_test.py::test_write_match_invite uses "[osump://7/secret party]".
	[Theory]
	[Trait("Technique", "EP")]
	[Trait("Source", "bancho.py app/objects/match.py::Match.embed")]
	[InlineData("party", 7, "secret", "[osump://7/secret party]")]
	[InlineData("party", 7, "", "[osump://7/ party]")]
	public void BP_65_Embed_WritesChatLinkToRoom(string name, int wireId, string password, string expected)
	{
		RoomLink.Embed(name, wireId, password).Should().Be(expected);
	}

	[Theory]
	[Trait("Technique", "EP")]
	[Trait("Source", "bancho.py app/objects/match.py::Match.url")]
	[InlineData(7, "secret", "osump://7/secret")]
	[InlineData(7, "", "osump://7/")]
	public void BP_66_Address_WritesOsumpUrl(int wireId, string password, string expected)
	{
		RoomLink.Address(wireId, password).Should().Be(expected);
	}
}
