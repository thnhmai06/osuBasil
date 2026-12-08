using Basil.Protocol.Game.Stable.Models.Multiplayer;
using Basil.Protocol.Game.Stable.Wire.Packets;

namespace Basil.Protocol.Game.Stable.Tests.Wire.Packets;

// The branches of bancho.py app/packets.py::write_match, checked field by field on the payload of UpdateMatch.
// The room has empty strings, so every string takes one byte (0x00) and the offsets are fixed:
//   0-1 id, 2 in progress, 3 type, 4-7 mods, 8 name, 9 password, 10 map name, 11-14 map id, 15 map md5,
//   16-31 slot statuses, 32-47 slot teams, 48- player ids (4 bytes per occupied slot), then host id (4),
//   mode, win condition, team type, free mods (1 each), slot mods (16 x 4, only with free mods), seed (4).
// With no occupied slot and no free mods the payload is 60 bytes.
public sealed class MatchPayloadTests
{
	private const string Source =
		"bancho.py tests/unit/packets_test.py::test_write_match_payload; app/packets.py::write_match";

	private const int HeaderSize = 7;
	private const int PasswordOffset = 9;
	private const int PlayerIdsOffset = 48;
	private const int BasePayloadLength = 60;

	private static readonly byte[] HostId32 = [0x20, 0x00, 0x00, 0x00];
	private static readonly byte[] Seed123456 = [0x40, 0xe2, 0x01, 0x00];

	private static readonly RoomSlotPacket OpenSlot = new(1, 0, 0, null);

	// bancho.py: "osu expects \x0b\x00 if there's a password, but it's not being sent, and \x00 if there's no password."
	[Theory]
	[Trait("Technique", "DT")]
	[Trait("Source", Source)]
	[InlineData("secret", true, "0b06736563726574")]
	[InlineData("secret", false, "0b00")]
	[InlineData("", true, "00")]
	[InlineData("", false, "00")]
	public void BP_15_Password_IsWrittenOnlyWhenTheRoomHasOneAndItIsShared(string password, bool sendPassword,
		string expectedField)
	{
		var expected = Convert.FromHexString(expectedField);

		var payload = Payload(Room(password: password), sendPassword);

		payload[PasswordOffset..(PasswordOffset + expected.Length)].Should().Equal(expected);
		payload.Should().HaveCount(BasePayloadLength - 1 + expected.Length);
	}

	// bancho.py SlotStatus.has_player = not_ready | ready | no_map | playing | complete (0b0111_1100).
	[Theory]
	[Trait("Technique", "EP")]
	[Trait("Source", Source)]
	[InlineData(1, false)] // open
	[InlineData(2, false)] // locked
	[InlineData(4, true)] // not ready
	[InlineData(8, true)] // ready
	[InlineData(16, true)] // no map
	[InlineData(32, true)] // playing
	[InlineData(64, true)] // complete
	[InlineData(128, false)] // quit
	public void BP_15_PlayerId_IsWrittenOnlyForASlotHoldingAPlayer(int status, bool holdsPlayer)
	{
		var firstSlot = new RoomSlotPacket(status, 0, 0, holdsPlayer ? 1001 : null);

		var payload = Payload(Room(firstSlot: firstSlot), true);

		payload[16].Should().Be((byte)status);
		if (holdsPlayer)
		{
			payload.Should().HaveCount(BasePayloadLength + 4);
			payload[PlayerIdsOffset..(PlayerIdsOffset + 4)].Should().Equal(0xe9, 0x03, 0x00, 0x00); // 1001
			payload[(PlayerIdsOffset + 4)..(PlayerIdsOffset + 8)].Should().Equal(HostId32);
		}
		else
		{
			payload.Should().HaveCount(BasePayloadLength);
			payload[PlayerIdsOffset..(PlayerIdsOffset + 4)].Should().Equal(HostId32);
		}
	}

	[Theory]
	[Trait("Technique", "EP")]
	[Trait("Source", Source)]
	[InlineData(false)]
	[InlineData(true)]
	public void BP_15_SlotMods_AreWrittenOnlyWithFreeMods(bool freeMods)
	{
		const int freeModsOffset = 55;
		const int slotModsOffset = 56;
		var firstSlot = new RoomSlotPacket(1, 0, 64, null);

		var payload = Payload(Room(freeMods: freeMods, firstSlot: firstSlot), true);

		payload[freeModsOffset].Should().Be(freeMods ? (byte)1 : (byte)0);
		payload[^4..].Should().Equal(Seed123456);
		if (freeMods)
		{
			payload.Should().HaveCount(BasePayloadLength + 16 * 4);
			payload[slotModsOffset..(slotModsOffset + 4)].Should().Equal(0x40, 0x00, 0x00, 0x00); // 64
			payload[(slotModsOffset + 4)..(slotModsOffset + 16 * 4)].Should().OnlyContain(b => b == 0);
		}
		else
		{
			payload.Should().HaveCount(BasePayloadLength);
		}
	}

	private static RoomPacket Room(string password = "", bool freeMods = false, RoomSlotPacket? firstSlot = null)
	{
		return new RoomPacket(7, false, 0, "", password, "", 0, "",
			[firstSlot ?? OpenSlot, ..Enumerable.Repeat(OpenSlot, 15)],
			32, 0, 0, 0, freeMods, 123_456);
	}

	private static byte[] Payload(RoomPacket room, bool sendPassword)
	{
		return PacketWriter.Build(writer => writer.UpdateMatch(room, sendPassword))[HeaderSize..];
	}
}
