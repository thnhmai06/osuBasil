using System.IO.Compression;
using Basil.Domain.Scores;
using Basil.Domain.Spectating;
using Basil.Protocol.Game.Stable.Models.Beatmaps;
using Basil.Protocol.Game.Stable.Wire.Packets;

namespace Basil.Protocol.Game.Stable.Tests.Wire.Packets;

// Source: bancho.py app/packets.py (ServerPackets ids, write, user_presence, the scoreframe layout).
[Trait("Technique", "Mutation")]
public sealed class PacketWriterMutationTests
{
	[Fact]
	public void M1_GS_30_Constructor_UnseekableStream_IsRejected()
	{
		using var stream = new DeflateStream(new MemoryStream(), CompressionMode.Compress);

		FluentActions.Invoking(() => new PacketWriter(stream)).Should().Throw<ArgumentException>();
	}

	[Fact]
	public void M1_GS_31_HandleIrcQuit_AllPlayersLoaded_Unauthorized_WriteTheirIds()
	{
		PacketWriter.Build(w => w.HandleIrcQuit("a")).Should().Equal(Convert.FromHexString("0A0000030000000B0161"));
		PacketWriter.Build(w => w.AllPlayersLoaded()).Should().Equal(Convert.FromHexString("2D000000000000"));
		PacketWriter.Build(w => w.Unauthorized()).Should().Equal(Convert.FromHexString("3E000000000000"));
	}

	[Fact]
	public void M1_GS_32_BeatmapInfoReply_WritesCountThenEachMap()
	{
		var map = new BeatmapInfoResponse(1, 2, 3, 4, 5, 6, 7, 8, 9, "a");

		// header (id 69, length 26), count, i16 index, i32 map, set, thread, u8 status, four grades, checksum
		PacketWriter.Build(w => w.BeatmapInfoReply([map])).Should().Equal(Convert.FromHexString(
			"4500001A000000" + "01000000" + "0100" + "02000000" + "03000000" + "04000000" + "05" + "06070809" +
			"0B0161"));
	}

	[Fact]
	public void M1_GS_33_UserPresence_PacksTheModeAboveThePrivileges()
	{
		var packet = PacketWriter.Build(w => w.UserPresence(1, "a", 0, 0, 5, 3, 0, 0, 1));

		packet[16].Should().Be(0x65); // 5 | (3 << 5)
	}

	[Fact]
	public void M1_GS_34_MatchScoreUpdate_FullComboWithScoreV2_AppendsThePortions()
	{
		var frame = new ScoreFrame(TimeSpan.FromMilliseconds(1000), 2,
			new ScoreState(new HitCounts(1, 2, 3, 4, 5, 6), 5000, 7, 8, true),
			200, 9, new ScoreV2Portion(1.5, 2.5));

		var packet = PacketWriter.Build(w => w.MatchScoreUpdate(frame));

		Convert.ToHexString(packet[7..]).Should().Be(
			"E8030000" + "02" + "010002000300040005000600" + "88130000" + "07000800" + "01C80901" +
			"000000000000F83F" + "0000000000000440");
	}
}
