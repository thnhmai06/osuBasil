using System.Drawing;
using Basil.Domain.Spectating;
using Basil.Protocol.Game.Stable.Models.Multiplayer;
using Basil.Protocol.Game.Stable.Models.Users;
using Basil.Protocol.Game.Stable.Wire.Packets;

namespace Basil.Protocol.Game.Stable.Tests.Wire.Packets;

// Source: bancho.py app/packets.py (packet header "<HxI", read_scoreframe, read_replayframe_bundle, read_string,
// read_i32_list) and app/packets.py::ClientPackets for the ids.
[Trait("Technique", "Mutation")]
public sealed class PacketReaderTests
{
	// i32 time 1000, u8 id 2, six u16 counts 1..6, i32 total 5000, u16 max combo 7, u16 current combo 8.
	private const string FrameFields = "E8030000" + "02" + "010002000300040005000600" + "88130000" + "07000800";

	private static PacketReader Reader(string hex)
	{
		return PacketReader.ForPayload(Convert.FromHexString(hex));
	}

	private static IReadOnlyList<ClientPacket> Split(string hex)
	{
		return PacketReader.Split(Convert.FromHexString(hex));
	}

	[Fact]
	public void M1_GS_10_ReadHeader_SkipsThePaddingByte()
	{
		var reader = Reader("04000005000000" + "01000000000000");

		reader.ReadHeader().Should().Be((ClientPacketType.Ping, 5));
		reader.ReadHeader().Should().Be((ClientPacketType.SendPublicMessage, 0));
	}

	[Fact]
	public void M1_GS_11_ReadHeader_NegativeLength_IsRejected()
	{
		FluentActions.Invoking(() => Reader("040000FFFFFFFF").ReadHeader()).Should().Throw<InvalidDataException>();
	}

	[Fact]
	public void M1_GS_12_Split_ReturnsEveryKnownPacketAndSkipsUnknownIds()
	{
		// ping (empty), unknown id 999 (2 bytes), change action (3 bytes), logout (empty)
		var packets = Split("04000000000000" + "E7030002000000AAAA" + "00000003000000010203" + "02000000000000");

		packets.Select(p => p.Type).Should()
			.Equal(ClientPacketType.Ping, ClientPacketType.ChangeAction, ClientPacketType.Logout);
		packets[1].Payload.Should().Equal(1, 2, 3);
		Split("").Should().BeEmpty();
	}

	[Theory]
	[InlineData("040000000000")] // header cut short
	[InlineData("0400000000000004000000")] // trailing partial header
	[InlineData("000000030000000102")] // payload one byte short
	public void M1_GS_13_Split_TruncatedBody_Throws(string hex)
	{
		FluentActions.Invoking(() => Split(hex)).Should().Throw<EndOfStreamException>();
	}

	[Fact]
	public void M1_GS_14_Split_NegativeLength_IsRejected()
	{
		FluentActions.Invoking(() => Split("040000FFFFFFFF")).Should().Throw<InvalidDataException>();
	}

	[Theory]
	[InlineData(false, false, "")]
	[InlineData(true, true, "000000000000F83F0000000000000440")]
	public void M1_GS_15_ReadScoreFrame_ReadsFlagsAndScoreV2Portion(bool perfect, bool scoreV2, string portion)
	{
		// perfect, hp 200, tag 9, scoreV2 flag, then the two doubles only with the flag; 0x2A follows the frame.
		var reader = Reader(FrameFields + (perfect ? "01" : "00") + "C809" + (scoreV2 ? "01" : "00") + portion + "2A");

		var frame = reader.ReadScoreFrame();

		frame.State.IsFullCombo.Should().Be(perfect);
		frame.Health.Should().Be(200);
		frame.TagByte.Should().Be(9);
		frame.Sv2Portion.Should().Be(scoreV2 ? new ScoreV2Portion(1.5, 2.5) : null);
		reader.ReadByte().Should().Be(0x2A, "the frame consumes exactly its own bytes");
	}

	[Fact]
	public void M1_GS_16_ReadReplayFrameBundle_ReadsEveryFrame()
	{
		var bundle = Reader("FFFFFFFF" + "0200" +
		                    "0100" + "0000803F00000040" + "0A000000" +
		                    "0200" + "0000404000008040" + "14000000" +
		                    "00" + FrameFields + "00C80900" + "0500").ReadReplayFrameBundle();

		bundle.ReplayFrames.Should().HaveCount(2);
		bundle.ReplayFrames[1].Position.Should().Be(new PointF(3, 4));
		bundle.ReplayFrames[1].Time.Should().Be(TimeSpan.FromMilliseconds(20));
		bundle.ScoreFrame.State.TotalScore.Should().Be(5000);
		bundle.Sequence.Should().Be(5);
	}

	[Fact]
	public void M1_GS_17_PrimitiveReads_ReadLittleEndianValues()
	{
		var reader = Reader("07" + "FEFFFFFF" + "FEFFFFFF" + "0B026869" + "00" + "02000100000002000000");

		reader.ReadByte().Should().Be(7);
		reader.ReadInt32().Should().Be(-2);
		reader.ReadUInt32().Should().Be(4294967294);
		reader.ReadOsuString().Should().Be("hi");
		reader.ReadOsuString().Should().BeEmpty();
		reader.ReadInt32List().Should().Equal(1, 2);
	}

	[Fact]
	public void M1_GS_18_ReadChangeActionAndJoinMatch_ReadFieldsInOrder()
	{
		var action = Reader("02" + "0B0161" + "0B0162" + "40000000" + "03" + "05000000").ReadChangeAction();
		var join = Reader("09000000" + "0B027077").ReadJoinMatch();

		action.Should().Be(new ChangeAction(2, "a", "b", 64, 3, 5));
		join.Should().Be(new JoinMatchRequest(9, "pw"));
	}

	[Fact]
	public void M1_GS_19_ReadBeatmapInfoRequest_ReadsNamesThenIds()
	{
		var request = Reader("02000000" + "0B0161" + "0B0162" + "01000000" + "2A000000").ReadBeatmapInfoRequest();

		request.Filenames.Should().Equal("a", "b");
		request.Ids.Should().Equal(42);
	}

	[Theory]
	[InlineData("FFFFFFFF")] // -1
	[InlineData("00000100")] // 65536
	public void M1_GS_20_ReadBeatmapInfoRequest_CountOutOfRange_IsRejected(string count)
	{
		FluentActions.Invoking(() => Reader(count).ReadBeatmapInfoRequest()).Should().Throw<InvalidDataException>();
	}

	[Fact]
	public void M1_GS_21_ReadBeatmapInfoRequest_CountAtTheCap_IsAccepted()
	{
		var payload = new byte[4 + 65535 + 4];
		payload[0] = payload[1] = 0xFF;

		PacketReader.ForPayload(payload).ReadBeatmapInfoRequest().Filenames.Should().HaveCount(65535);
	}

	// The string length is a ULEB128: 128 is 80 01.
	[Fact]
	public void M1_GS_22_OsuString_LengthOverOneByte_RoundTripsAsUleb128()
	{
		var text = new string('a', 128);

		var packet = PacketWriter.Build(writer => writer.Notification(text));

		packet.Skip(7).Take(3).Should().Equal(0x0B, 0x80, 0x01);
		PacketReader.ForPayload(packet[7..]).ReadOsuString().Should().Be(text);
	}

	[Fact]
	public void M1_GS_23_OsuString_AtTheSizeCap_IsRead()
	{
		var payload = new byte[4 + 1_048_576]; // 80 80 40 is 1 MiB
		new byte[] { 0x0B, 0x80, 0x80, 0x40 }.CopyTo(payload, 0);

		PacketReader.ForPayload(payload).ReadOsuString().Should().HaveLength(1_048_576);
	}

	[Theory]
	[InlineData("0B818040")] // one byte over the 1 MiB cap
	[InlineData("0B8080808008")] // negative as an i32
	[InlineData("0B808080808000")] // length written in six bytes
	public void M1_GS_24_OsuString_BadLength_IsRejected(string hex)
	{
		FluentActions.Invoking(() => Reader(hex).ReadOsuString()).Should().Throw<InvalidDataException>();
	}

	[Fact]
	public void M1_GS_25_OsuString_ShorterThanItsLength_Throws()
	{
		FluentActions.Invoking(() => Reader("0B056869").ReadOsuString()).Should().Throw<EndOfStreamException>();
	}
}
