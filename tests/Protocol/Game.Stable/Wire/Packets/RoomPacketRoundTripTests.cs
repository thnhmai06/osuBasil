using Basil.Protocol.Game.Stable.Wire.Packets;

namespace Basil.Protocol.Game.Stable.Tests.Wire.Packets;

// The client sends a match back in the layout the server writes it (bancho.py app/packets.py: write_match and
// BanchoPacketReader.read_match read the same fields in the same order), so a written match must read back unchanged.
public sealed class RoomPacketRoundTripTests
{
	private const int HeaderSize = 7;

	[Theory]
	[Trait("Technique", "EP")]
	[Trait("Source", "bancho.py app/packets.py::write_match, BanchoPacketReader.read_match")]
	[InlineData(true, "secret")]
	[InlineData(false, "")]
	public void BP_64_UpdateMatch_ReadsBackAsTheSameMatch(bool sendPassword, string expectedPassword)
	{
		var packet = PacketWriter.Build(writer => writer.UpdateMatch(PacketWriterTests.MakeRoom(), sendPassword));

		var match = PacketReader.ForPayload(packet[HeaderSize..]).ReadMatch();

		match.Should().BeEquivalentTo(new
		{
			Id = 7,
			InProgress = true,
			Powerplay = 0,
			Mods = 64,
			Name = "party",
			Password = expectedPassword,
			MapName = "Camellia - Exit This Earth's Atomosphere",
			MapId = 33852,
			MapMd5 = "60b725f10c9c85c70d97880dfe8191b3",
			SlotStatuses = new[] { 4, 8, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1 },
			SlotTeams = new[] { 1, 2, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
			SlotIds = new[] { 1001, 32 },
			HostId = 32,
			Mode = 0,
			WinCondition = 2,
			TeamType = 2,
			FreeMods = true,
			SlotMods = new[] { 64, 16, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
			Seed = 123_456
		}, options => options.WithStrictOrdering());
	}
}
