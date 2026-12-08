using System.Buffers.Binary;
using Basil.Domain.Scores;
using Basil.Domain.Spectating;
using Basil.Protocol.Game.Stable.Models.Multiplayer;
using Basil.Protocol.Game.Stable.Wire.Packets;

namespace Basil.Protocol.Game.Stable.Tests;

// Ported from bancho.py tests/unit/packets_test.py. Every expected byte string is copied from that file (see the BP table in
// tests/Design/protocol-bancho.md); the match payloads are rebuilt field by field the way its _expected_match_payload does.
public sealed class PacketWriterTests
{
	private const string Source = "bancho.py tests/unit/packets_test.py::";

	// bancho.py app/packets.py::_user_stats: the client shows pp as a u16, so "if pp > 0xFFFF" the pp is sent in the
	// ranked score field and the pp field is 0. Empty strings put ranked score at bytes 23-30 of the 53-byte packet and pp
	// in the last two bytes.
	private const string UserStatsPpSource = "bancho.py app/packets.py::_user_stats";
	private const int UserStatsPacketLength = 53;
	private const int UserStatsRankedScoreOffset = 23;

	[Theory]
	[Trait("Technique", "BVA")]
	[Trait("Source", Source + "test_write_user_id")]
	[InlineData(0, "0500000400000000000000")]
	[InlineData(int.MaxValue, "05000004000000ffffff7f")]
	public void BP_01_LoginReply_WritesUserId(int userId, string expected)
	{
		PacketWriter.Build(writer => writer.LoginReply(userId)).Should().Equal(Convert.FromHexString(expected));
	}

	[Theory]
	[Trait("Technique", "EP")]
	[Trait("Source", Source + "test_write_send_message")]
	[InlineData("cmyui", "woah woah crazy!!", "jacobian", 32,
		"070000280000000b05636d7975690b11776f616820776f6168206372617a7921210b086a61636f6269616e20000000")]
	[InlineData("", "", "", 0, "0700000700000000000000000000")]
	public void BP_02_SendMessage_WritesSenderTextRecipientAndSenderId(string sender, string msg, string recipient,
		int senderId, string expected)
	{
		PacketWriter.Build(writer => writer.SendMessage(sender, msg, recipient, senderId))
			.Should().Equal(Convert.FromHexString(expected));
	}

	[Fact]
	[Trait("Technique", "EP")]
	[Trait("Source", Source + "test_write_pong")]
	public void BP_03_Pong_WritesHeaderWithEmptyPayload()
	{
		PacketWriter.Build(writer => writer.Pong()).Should().Equal(0x08, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00);
	}

	[Theory]
	[Trait("Technique", "EP")]
	[Trait("Source", Source + "test_write_user_stats")]
	[InlineData(1001, 2, "gaming", "60b725f10c9c85c70d97880dfe8191b3", 64, 0, 1723723, 1_238_917_112L, 92.32, 3821,
		3_812_428_392L, 42, 8291,
		"0b000056000000e9030000020b0667616d696e670b2036306237323566313063396338356337306439373838306466653831393162334000000000" +
		"4b4d1a00f85fd84900000000d6566c3fed0e0000680a3de3000000002a0000006320")]
	[InlineData(0, 0, "", "", 0, 0, 0, 0L, 0.0, 0, 0L, 0, 0,
		"0b00002e00000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000")]
	public void BP_05_UserStats_WritesStatsWithAccuracyAsFraction(int userId, int action, string infoText,
		string mapMd5, int mods, int mode, int mapId, long rankedScore, double accuracy, int plays, long totalScore,
		int globalRank, int pp, string expected)
	{
		PacketWriter.Build(writer => writer.UserStats(userId, action, infoText, mapMd5, mods, mode, mapId, rankedScore,
				accuracy, plays, totalScore, globalRank, pp))
			.Should().Equal(Convert.FromHexString(expected));
	}

	[Fact]
	[Trait("Technique", "BVA")]
	[Trait("Source", UserStatsPpSource)]
	public void BP_67_UserStats_PpAtTheU16Cap_IsWrittenAsIs()
	{
		var packet = UserStatsWithPp(ushort.MaxValue);

		packet.Should().HaveCount(UserStatsPacketLength);
		BinaryPrimitives.ReadInt64LittleEndian(packet.AsSpan(UserStatsRankedScoreOffset, 8)).Should().Be(1_238_917_112L);
		BinaryPrimitives.ReadUInt16LittleEndian(packet.AsSpan(UserStatsPacketLength - 2)).Should().Be(ushort.MaxValue);
	}

	[Theory]
	[Trait("Technique", "BVA")]
	[Trait("Source", UserStatsPpSource)]
	[Trait("Finding", "F-U3-01")]
	[InlineData(65_536)]
	[InlineData(70_000)]
	public void BP_67_UserStats_PpAboveTheU16Cap_IsSentAsRankedScoreWithZeroPp(int pp)
	{
		var packet = UserStatsWithPp(pp);

		packet.Should().HaveCount(UserStatsPacketLength);
		BinaryPrimitives.ReadInt64LittleEndian(packet.AsSpan(UserStatsRankedScoreOffset, 8)).Should().Be(pp);
		BinaryPrimitives.ReadUInt16LittleEndian(packet.AsSpan(UserStatsPacketLength - 2)).Should().Be(0);
	}

	[Theory]
	[Trait("Technique", "BVA")]
	[Trait("Source", Source + "test_write_logout")]
	[InlineData(0, "0c0000050000000000000000")]
	[InlineData(int.MaxValue, "0c000005000000ffffff7f00")]
	public void BP_06_Logout_WritesUserIdAndTrailingZeroByte(int userId, string expected)
	{
		PacketWriter.Build(writer => writer.Logout(userId)).Should().Equal(Convert.FromHexString(expected));
	}

	[Theory]
	[Trait("Technique", "BVA")]
	[Trait("Source", Source + "test_write_spectator_joined")]
	[InlineData(0, "0d00000400000000000000")]
	[InlineData(int.MaxValue, "0d000004000000ffffff7f")]
	public void BP_07_SpectatorJoined_WritesUserId(int userId, string expected)
	{
		PacketWriter.Build(writer => writer.SpectatorJoined(userId)).Should().Equal(Convert.FromHexString(expected));
	}

	[Theory]
	[Trait("Technique", "BVA")]
	[Trait("Source", Source + "test_write_spectator_left")]
	[InlineData(0, "0e00000400000000000000")]
	[InlineData(int.MaxValue, "0e000004000000ffffff7f")]
	public void BP_08_SpectatorLeft_WritesUserId(int userId, string expected)
	{
		PacketWriter.Build(writer => writer.SpectatorLeft(userId)).Should().Equal(Convert.FromHexString(expected));
	}

	[Fact]
	[Trait("Technique", "EP")]
	[Trait("Source", Source + "test_write_spectate_frames")]
	public void BP_09_SpectateFrames_WritesRawFramesUnchanged()
	{
		var frames = Convert.FromHexString("0300017261772d737065637461746f722d6672616d652d64617461");

		PacketWriter.Build(writer => writer.SpectateFrames(frames))
			.Should().Equal(Convert.FromHexString("0f00001b000000" + "0300017261772d737065637461746f722d6672616d652d64617461"));
	}

	[Fact]
	[Trait("Technique", "EP")]
	[Trait("Source", Source + "test_write_version_update")]
	public void BP_10_VersionUpdate_WritesHeaderWithEmptyPayload()
	{
		PacketWriter.Build(writer => writer.VersionUpdate()).Should().Equal(Convert.FromHexString("13000000000000"));
	}

	[Theory]
	[Trait("Technique", "BVA")]
	[Trait("Source", Source + "test_write_spectator_cant_spectate")]
	[InlineData(0, "1600000400000000000000")]
	[InlineData(int.MaxValue, "16000004000000ffffff7f")]
	public void BP_11_SpectatorCantSpectate_WritesUserId(int userId, string expected)
	{
		PacketWriter.Build(writer => writer.SpectatorCantSpectate(userId)).Should().Equal(Convert.FromHexString(expected));
	}

	[Fact]
	[Trait("Technique", "EP")]
	[Trait("Source", Source + "test_write_get_attention")]
	public void BP_12_GetAttention_WritesHeaderWithEmptyPayload()
	{
		PacketWriter.Build(writer => writer.GetAttention()).Should().Equal(Convert.FromHexString("17000000000000"));
	}

	[Theory]
	[Trait("Technique", "EP")]
	[Trait("Source", Source + "test_write_notification")]
	[InlineData("waowww", "180000080000000b0677616f777777")]
	[InlineData("", "1800000100000000")]
	public void BP_13_Notification_WritesText(string msg, string expected)
	{
		PacketWriter.Build(writer => writer.Notification(msg)).Should().Equal(Convert.FromHexString(expected));
	}

	[Theory]
	[Trait("Technique", "EP")]
	[Trait("Source", Source + "test_write_update_match")]
	[InlineData(true)]
	[InlineData(false)]
	public void BP_14_UpdateMatch_WritesPasswordOnlyWhenAsked(bool sendPassword)
	{
		PacketWriter.Build(writer => writer.UpdateMatch(MakeRoom(), sendPassword))
			.Should().Equal(Packet(26, ExpectedMatchPayload(sendPassword)));
	}

	[Fact]
	[Trait("Technique", "EP")]
	[Trait("Source", Source + "test_write_new_match")]
	public void BP_16_NewMatch_WritesMatchWithPassword()
	{
		PacketWriter.Build(writer => writer.NewMatch(MakeRoom()))
			.Should().Equal(Packet(27, ExpectedMatchPayload(true)));
	}

	[Theory]
	[Trait("Technique", "BVA")]
	[Trait("Source", Source + "test_write_dispose_match")]
	[InlineData(0, "1c00000400000000000000")]
	[InlineData(int.MaxValue, "1c000004000000ffffff7f")]
	public void BP_17_DisposeMatch_WritesMatchId(int matchId, string expected)
	{
		PacketWriter.Build(writer => writer.DisposeMatch(matchId)).Should().Equal(Convert.FromHexString(expected));
	}

	[Fact]
	[Trait("Technique", "EP")]
	[Trait("Source", Source + "test_write_match_join_success")]
	public void BP_19_MatchJoinSuccess_WritesMatchWithPassword()
	{
		PacketWriter.Build(writer => writer.MatchJoinSuccess(MakeRoom()))
			.Should().Equal(Packet(36, ExpectedMatchPayload(true)));
	}

	[Fact]
	[Trait("Technique", "EP")]
	[Trait("Source", Source + "test_write_match_join_fail")]
	public void BP_20_MatchJoinFail_WritesHeaderWithEmptyPayload()
	{
		PacketWriter.Build(writer => writer.MatchJoinFail()).Should().Equal(Convert.FromHexString("25000000000000"));
	}

	[Theory]
	[Trait("Technique", "BVA")]
	[Trait("Source", Source + "test_write_fellow_spectator_joined")]
	[InlineData(0, "2a00000400000000000000")]
	[InlineData(int.MaxValue, "2a000004000000ffffff7f")]
	public void BP_21_FellowSpectatorJoined_WritesUserId(int userId, string expected)
	{
		PacketWriter.Build(writer => writer.FellowSpectatorJoined(userId)).Should().Equal(Convert.FromHexString(expected));
	}

	[Theory]
	[Trait("Technique", "BVA")]
	[Trait("Source", Source + "test_write_fellow_spectator_left")]
	[InlineData(0, "2b00000400000000000000")]
	[InlineData(int.MaxValue, "2b000004000000ffffff7f")]
	public void BP_22_FellowSpectatorLeft_WritesUserId(int userId, string expected)
	{
		PacketWriter.Build(writer => writer.FellowSpectatorLeft(userId)).Should().Equal(Convert.FromHexString(expected));
	}

	[Fact]
	[Trait("Technique", "EP")]
	[Trait("Source", Source + "test_write_match_start")]
	public void BP_23_MatchStart_WritesMatchWithPassword()
	{
		PacketWriter.Build(writer => writer.MatchStart(MakeRoom()))
			.Should().Equal(Packet(46, ExpectedMatchPayload(true)));
	}

	[Theory]
	[Trait("Technique", "EP")]
	[Trait("Source", Source + "test_write_match_score_update")]
	[InlineData(38242, 28, 320, 48, 2, 32, 8, 3, 492_392, 39, 122, 245,
		"3000001d000000629500001c400130000200200008000300688307007a00270000f50000")]
	[InlineData(0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
		"3000001d0000000000000000000000000000000000000000000000000000000000000000")]
	public void BP_24_MatchScoreUpdate_WritesTwentyNineByteScoreFrame(int timeMs, int id, int num300, int num100,
		int num50, int numGeki, int numKatu, int numMiss, int totalScore, int currentCombo, int maxCombo, int health,
		string expected)
	{
		var frame = new ScoreFrame(TimeSpan.FromMilliseconds(timeMs), id,
			new ScoreState(new HitCounts(num300, num100, num50, numGeki, numKatu, numMiss), totalScore,
				(ushort)maxCombo, (ushort)currentCombo, false),
			health, 0, null);

		PacketWriter.Build(writer => writer.MatchScoreUpdate(frame)).Should().Equal(Convert.FromHexString(expected));
	}

	[Fact]
	[Trait("Technique", "EP")]
	[Trait("Source", Source + "test_write_match_transfer_host")]
	public void BP_25_MatchTransferHost_WritesHeaderWithEmptyPayload()
	{
		PacketWriter.Build(writer => writer.MatchTransferHost()).Should().Equal(Convert.FromHexString("32000000000000"));
	}

	[Fact]
	[Trait("Technique", "EP")]
	[Trait("Source", Source + "test_write_match_all_players_loaded")]
	public void BP_26_MatchAllPlayersLoaded_WritesHeaderWithEmptyPayload()
	{
		PacketWriter.Build(writer => writer.MatchAllPlayersLoaded())
			.Should().Equal(Convert.FromHexString("35000000000000"));
	}

	[Theory]
	[Trait("Technique", "BVA")]
	[Trait("Source", Source + "test_write_match_player_failed")]
	[InlineData(0, "3900000400000000000000")]
	[InlineData(int.MaxValue, "39000004000000ffffff7f")]
	public void BP_27_MatchPlayerFailed_WritesSlotId(int slotId, string expected)
	{
		PacketWriter.Build(writer => writer.MatchPlayerFailed(slotId)).Should().Equal(Convert.FromHexString(expected));
	}

	[Fact]
	[Trait("Technique", "EP")]
	[Trait("Source", Source + "test_write_match_complete")]
	public void BP_28_MatchComplete_WritesHeaderWithEmptyPayload()
	{
		PacketWriter.Build(writer => writer.MatchComplete()).Should().Equal(Convert.FromHexString("3a000000000000"));
	}

	[Fact]
	[Trait("Technique", "EP")]
	[Trait("Source", Source + "test_write_match_skip")]
	public void BP_29_MatchSkip_WritesHeaderWithEmptyPayload()
	{
		PacketWriter.Build(writer => writer.MatchSkip()).Should().Equal(Convert.FromHexString("3d000000000000"));
	}

	[Theory]
	[Trait("Technique", "EP")]
	[Trait("Source", Source + "test_write_channel_join")]
	[InlineData("#osu", "400000060000000b04236f7375")]
	[InlineData("", "4000000100000000")]
	public void BP_30_ChannelJoin_WritesChannelName(string name, string expected)
	{
		PacketWriter.Build(writer => writer.ChannelJoin(name)).Should().Equal(Convert.FromHexString(expected));
	}

	[Theory]
	[Trait("Technique", "EP")]
	[Trait("Source", Source + "test_write_channel_info")]
	[InlineData("#osu", "le topique", 123, "410000140000000b04236f73750b0a6c6520746f70697175657b00")]
	[InlineData("", "", 0, "4100000400000000000000")]
	public void BP_31_ChannelInfo_WritesNameTopicAndPlayerCount(string name, string topic, int playerCount,
		string expected)
	{
		PacketWriter.Build(writer => writer.ChannelInfo(name, topic, playerCount))
			.Should().Equal(Convert.FromHexString(expected));
	}

	[Theory]
	[Trait("Technique", "EP")]
	[Trait("Source", Source + "test_write_channel_kick")]
	[InlineData("#osu", "420000060000000b04236f7375")]
	[InlineData("", "4200000100000000")]
	public void BP_32_ChannelKick_WritesChannelName(string name, string expected)
	{
		PacketWriter.Build(writer => writer.ChannelKick(name)).Should().Equal(Convert.FromHexString(expected));
	}

	[Theory]
	[Trait("Technique", "EP")]
	[Trait("Source", Source + "test_write_channel_auto_join")]
	[InlineData("#osu", "le topique", 123, "430000140000000b04236f73750b0a6c6520746f70697175657b00")]
	[InlineData("", "", 0, "4300000400000000000000")]
	public void BP_33_ChannelAutoJoin_WritesNameTopicAndPlayerCount(string name, string topic, int playerCount,
		string expected)
	{
		PacketWriter.Build(writer => writer.ChannelAutoJoin(name, topic, playerCount))
			.Should().Equal(Convert.FromHexString(expected));
	}

	[Theory]
	[Trait("Technique", "BVA")]
	[Trait("Source", Source + "test_write_bancho_privileges")]
	[InlineData(0, "4700000400000000000000")]
	[InlineData(int.MaxValue, "47000004000000ffffff7f")]
	public void BP_34_Privileges_WritesPrivilegeBits(int privileges, string expected)
	{
		PacketWriter.Build(writer => writer.Privileges(privileges)).Should().Equal(Convert.FromHexString(expected));
	}

	[Theory]
	[Trait("Technique", "EP")]
	[Trait("Source", Source + "test_write_friends_list")]
	[InlineData(new[] { 1, 4, 1001 }, "4800000e00000003000100000004000000e9030000")]
	[InlineData(new int[] { }, "480000020000000000")]
	public void BP_35_FriendsList_WritesCountThenIds(int[] friends, string expected)
	{
		PacketWriter.Build(writer => writer.FriendsList(friends)).Should().Equal(Convert.FromHexString(expected));
	}

	[Theory]
	[Trait("Technique", "BVA")]
	[Trait("Source", Source + "test_write_protocol_version")]
	[InlineData(0, "4b00000400000000000000")]
	[InlineData(int.MaxValue, "4b000004000000ffffff7f")]
	public void BP_36_ProtocolVersion_WritesVersion(int version, string expected)
	{
		PacketWriter.Build(writer => writer.ProtocolVersion(version)).Should().Equal(Convert.FromHexString(expected));
	}

	[Theory]
	[Trait("Technique", "EP")]
	[Trait("Source", Source + "test_write_main_menu_icon")]
	[InlineData("https://icon-url.ca/a.png", "https://onclick-url.ca/a.png",
		"4c0000380000000b3668747470733a2f2f69636f6e2d75726c2e63612f612e706e677c" +
		"68747470733a2f2f6f6e636c69636b2d75726c2e63612f612e706e67")]
	[InlineData("", "", "4c0000030000000b017c")]
	public void BP_37_MainMenuIcon_WritesBothUrlsJoinedByPipe(string iconUrl, string onclickUrl, string expected)
	{
		PacketWriter.Build(writer => writer.MainMenuIcon(iconUrl, onclickUrl))
			.Should().Equal(Convert.FromHexString(expected));
	}

	[Fact]
	[Trait("Technique", "EP")]
	[Trait("Source", Source + "test_write_monitor")]
	public void BP_38_Monitor_WritesHeaderWithEmptyPayload()
	{
		PacketWriter.Build(writer => writer.Monitor()).Should().Equal(Convert.FromHexString("50000000000000"));
	}

	[Theory]
	[Trait("Technique", "BVA")]
	[Trait("Source", Source + "test_write_match_player_skipped")]
	[InlineData(0, "5100000400000000000000")]
	[InlineData(int.MaxValue, "51000004000000ffffff7f")]
	public void BP_39_MatchPlayerSkipped_WritesUserId(int userId, string expected)
	{
		PacketWriter.Build(writer => writer.MatchPlayerSkipped(userId)).Should().Equal(Convert.FromHexString(expected));
	}

	[Theory]
	[Trait("Technique", "EP")]
	[Trait("Source", Source + "test_write_user_presence")]
	[InlineData(1001, "cmyui", -5, 38, 31, 0, 43.768, -79.522, 42,
		"5300001a000000e90300000b05636d79756913261f6f122f42440b9fc22a000000")]
	[InlineData(0, "", 0, 0, 0, 0, 0.0, 0.0, 0, "530000140000000000000000180000000000000000000000000000")]
	public void BP_40_UserPresence_WritesOffsetPrivilegesAndCoordinates(int userId, string name, int utcOffset,
		int countryCode, int privileges, int mode, double longitude, double latitude, int globalRank, string expected)
	{
		PacketWriter.Build(writer => writer.UserPresence(userId, name, utcOffset, countryCode, privileges, mode,
				longitude, latitude, globalRank))
			.Should().Equal(Convert.FromHexString(expected));
	}

	[Theory]
	[Trait("Technique", "BVA")]
	[Trait("Source", Source + "test_write_restart_server")]
	[InlineData(0, "5600000400000000000000")]
	[InlineData(int.MaxValue, "56000004000000ffffff7f")]
	public void BP_41_RestartServer_WritesDelay(int ms, string expected)
	{
		PacketWriter.Build(writer => writer.RestartServer(ms)).Should().Equal(Convert.FromHexString(expected));
	}

	[Fact]
	[Trait("Technique", "EP")]
	[Trait("Source", Source + "test_write_match_invite")]
	public void BP_42_MatchInvite_WritesInviteAsMessageFromInviter()
	{
		const string message = "Come join my game: [osump://7/secret party].";

		PacketWriter.Build(writer => writer.MatchInvite(1001, "cmyui", message, "cover"))
			.Should().Equal(Convert.FromHexString(
				"58000040000000" +
				"0b05636d797569" + // sender "cmyui"
				"0b2c436f6d65206a6f696e206d792067616d653a205b6f73756d703a2f2f372f7365637265742070617274795d2e" + // message
				"0b05636f766572" + // recipient "cover"
				"e9030000")); // sender id 1001
	}

	[Fact]
	[Trait("Technique", "EP")]
	[Trait("Source", Source + "test_channel_info_end")]
	public void BP_43_ChannelInfoEnd_WritesHeaderWithEmptyPayload()
	{
		PacketWriter.Build(writer => writer.ChannelInfoEnd()).Should().Equal(Convert.FromHexString("59000000000000"));
	}

	[Theory]
	[Trait("Technique", "EP")]
	[Trait("Source", Source + "test_write_match_change_password")]
	[InlineData("newpassword", "5b00000d0000000b0b6e657770617373776f7264")]
	[InlineData("", "5b00000100000000")]
	public void BP_44_MatchChangePassword_WritesPassword(string password, string expected)
	{
		PacketWriter.Build(writer => writer.MatchChangePassword(password)).Should().Equal(Convert.FromHexString(expected));
	}

	[Theory]
	[Trait("Technique", "BVA")]
	[Trait("Source", Source + "test_write_silence_end")]
	[InlineData(0, "5c00000400000000000000")]
	[InlineData(int.MaxValue, "5c000004000000ffffff7f")]
	public void BP_45_SilenceEnd_WritesDelta(int delta, string expected)
	{
		PacketWriter.Build(writer => writer.SilenceEnd(delta)).Should().Equal(Convert.FromHexString(expected));
	}

	[Theory]
	[Trait("Technique", "BVA")]
	[Trait("Source", Source + "test_write_user_silenced")]
	[InlineData(0, "5e00000400000000000000")]
	[InlineData(int.MaxValue, "5e000004000000ffffff7f")]
	public void BP_46_UserSilenced_WritesUserId(int userId, string expected)
	{
		PacketWriter.Build(writer => writer.UserSilenced(userId)).Should().Equal(Convert.FromHexString(expected));
	}

	[Theory]
	[Trait("Technique", "BVA")]
	[Trait("Source", Source + "test_write_user_presence_single")]
	[InlineData(0, "5f00000400000000000000")]
	[InlineData(int.MaxValue, "5f000004000000ffffff7f")]
	public void BP_47_UserPresenceSingle_WritesUserId(int userId, string expected)
	{
		PacketWriter.Build(writer => writer.UserPresenceSingle(userId)).Should().Equal(Convert.FromHexString(expected));
	}

	[Theory]
	[Trait("Technique", "EP")]
	[Trait("Source", Source + "test_write_user_presence_bundle")]
	[InlineData(new[] { 1, 4, 1001 }, "6000000e00000003000100000004000000e9030000")]
	[InlineData(new int[] { }, "600000020000000000")]
	public void BP_48_UserPresenceBundle_WritesCountThenIds(int[] userIds, string expected)
	{
		PacketWriter.Build(writer => writer.UserPresenceBundle(userIds)).Should().Equal(Convert.FromHexString(expected));
	}

	[Theory]
	[Trait("Technique", "EP")]
	[Trait("Source", Source + "test_write_user_dm_blocked")]
	[InlineData("cover", "6400000d00000000000b05636f76657200000000")]
	[InlineData("", "6400000700000000000000000000")]
	public void BP_49_UserDmBlocked_WritesMessageWithOnlyRecipient(string target, string expected)
	{
		PacketWriter.Build(writer => writer.UserDmBlocked(target)).Should().Equal(Convert.FromHexString(expected));
	}

	[Theory]
	[Trait("Technique", "EP")]
	[Trait("Source", Source + "test_write_target_silenced")]
	[InlineData("cover", "6500000d00000000000b05636f76657200000000")]
	[InlineData("", "6500000700000000000000000000")]
	public void BP_50_TargetSilenced_WritesMessageWithOnlyRecipient(string target, string expected)
	{
		PacketWriter.Build(writer => writer.TargetSilenced(target)).Should().Equal(Convert.FromHexString(expected));
	}

	[Fact]
	[Trait("Technique", "EP")]
	[Trait("Source", Source + "test_write_version_update_forced")]
	public void BP_51_VersionUpdateForced_WritesHeaderWithEmptyPayload()
	{
		PacketWriter.Build(writer => writer.VersionUpdateForced()).Should().Equal(Convert.FromHexString("66000000000000"));
	}

	[Theory]
	[Trait("Technique", "BVA")]
	[Trait("Source", Source + "test_write_switch_server")]
	[InlineData(0, "6700000400000000000000")]
	[InlineData(int.MaxValue, "67000004000000ffffff7f")]
	public void BP_52_SwitchServer_WritesValue(int t, string expected)
	{
		PacketWriter.Build(writer => writer.SwitchServer(t)).Should().Equal(Convert.FromHexString(expected));
	}

	[Fact]
	[Trait("Technique", "EP")]
	[Trait("Source", Source + "test_write_account_restricted")]
	public void BP_53_AccountRestricted_WritesHeaderWithEmptyPayload()
	{
		PacketWriter.Build(writer => writer.AccountRestricted()).Should().Equal(Convert.FromHexString("68000000000000"));
	}

	[Theory]
	[Trait("Technique", "EP")]
	[Trait("Source", Source + "test_write_rtx")]
	[InlineData("yoyoo rip rtx", "6900000f0000000b0d796f796f6f2072697020727478")]
	[InlineData("", "6900000100000000")]
	public void BP_54_Rtx_WritesText(string msg, string expected)
	{
		PacketWriter.Build(writer => writer.Rtx(msg)).Should().Equal(Convert.FromHexString(expected));
	}

	[Fact]
	[Trait("Technique", "EP")]
	[Trait("Source", Source + "test_write_match_abort")]
	public void BP_55_MatchAbort_WritesHeaderWithEmptyPayload()
	{
		PacketWriter.Build(writer => writer.MatchAbort()).Should().Equal(Convert.FromHexString("6a000000000000"));
	}

	[Theory]
	[Trait("Technique", "EP")]
	[Trait("Source", Source + "test_write_switch_tournament_server")]
	[InlineData("61.91.139.24", "6b00000e0000000b0c36312e39312e3133392e3234")]
	[InlineData("", "6b00000100000000")]
	public void BP_56_SwitchTournamentServer_WritesAddress(string ip, string expected)
	{
		PacketWriter.Build(writer => writer.SwitchTournamentServer(ip)).Should().Equal(Convert.FromHexString(expected));
	}

	// The match of bancho.py's _make_match: two occupied slots (not ready and ready) and fourteen open ones, free mods on.
	internal static RoomPacket MakeRoom()
	{
		return new RoomPacket(7, true, 64, "party", "secret", "Camellia - Exit This Earth's Atomosphere", 33852,
			"60b725f10c9c85c70d97880dfe8191b3",
			[
				new RoomSlotPacket(4, 1, 64, 1001),
				new RoomSlotPacket(8, 2, 16, 32),
				..Enumerable.Repeat(new RoomSlotPacket(1, 0, 0, null), 14)
			],
			32, 0, 2, 2, true, 123_456);
	}

	// bancho.py's _expected_match_payload, one field per line.
	private static byte[] ExpectedMatchPayload(bool sendPassword)
	{
		return Convert.FromHexString(
			"0700" + "01" + "00" + "40000000" + // id u16 7, in progress, room type 0, mods u32 64
			"0b057061727479" + // name "party"
			(sendPassword ? "0b06736563726574" : "0b00") + // password "secret", or 0x0B with length 0 when hidden
			"0b2843616d656c6c6961202d2045786974205468697320456172746827732041746f6d6f737068657265" + // map name
			"3c840000" + // map id 33852
			"0b203630623732356631306339633835633730643937383830646665383139316233" + // map md5
			"0408" + string.Concat(Enumerable.Repeat("01", 14)) + // slot statuses 4, 8, then open
			"0102" + string.Concat(Enumerable.Repeat("00", 14)) + // slot teams 1, 2, then neutral
			"e9030000" + "20000000" + // player ids of the occupied slots, 1001 and 32
			"20000000" + "00" + "02" + "02" + "01" + // host id 32, mode 0, win condition 2, team type 2, free mods
			"40000000" + "10000000" + string.Concat(Enumerable.Repeat("00000000", 14)) + // slot mods 64, 16, then 0
			"40e20100"); // seed 123456
	}

	private static byte[] UserStatsWithPp(int pp)
	{
		return PacketWriter.Build(writer => writer.UserStats(1001, 0, "", "", 0, 0, 0, 1_238_917_112L, 92.32, 3821,
			3_812_428_392L, 42, pp));
	}

	// bancho.py's _packet: u16 id, one padding byte, u32 payload length, payload.
	private static byte[] Packet(ushort packetId, byte[] payload)
	{
		return
		[
			(byte)packetId, (byte)(packetId >> 8), 0x00,
			..BitConverter.GetBytes(payload.Length), // little-endian on every platform .NET runs the tests on
			..payload
		];
	}
}
