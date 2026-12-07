using System.Net;
using Basil.Domain.Scores;
using Basil.Domain.Spectating;
using Basil.Domain.Users;
using Basil.Protocol.Game.Stable.Models.Multiplayer;
using Basil.Protocol.Game.Stable.Wire.Packets;
using Basil.Tests.Shared.Clients.Stable;
using Basil.Tests.Support;

namespace Basil.Tests.Stories;

/// <summary>
/// NR-1 through NR-9: normal multiplayer room creation, joining, host settings and freemod rules,
/// player mod changes, #multiplayer !mp commands, room management and round lifecycle, chat isolation,
/// immediate disposal when empty, and invisibility to REST API and tourney clients.
/// Cases: tests/Design/S5-normal-rooms-and-scores.md.
/// </summary>
[Collection(BasilCollection.Name)]
public sealed class NormalRoomTests(PostgresServer server)
{
	private const string Password = "SecretPass123!";
	private const string Spec = "docs/user-stories.md (before d811eba05)";

	private const int ModHidden = 8;
	private const int ModHardRock = 16;
	private const int ModDoubleTime = 64;

	private const int TeamTypeTeamVs = 2;
	private const int WinConditionAccuracy = 1;

	private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(20);
	private static readonly TimeSpan PollTimeout = TimeSpan.FromSeconds(3);

	[Fact]
	[Trait("Story", "NR-1")]
	[Trait("Technique", "Scenario")]
	[Trait("Source", Spec + " NR-1")]
	public async Task NR_1_Player_Creates_Normal_Room_And_Is_Seated_As_Host()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await BasilHost.StartAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var opener = await SignInPlayerAsync(host, http, "nr1_host", ct);
		var watcher = await SignInPlayerAsync(host, http, "nr1_watcher", ct);

		await watcher.SendAsync(ct, ClientPackets.JoinLobby());
		await opener.SendAsync(ct, ClientPackets.JoinLobby());

		var create = await opener.SendAsync(ct, ClientPackets.CreateMatch(ClientPackets.BlankRoom("NR1 Public Room")));
		var joined = create.Packets.OfType<MatchJoined>().SingleOrDefault();

		joined.Should().NotBeNull();
		joined!.Room.Name.Should().Be("NR1 Public Room");
		joined.Room.HostId.Should().Be(opener.UserId);
		joined.Room.Slots[0].HasPlayer.Should().BeTrue();
		joined.Room.Slots[0].PlayerId.Should().Be(opener.UserId);

		var lobbyAnnounce = await watcher.PollUntilAsync<RoomUpdated>(
			packet => packet.Room.Id == joined.Room.Id, PollInterval, PollTimeout, ct);
		lobbyAnnounce.Match.Should().NotBeNull();
		lobbyAnnounce.Match!.Room.Name.Should().Be("NR1 Public Room");
		lobbyAnnounce.Match.Room.HostId.Should().Be(opener.UserId);
	}

	[Fact]
	[Trait("Story", "NR-1")]
	[Trait("Technique", "EP")]
	[Trait("Source", Spec + " NR-1")]
	public async Task NR_1_Player_Cannot_Hold_Two_Rooms_At_Once()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await BasilHost.StartAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var player = await SignInPlayerAsync(host, http, "nr1_two_rooms", ct);

		var first = (await player.SendAsync(ct, ClientPackets.CreateMatch(ClientPackets.BlankRoom("First Room"))))
			.Packets.OfType<MatchJoined>().Single();

		var second = await player.SendAsync(ct, ClientPackets.CreateMatch(ClientPackets.BlankRoom("Second Room")));

		second.Packets.OfType<MatchJoinFailed>().Should().NotBeEmpty();
		second.Packets.OfType<MatchJoined>().Should().BeEmpty();

		var reply = await SendMpCommandAsync(host, player, "!mp settings",
			text => text.Contains("Room name: First Room (this room)"), ct);
		reply.Should().NotBeNull();
	}

	[Fact]
	[Trait("Story", "NR-2")]
	[Trait("Technique", "EP")]
	[Trait("Source", Spec + " NR-2")]
	public async Task NR_2_Player_Joins_Public_And_Password_Protected_Room()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await BasilHost.StartAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var roomHost = await SignInPlayerAsync(host, http, "nr2_host", ct);
		var guest = await SignInPlayerAsync(host, http, "nr2_guest", ct);

		var publicRoom = (await roomHost.SendAsync(ct, ClientPackets.CreateMatch(ClientPackets.BlankRoom("NR2 Open"))))
			.Packets.OfType<MatchJoined>().Single().Room;

		var openJoin = await guest.SendAsync(ct, ClientPackets.JoinMatch(publicRoom.Id));
		openJoin.Packets.OfType<MatchJoined>().Should().ContainSingle(m => m.Room.Id == publicRoom.Id);

		await guest.SendAsync(ct, ClientPackets.PartMatch());
		await roomHost.SendAsync(ct, ClientPackets.PartMatch());

		var lockedRoom = (await roomHost.SendAsync(ct,
				ClientPackets.CreateMatch(ClientPackets.BlankRoom("NR2 Locked", password: "correct-horse"))))
			.Packets.OfType<MatchJoined>().Single().Room;

		var wrongJoin = await guest.SendAsync(ct, ClientPackets.JoinMatch(lockedRoom.Id, "wrong-password"));
		wrongJoin.Packets.OfType<MatchJoinFailed>().Should().NotBeEmpty();
		wrongJoin.Packets.OfType<MatchJoined>().Should().BeEmpty();

		var rightJoin = await guest.SendAsync(ct, ClientPackets.JoinMatch(lockedRoom.Id, "correct-horse"));
		var joined = rightJoin.Packets.OfType<MatchJoined>().SingleOrDefault();
		joined.Should().NotBeNull();
		joined!.Room.Id.Should().Be(lockedRoom.Id);

		var hostSawGuest = await roomHost.PollUntilAsync<RoomUpdated>(
			packet => packet.Room.Id == lockedRoom.Id && packet.Room.Slots.Any(s => s.PlayerId == guest.UserId),
			PollInterval, PollTimeout, ct);
		hostSawGuest.Match.Should().NotBeNull();
	}

	[Fact]
	[Trait("Story", "NR-3")]
	[Trait("Technique", "DT")]
	[Trait("Source", Spec + " NR-3")]
	public async Task NR_3_Host_Changes_Settings_Map_Size_And_Mods_With_Freemod_Off_And_On()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await BasilHost.StartAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var roomHost = await SignInPlayerAsync(host, http, "nr3_host", ct);

		var created = (await roomHost.SendAsync(ct, ClientPackets.CreateMatch(ClientPackets.BlankRoom("NR3 Initial"))))
			.Packets.OfType<MatchJoined>().Single().Room;

		// Change room name, beatmap, team mode, win condition, and password.
		var updatedSettings = created with
		{
			Name = "NR3 Configured",
			MapId = 75,
			MapMd5 = "0123456789abcdef0123456789abcdef",
			MapName = "Artist - Title [Insane]",
			TeamType = TeamTypeTeamVs,
			WinCondition = WinConditionAccuracy
		};
		await roomHost.SendAsync(ct,
			ClientPackets.MatchChangeSettings(updatedSettings),
			ClientPackets.MatchChangePassword(updatedSettings, "nr3pass"));

		var (sizeReply, sizePackets) = await SendMpCommandWithPacketsAsync(host, roomHost, "!mp size 6",
			text => text == "Changed the room size to 6.", ct);
		sizeReply.Should().NotBeNull();

		var latest = sizePackets.OfType<RoomUpdated>()
				.LastOrDefault(r => r.Room.Id == created.Id && r.Room.Slots.Count(s => s.Status != (int)WireSlotStatus.Locked) == 6)?.Room
			?? (await roomHost.PollUntilAsync<RoomUpdated>(
				r => r.Room.Id == created.Id && r.Room.Slots.Count(s => s.Status != (int)WireSlotStatus.Locked) == 6,
				PollInterval, PollTimeout, ct)).Match?.Room;
		latest.Should().NotBeNull();
		latest!.Name.Should().Be("NR3 Configured");
		latest.MapId.Should().Be(75);
		latest.MapMd5.Should().Be("0123456789abcdef0123456789abcdef");
		latest.TeamType.Should().Be(TeamTypeTeamVs);
		latest.WinCondition.Should().Be(WinConditionAccuracy);
		latest.Slots.Count(s => s.Status != (int)WireSlotStatus.Locked).Should().Be(6);

		// Freemod OFF: host's mods become the room's mods.
		var freemodOffMods = await roomHost.SendAsync(ct, ClientPackets.MatchChangeMods(ModHidden | ModHardRock));
		var roomOff = freemodOffMods.Packets.OfType<RoomUpdated>().Last().Room;
		roomOff.FreeMods.Should().BeFalse();
		roomOff.Mods.Should().Be(ModHidden | ModHardRock);
		roomOff.Slots[0].Mods.Should().Be(0);

		// Freemod ON: speed-changing mods (DT) go to the room; non-speed mods (HD, HR) go to the host's slot.
		await roomHost.SendAsync(ct, ClientPackets.MatchChangeSettings(roomOff with { Mods = 0, FreeMods = true }));
		var freemodOnMods = await roomHost.SendAsync(ct,
			ClientPackets.MatchChangeMods(ModHidden | ModHardRock | ModDoubleTime));
		var roomOn = freemodOnMods.Packets.OfType<RoomUpdated>().Last().Room;
		roomOn.FreeMods.Should().BeTrue();
		roomOn.Mods.Should().Be(ModDoubleTime);
		roomOn.Slots[0].Mods.Should().Be(ModHidden | ModHardRock);
	}

	[Fact]
	[Trait("Story", "NR-4")]
	[Trait("Technique", "EP")]
	[Trait("Source", Spec + " NR-4")]
	public async Task NR_4_Player_Changes_Own_Mods_Respects_Freemod_And_Blocks_Speed_Mods()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await BasilHost.StartAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var roomHost = await SignInPlayerAsync(host, http, "nr4_host", ct);
		var guest = await SignInPlayerAsync(host, http, "nr4_guest", ct);

		var room = (await roomHost.SendAsync(ct, ClientPackets.CreateMatch(ClientPackets.BlankRoom("NR4 Room"))))
			.Packets.OfType<MatchJoined>().Single().Room;
		await guest.SendAsync(ct, ClientPackets.JoinMatch(room.Id));

		// Freemod OFF: non-host mod change is ignored.
		var ignored = await guest.SendAsync(ct, ClientPackets.MatchChangeMods(ModHidden));
		var afterIgnored = ignored.Packets.OfType<RoomUpdated>().LastOrDefault()?.Room;
		if (afterIgnored is not null)
		{
			afterIgnored.Mods.Should().Be(0);
			afterIgnored.Slots.Single(s => s.PlayerId == guest.UserId).Mods.Should().Be(0);
		}

		// Enable Freemod ON.
		await roomHost.SendAsync(ct, ClientPackets.MatchChangeSettings(room with { FreeMods = true }));
		await guest.PollUntilAsync<RoomUpdated>(p => p.Room.FreeMods, PollInterval, PollTimeout, ct);

		// Valid slot mods (HD + HR) are applied to guest's slot.
		var validMods = await guest.SendAsync(ct, ClientPackets.MatchChangeMods(ModHidden | ModHardRock));
		var afterValid = validMods.Packets.OfType<RoomUpdated>().Last().Room;
		afterValid.Slots.Single(s => s.PlayerId == guest.UserId).Mods.Should().Be(ModHidden | ModHardRock);

		// Speed-changing mod (DT) is stripped from guest's slot and does not mutate room mods.
		var withSpeed = await guest.SendAsync(ct, ClientPackets.MatchChangeMods(ModHidden | ModDoubleTime));
		var afterSpeed = withSpeed.Packets.OfType<RoomUpdated>().Last().Room;
		var guestSlot = afterSpeed.Slots.Single(s => s.PlayerId == guest.UserId);
		(guestSlot.Mods & ModDoubleTime).Should().Be(0);
		(guestSlot.Mods & ModHidden).Should().Be(ModHidden);
		(afterSpeed.Mods & ModDoubleTime).Should().Be(0);
	}

	[Fact]
	[Trait("Story", "NR-5")]
	[Trait("Technique", "EP")]
	[Trait("Source", Spec + " NR-5")]
	public async Task NR_5_Host_Runs_Mp_Commands_In_Multiplayer_And_Refuses_Ref_Commands()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await BasilHost.StartAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var roomHost = await SignInPlayerAsync(host, http, "nr5_host", ct);
		var other = await SignInPlayerAsync(host, http, "nr5_other", ct);

		var room = (await roomHost.SendAsync(ct, ClientPackets.CreateMatch(ClientPackets.BlankRoom("NR5 Room"))))
			.Packets.OfType<MatchJoined>().Single().Room;

		(await SendMpCommandAsync(host, roomHost, "!mp settings",
			text => text.Contains("Room name: NR5 Room (this room)"), ct)).Should().NotBeNull();
		(await SendMpCommandAsync(host, roomHost, "!mp name NR5 Renamed",
			text => text == "Room name updated to \"NR5 Renamed\".", ct)).Should().NotBeNull();
		(await SendMpCommandAsync(host, roomHost, "!mp password secret",
			text => text == "Changed the room password.", ct)).Should().NotBeNull();
		(await SendMpCommandAsync(host, roomHost, "!mp size 8",
			text => text == "Changed the room size to 8.", ct)).Should().NotBeNull();
		(await SendMpCommandAsync(host, roomHost, "!mp mods Freemod",
			text => text == "Enabled Freemod", ct)).Should().NotBeNull();
		(await SendMpCommandAsync(host, roomHost, "!mp timer 30",
			text => text == "Started a 30-second countdown.", ct)).Should().NotBeNull();
		(await SendMpCommandAsync(host, roomHost, "!mp aborttimer",
			text => text == "Countdown aborted.", ct)).Should().NotBeNull();

		foreach (var refCommand in new[]
		{
			$"!mp addref {other.Identity.Name}",
			$"!mp removeref {other.Identity.Name}",
			"!mp listrefs"
		})
		{
			var reply = await SendMpCommandAsync(host, roomHost, refCommand,
				text => text == "This room has no referees.", ct);
			reply.Should().NotBeNull($"'{refCommand}' should report that normal rooms have no referees");
		}
	}

	[Fact]
	[Trait("Story", "NR-6")]
	[Trait("Technique", "Scenario")]
	[Trait("Source", Spec + " NR-6")]
	public async Task NR_6_Host_Moves_Locks_Invites_Transfers_Host_Kicks_Bans_And_Closes_Room()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await BasilHost.StartAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var hostA = await SignInPlayerAsync(host, http, "nr6_host_a", ct);
		var playerB = await SignInPlayerAsync(host, http, "nr6_player_b", ct);
		var playerC = await SignInPlayerAsync(host, http, "nr6_player_c", ct);

		var room = (await hostA.SendAsync(ct, ClientPackets.CreateMatch(ClientPackets.BlankRoom("NR6 Room"))))
			.Packets.OfType<MatchJoined>().Single().Room;

		// Invite player B (server delivers ServerPacketType.MatchInvite = 88) and lock slot 6 (index 5).
		await hostA.SendAsync(ct,
			ClientPackets.MatchInvite(playerB.UserId),
			ClientPackets.MatchLock(5));

		var invite = await playerB.PollUntilAsync<OtherPacket>(
			packet => packet.Id == (int)ServerPacketType.MatchInvite &&
			          PacketReader.ForPayload(packet.Payload).ReadMessage().Text.Contains($"osump://{room.Id}/"),
			PollInterval, PollTimeout, ct);
		invite.Match.Should().NotBeNull();

		// B joins and A moves B to slot 4 (1-based: slot 4 -> index 3).
		(await playerB.SendAsync(ct, ClientPackets.JoinMatch(room.Id))).Packets.OfType<MatchJoined>().Should().NotBeEmpty();
		await hostA.SendAsync(ct, ClientPackets.SendPublicMessage("#multiplayer", $"!mp move {playerB.Identity.Name} 4"));
		var movedUpdate = await hostA.PollUntilAsync<RoomUpdated>(
			r => r.Room.Id == room.Id && r.Room.Slots[3].PlayerId == playerB.UserId,
			PollInterval, PollTimeout, ct);
		var movedRoom = movedUpdate.Match?.Room;
		movedRoom.Should().NotBeNull();
		movedRoom!.Slots[5].Status.Should().Be((int)WireSlotStatus.Locked);
		movedRoom.Slots[3].PlayerId.Should().Be(playerB.UserId);

		// Kick B: B is removed but can rejoin.
		host.Clock.Advance(TimeSpan.FromSeconds(2));
		await hostA.SendAsync(ct, ClientPackets.SendPublicMessage("#multiplayer", $"!mp kick {playerB.Identity.Name}"));
		var kickedPacket = await playerB.PollUntilAsync<RoomDisposed>(
			d => d.RoomId == room.Id, PollInterval, PollTimeout, ct);
		kickedPacket.Match.Should().NotBeNull();
		(await playerB.SendAsync(ct, ClientPackets.JoinMatch(room.Id))).Packets.OfType<MatchJoined>().Should().NotBeEmpty();

		// Ban B: B is removed and cannot rejoin.
		host.Clock.Advance(TimeSpan.FromSeconds(2));
		await hostA.SendAsync(ct, ClientPackets.SendPublicMessage("#multiplayer", $"!mp ban {playerB.Identity.Name}"));
		await playerB.PollUntilAsync<RoomDisposed>(d => d.RoomId == room.Id, PollInterval, PollTimeout, ct);
		var rejoinBanned = await playerB.SendAsync(ct, ClientPackets.JoinMatch(room.Id));
		rejoinBanned.Packets.OfType<MatchJoinFailed>().Should().NotBeEmpty();
		rejoinBanned.Packets.OfType<MatchJoined>().Should().BeEmpty();

		// C joins and A transfers host to C.
		var cJoined = (await playerC.SendAsync(ct, ClientPackets.JoinMatch(room.Id)))
			.Packets.OfType<MatchJoined>().Single().Room;
		var slotOfC = cJoined.Slots.Select((slot, idx) => (slot, idx)).Single(x => x.slot.PlayerId == playerC.UserId).idx;

		await hostA.SendAsync(ct, ClientPackets.MatchTransferHost(slotOfC));
		var cBecameHost = await playerC.PollUntilAsync<RoomUpdated>(
			r => r.Room.Id == room.Id && r.Room.HostId == playerC.UserId, PollInterval, PollTimeout, ct);
		cBecameHost.Match.Should().NotBeNull();

		// New host C closes the non-empty room at once with !mp close.
		host.Clock.Advance(TimeSpan.FromSeconds(2));
		await playerC.SendAsync(ct, ClientPackets.SendPublicMessage("#multiplayer", "!mp close"));
		var cClosed = await playerC.PollUntilAsync<RoomDisposed>(d => d.RoomId == room.Id, PollInterval, PollTimeout, ct);
		cClosed.Match.Should().NotBeNull();
		var aClosed = await hostA.PollUntilAsync<RoomDisposed>(d => d.RoomId == room.Id, PollInterval, PollTimeout, ct);
		aClosed.Match.Should().NotBeNull();
	}

	[Fact]
	[Trait("Story", "NR-6")]
	[Trait("Technique", "StateTransition")]
	[Trait("Source", Spec + " NR-6")]
	public async Task NR_6_Full_Match_Lifecycle_Ready_Start_Score_And_Complete()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await BasilHost.StartAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var hostA = await SignInPlayerAsync(host, http, "nr6_round_a", ct);
		var playerB = await SignInPlayerAsync(host, http, "nr6_round_b", ct);

		var room = (await hostA.SendAsync(ct, ClientPackets.CreateMatch(
				ClientPackets.BlankRoom("NR6 Round", mapMd5: "0123456789abcdef0123456789abcdef", mapId: 100))))
			.Packets.OfType<MatchJoined>().Single().Room;
		await playerB.SendAsync(ct, ClientPackets.JoinMatch(room.Id));

		await hostA.SendAsync(ct, ClientPackets.MatchReady());
		await playerB.SendAsync(ct, ClientPackets.MatchReady());

		var started = await hostA.SendAsync(ct, ClientPackets.MatchStart());
		started.Packets.OfType<MatchStarted>().Should().NotBeEmpty();
		(await playerB.PollUntilAsync<MatchStarted>(_ => true, PollInterval, PollTimeout, ct)).Match.Should().NotBeNull();

		await hostA.SendAsync(ct, ClientPackets.MatchLoadComplete());
		var allLoaded = await playerB.SendAsync(ct, ClientPackets.MatchLoadComplete());
		allLoaded.Packets.OfType<MatchAllPlayersLoaded>().Should().NotBeEmpty();
		(await hostA.PollUntilAsync<MatchAllPlayersLoaded>(_ => true, PollInterval, PollTimeout, ct)).Match.Should().NotBeNull();

		var frame = new ScoreFrame(
			TimeSpan.FromSeconds(10),
			0,
			new ScoreState(new HitCounts(50, 2, 0, 10, 1, 0), 125000, 120, 120, true),
			200,
			0,
			null);
		await hostA.SendAsync(ct, ClientPackets.MatchScoreUpdate(frame));
		var receivedScore = await playerB.PollUntilAsync<MatchScoreReceived>(
			s => s.Frame.State.TotalScore == 125000, PollInterval, PollTimeout, ct);
		receivedScore.Match.Should().NotBeNull();

		await hostA.SendAsync(ct, ClientPackets.MatchComplete());
		var completed = await playerB.SendAsync(ct, ClientPackets.MatchComplete());
		completed.Packets.OfType<MatchCompleted>().Should().NotBeEmpty();
		(await hostA.PollUntilAsync<MatchCompleted>(_ => true, PollInterval, PollTimeout, ct)).Match.Should().NotBeNull();
	}

	[Fact]
	[Trait("Story", "NR-7")]
	[Trait("Technique", "EP")]
	[Trait("Source", Spec + " NR-7")]
	public async Task NR_7_Multiplayer_Chat_Is_Delivered_Only_To_Room_Members()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await BasilHost.StartAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var memberA = await SignInPlayerAsync(host, http, "nr7_member_a", ct);
		var memberB = await SignInPlayerAsync(host, http, "nr7_member_b", ct);
		var outsider = await SignInPlayerAsync(host, http, "nr7_outsider", ct);

		var room = (await memberA.SendAsync(ct, ClientPackets.CreateMatch(ClientPackets.BlankRoom("NR7 Chat Room"))))
			.Packets.OfType<MatchJoined>().Single().Room;
		await memberB.SendAsync(ct, ClientPackets.JoinMatch(room.Id));
		await outsider.SendAsync(ct, ClientPackets.JoinLobby());

		await memberA.SendAsync(ct, ClientPackets.SendPublicMessage("#multiplayer", "private room callout"));

		var bGotIt = await memberB.PollUntilAsync<MessageReceived>(
			m => m.Message.Recipient == "#multiplayer" && m.Message.Text == "private room callout",
			PollInterval, PollTimeout, ct);
		bGotIt.Match.Should().NotBeNull();

		var outsiderPoll = await outsider.PollAsync(ct);
		outsiderPoll.Packets.OfType<MessageReceived>()
			.Where(m => m.Message.Text == "private room callout")
			.Should().BeEmpty();
	}

	[Fact]
	[Trait("Story", "NR-8")]
	[Trait("Technique", "StateTransition")]
	[Trait("Source", Spec + " NR-8")]
	public async Task NR_8_Room_Is_Disposed_Immediately_When_Last_Player_Leaves()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await BasilHost.StartAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var playerA = await SignInPlayerAsync(host, http, "nr8_player_a", ct);
		var playerB = await SignInPlayerAsync(host, http, "nr8_player_b", ct);
		var watcher = await SignInPlayerAsync(host, http, "nr8_watcher", ct);

		await watcher.SendAsync(ct, ClientPackets.JoinLobby());
		var room = (await playerA.SendAsync(ct, ClientPackets.CreateMatch(ClientPackets.BlankRoom("NR8 Disposal Room"))))
			.Packets.OfType<MatchJoined>().Single().Room;
		await playerB.SendAsync(ct, ClientPackets.JoinMatch(room.Id));

		// First player leaves: room stays open and host transfers to B.
		await playerA.SendAsync(ct, ClientPackets.PartMatch());
		var hostTransferred = await playerB.PollUntilAsync<RoomUpdated>(
			r => r.Room.Id == room.Id && r.Room.HostId == playerB.UserId, PollInterval, PollTimeout, ct);
		hostTransferred.Match.Should().NotBeNull();

		// Last player leaves: room is disposed immediately with no match report kept.
		await playerB.SendAsync(ct, ClientPackets.PartMatch());
		var disposed = await watcher.PollUntilAsync<RoomDisposed>(
			d => d.RoomId == room.Id, PollInterval, PollTimeout, ct);
		disposed.Match.Should().NotBeNull();

		var rest = host.CreateRestClient(http);
		(await rest.SignInAsync(watcher.Identity.Name, watcher.Identity.Password, ct)).Success.Should().BeTrue();
		(await rest.GetAsync($"/v1/matches/{room.Id}", ct)).Status.Should().Be(HttpStatusCode.NotFound);
	}

	[Fact]
	[Trait("Story", "NR-9")]
	[Trait("Technique", "EP")]
	[Trait("Source", Spec + " NR-9")]
	public async Task NR_9_Normal_Room_Is_Invisible_To_Rest_Api_And_Tourney_Client()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await BasilHost.StartAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var roomHost = await SignInPlayerAsync(host, http, "nr9_host", ct);
		var outsider = await SignInPlayerAsync(host, http, "nr9_outsider", ct);

		var tourneyIdentity = StableIdentity.Create("nr9_tourney", Password, tourney: true);
		await host.CreateAccountAsync(tourneyIdentity, UserPrivileges.Player | UserPrivileges.Tournament, ct);
		var tourneyClient = host.CreateStableClient(http, tourneyIdentity);
		(await tourneyClient.LoginAsync(ct)).Accepted.Should().BeTrue();

		var room = (await roomHost.SendAsync(ct, ClientPackets.CreateMatch(ClientPackets.BlankRoom("NR9 Invisible Room"))))
			.Packets.OfType<MatchJoined>().Single().Room;

		// REST API does not expose normal rooms or match records.
		var rest = host.CreateRestClient(http);
		(await rest.SignInAsync(outsider.Identity.Name, outsider.Identity.Password, ct)).Success.Should().BeTrue();
		(await rest.GetAsync($"/v1/rooms/{room.Id}", ct)).Status.Should().Be(HttpStatusCode.NotFound);
		(await rest.GetAsync($"/v1/matches/{room.Id}", ct)).Status.Should().Be(HttpStatusCode.NotFound);

		// Tourney client sees nothing for a normal room id.
		var tourneyReply = await tourneyClient.SendAsync(ct, ClientPackets.TournamentMatchInfoRequest(room.Id));
		tourneyReply.Packets.OfType<RoomUpdated>().Where(r => r.Room.Id == room.Id).Should().BeEmpty();
		tourneyReply.Packets.OfType<MatchJoined>().Should().BeEmpty();
	}

	private static async Task<string?> SendMpCommandAsync(BasilHost host, StableClient client, string command,
		Func<string, bool> predicate, CancellationToken ct)
		=> (await SendMpCommandWithPacketsAsync(host, client, command, predicate, ct)).Reply;

	private static async Task<(string? Reply, List<StablePacket> Packets)> SendMpCommandWithPacketsAsync(
		BasilHost host, StableClient client, string command, Func<string, bool> predicate, CancellationToken ct)
	{
		host.Clock.Advance(TimeSpan.FromSeconds(2));
		var seen = new List<StablePacket>();
		var immediate = await client.SendAsync(ct, ClientPackets.SendPublicMessage("#multiplayer", command));
		seen.AddRange(immediate.Packets);

		var inline = immediate.Packets.OfType<MessageReceived>()
			.FirstOrDefault(m => m.Message.Sender == "BasilBot" && predicate(m.Message.Text));
		if (inline is not null) return (inline.Message.Text, seen);

		var polled = await client.PollUntilAsync<MessageReceived>(
			m => m.Message.Sender == "BasilBot" && predicate(m.Message.Text),
			PollInterval, PollTimeout, ct);
		seen.AddRange(polled.Packets);
		return (polled.Match?.Message.Text, seen);
	}

	private static async Task<StableClient> SignInPlayerAsync(BasilHost host, HttpClient http, string username,
		CancellationToken ct)
	{
		var identity = StableIdentity.Create(username, Password);
		await host.RegisterAsync(http, identity, ct);
		var client = host.CreateStableClient(http, identity);
		var login = await client.LoginAsync(ct);
		login.Accepted.Should().BeTrue();
		return client;
	}
}
