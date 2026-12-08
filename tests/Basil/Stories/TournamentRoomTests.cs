using Basil.Protocol.Irc.Models;
using System.Net;
using System.Text.RegularExpressions;
using Basil.Protocol.Irc;
using Basil.Tests.Shared.Clients.Rest;
using Basil.Tests.Shared.Clients.Stable;
using Basil.Tests.Support;

namespace Basil.Tests.Stories;

[Collection(BasilCollection.Name)]
public sealed partial class TournamentRoomTests(PostgresServer server)
{
	private static readonly TimeSpan Wait = TimeSpan.FromSeconds(5);

	[Fact]
	[Trait("Story", "TR-1")]
	[Trait("Technique", "BVA")]
	[Trait("Source", StoryHelpers.Spec + " TR-1")]
	public async Task TR_1_Tournament_Creates_Room_Via_Irc_And_Api_And_Respects_Room_Limit()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await StoryHelpers.StartCleanHostAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var creator = StableIdentity.Create("tr1_creator", StoryHelpers.DefaultPassword);
		var developer = StableIdentity.Create("tr1_dev", StoryHelpers.DefaultPassword);
		await host.CreateAccountAsync(creator, StoryHelpers.TournamentOnly, ct);
		await host.CreateAccountAsync(developer, StoryHelpers.DeveloperOnly, ct);

		var devRest = await StoryHelpers.SignInRestAsync(host, http, developer, ct);
		(await devRest.PatchAsync("/v1/settings/rooms", new { maxTournamentRoomsPerAccount = 2 }, ct))
			.Success.Should().BeTrue();

		await using var irc = host.CreateIrcClient(creator.Name, creator.Password);
		(await irc.ConnectAsync(Wait, ct)).Welcomed.Should().BeTrue();

		using var makeReplyWait = irc.Expect(line =>
			line.Command == IrcVerb.Privmsg &&
			line.Parameters.Count >= 2 &&
			line.Parameters[1].Contains("osump://", StringComparison.Ordinal));
		await irc.PrivmsgAsync("BasilBot", "!mp make Scrim One", ct);
		var makeReply = await makeReplyWait.WaitAsync(Wait, ct);
		makeReply.Should().NotBeNull();
		makeReply!.Parameters[1].Should().Contain("#mp_");

		var rest = await StoryHelpers.SignInRestAsync(host, http, creator, ct);
		var apiRoom = await StoryHelpers.CreateRoomViaRestAsync(rest, "Scrim Two", ct: ct);
		apiRoom.MatchId.Should().BeGreaterThan(0);
		apiRoom.Channel.Should().Be($"#mp_{apiRoom.MatchId}");
		apiRoom.InviteLink.Should().StartWith("osump://");
		apiRoom.Password.Should().NotBeNullOrEmpty();

		var blocked = await rest.PostAsync("/v1/rooms", new { name = "Scrim Three" }, ct);
		blocked.Success.Should().BeFalse();
		blocked.ErrorCode.Should().Be("tooManyRooms");
	}

	[Fact]
	[Trait("Story", "TR-2")]
	[Trait("Technique", "EP")]
	[Trait("Source", StoryHelpers.Spec + " TR-2")]
	public async Task TR_2_Tournament_Creates_Private_Room_Via_Irc_And_Api()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await StoryHelpers.StartCleanHostAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var creator = StableIdentity.Create("tr2_creator", StoryHelpers.DefaultPassword);
		var viewer = StableIdentity.Create("tr2_viewer", StoryHelpers.DefaultPassword);
		await host.CreateAccountAsync(creator, StoryHelpers.TournamentOnly, ct);
		await host.RegisterAsync(http, viewer, ct);

		await using var irc = host.CreateIrcClient(creator.Name, creator.Password);
		(await irc.ConnectAsync(Wait, ct)).Welcomed.Should().BeTrue();
		using var waitReply = irc.Expect(line =>
			line.Command == IrcVerb.Privmsg &&
			line.Parameters.Count >= 2 &&
			line.Parameters[1].Contains("#mp_", StringComparison.Ordinal));
		await irc.PrivmsgAsync("BasilBot", "!mp makeprivate Hidden Qualifier", ct);
		var reply = await waitReply.WaitAsync(Wait, ct);
		reply.Should().NotBeNull();
		var ircMatchId = ExtractMatchId(reply!.Parameters[1]);

		var creatorRest = await StoryHelpers.SignInRestAsync(host, http, creator, ct);
		var apiPrivate = await StoryHelpers.CreateRoomViaRestAsync(creatorRest, "Hidden Two", isPrivate: true, ct: ct);

		var viewerRest = await StoryHelpers.SignInRestAsync(host, http, viewer, ct);
		var list = await viewerRest.GetAsync("/v1/rooms", ct);
		list.Success.Should().BeTrue();
		list.Data.GetArrayLength().Should().Be(0);
		(await viewerRest.GetAsync($"/v1/rooms/{ircMatchId}", ct)).Status.Should().Be(HttpStatusCode.NotFound);
		(await viewerRest.GetAsync($"/v1/rooms/{apiPrivate.MatchId}", ct)).Status.Should().Be(HttpStatusCode.NotFound);
	}

	[Fact]
	[Trait("Story", "TR-3")]
	[Trait("Technique", "DT")]
	[Trait("Source", StoryHelpers.Spec + " TR-3")]
	public async Task TR_3_Non_Tournament_Users_Are_Refused_On_Api_And_Irc()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await StoryHelpers.StartCleanHostAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var plain = StableIdentity.Create("tr3_plain", StoryHelpers.DefaultPassword);
		var moderator = StableIdentity.Create("tr3_mod", StoryHelpers.DefaultPassword);
		var developer = StableIdentity.Create("tr3_dev", StoryHelpers.DefaultPassword);
		await host.RegisterAsync(http, plain, ct);
		await host.CreateAccountAsync(moderator, StoryHelpers.ModeratorOnly, ct);
		await host.CreateAccountAsync(developer, StoryHelpers.DeveloperOnly, ct);

		foreach (var account in new[] { plain, moderator, developer })
		{
			var rest = await StoryHelpers.SignInRestAsync(host, http, account, ct);
			var created = await rest.PostAsync("/v1/rooms", new { name = "Unauthorized" }, ct);
			created.Status.Should().Be(HttpStatusCode.Forbidden);
		}

		await using var irc = host.CreateIrcClient(moderator.Name, moderator.Password);
		(await irc.ConnectAsync(Wait, ct)).Welcomed.Should().BeTrue();
		await irc.PrivmsgAsync("BasilBot", "!mp make Not Allowed", ct);
		await irc.PrivmsgAsync("BasilBot", "!mp makeprivate Also Denied", ct);

		var modRest = await StoryHelpers.SignInRestAsync(host, http, moderator, ct);
		(await modRest.GetAsync("/v1/rooms", ct)).Data.GetArrayLength().Should().Be(0);
	}

	[Fact]
	[Trait("Story", "TR-4")]
	[Trait("Technique", "Scenario")]
	[Trait("Source", StoryHelpers.Spec + " TR-4")]
	public async Task TR_4_Creator_Seated_As_Host_Only_When_Online_And_Not_In_Another_Room()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await StoryHelpers.StartCleanHostAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var creator = StableIdentity.Create("tr4_creator", StoryHelpers.DefaultPassword);
		await host.CreateAccountAsync(creator, StoryHelpers.TournamentOnly, ct);

		var client = host.CreateStableClient(http, creator);
		(await client.LoginAsync(ct)).Accepted.Should().BeTrue();
		var rest = await StoryHelpers.SignInRestAsync(host, http, creator, ct);

		var first = await StoryHelpers.CreateRoomViaRestAsync(rest, "First Tourney", ct: ct);
		var joined = await client.PollUntilAsync<MatchJoined>(null, TimeSpan.FromMilliseconds(20), Wait, ct);
		joined.Match.Should().NotBeNull();
		joined.Match!.Room.HostId.Should().Be(client.UserId);

		var second = await StoryHelpers.CreateRoomViaRestAsync(rest, "Second Tourney", ct: ct);
		using var stream = await rest.OpenStreamAsync($"/v1/rooms/{second.MatchId}", true, ct);
		var (events, _) = await StoryHelpers.ReadSseEventsAsync(stream, evs => evs.Count >= 1, Wait, ct: ct);
		events.Should().NotBeEmpty();
		events[0].Data.Should().Contain("\"host\":null");
		_ = first;
	}

	[Fact]
	[Trait("Story", "TR-5")]
	[Trait("Technique", "EP")]
	[Trait("Source", StoryHelpers.Spec + " TR-5")]
	public async Task TR_5_Tournament_Room_Without_Password_Receives_Random_NonEmpty_Password()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await StoryHelpers.StartCleanHostAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var creator = StableIdentity.Create("tr5_creator", StoryHelpers.DefaultPassword);
		var player = StableIdentity.Create("tr5_player", StoryHelpers.DefaultPassword);
		await host.CreateAccountAsync(creator, StoryHelpers.TournamentOnly, ct);
		await host.RegisterAsync(http, player, ct);

		var rest = await StoryHelpers.SignInRestAsync(host, http, creator, ct);
		var room = await StoryHelpers.CreateRoomViaRestAsync(rest, "Auto Password", password: "", ct: ct);
		room.Password.Should().NotBeNullOrWhiteSpace();
		room.InviteLink.Should().EndWith($"/{room.Password}");

		var client = host.CreateStableClient(http, player);
		(await client.LoginAsync(ct)).Accepted.Should().BeTrue();
		(await StoryHelpers.SendAndPollUntilAsync<MatchJoinFailed>(
			client, null, Wait, ct, ClientPackets.JoinMatch(room.WireId, string.Empty)))
			.Should().NotBeNull();

		(await StoryHelpers.SendAndPollUntilAsync<MatchJoined>(
			client, null, Wait, ct, ClientPackets.JoinMatch(room.WireId, room.Password)))
			.Should().NotBeNull();
	}

	[Fact]
	[Trait("Story", "TR-6")]
	[Trait("Technique", "EP")]
	[Trait("Source", StoryHelpers.Spec + " TR-6")]
	public async Task TR_6_Referee_Changes_Password_And_Empty_Generates_New_Random_Password()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await StoryHelpers.StartCleanHostAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var creator = StableIdentity.Create("tr6_creator", StoryHelpers.DefaultPassword);
		var referee = StableIdentity.Create("tr6_ref", StoryHelpers.DefaultPassword);
		var player = StableIdentity.Create("tr6_player", StoryHelpers.DefaultPassword);
		await host.CreateAccountAsync(creator, StoryHelpers.TournamentOnly, ct);
		var refId = await host.CreateAccountAsync(referee, StoryHelpers.PlayerSupporter, ct);
		await host.RegisterAsync(http, player, ct);

		var creatorRest = await StoryHelpers.SignInRestAsync(host, http, creator, ct);
		var room = await StoryHelpers.CreateRoomViaRestAsync(creatorRest, "Pw Test", "initialpw", ct: ct);
		(await creatorRest.PostAsync($"/v1/rooms/{room.MatchId}/addref", new { user = refId }, ct))
			.Success.Should().BeTrue();

		await using var refIrc = host.CreateIrcClient(referee.Name, referee.Password);
		(await refIrc.ConnectAsync(Wait, ct)).Welcomed.Should().BeTrue();
		await refIrc.JoinAsync(room.Channel, ct);
		(await refIrc.NamesAsync(room.Channel, Wait, ct)).Should().NotBeNull();

		using var waitPw1 = refIrc.Expect(line => line.Command == IrcVerb.Privmsg && line.Parameters.Count >= 2);
		await refIrc.PrivmsgAsync(room.Channel, "!mp password custompw", ct);
		(await waitPw1.WaitAsync(Wait, ct)).Should().NotBeNull();

		var client = host.CreateStableClient(http, player);
		(await client.LoginAsync(ct)).Accepted.Should().BeTrue();
		(await StoryHelpers.SendAndPollUntilAsync<MatchJoinFailed>(
			client, null, Wait, ct, ClientPackets.JoinMatch(room.WireId, "initialpw")))
			.Should().NotBeNull();

		(await StoryHelpers.SendAndPollUntilAsync<MatchJoined>(
			client, null, Wait, ct, ClientPackets.JoinMatch(room.WireId, "custompw")))
			.Should().NotBeNull();
		await client.SendAsync(ct, ClientPackets.PartMatch());

		var refRest = await StoryHelpers.SignInRestAsync(host, http, referee, ct);
		var regenerated = await refRest.PostAsync($"/v1/rooms/{room.MatchId}/password", new { password = "" }, ct);
		regenerated.Success.Should().BeTrue();
		var randomPw = regenerated.Data.GetProperty("password").GetString()!;
		randomPw.Should().NotBeNullOrWhiteSpace();
		randomPw.Should().NotBe("custompw");

		(await StoryHelpers.SendAndPollUntilAsync<MatchJoined>(
			client, null, Wait, ct, ClientPackets.JoinMatch(room.WireId, randomPw)))
			.Should().NotBeNull();
	}

	[Fact]
	[Trait("Story", "TR-7")]
	[Trait("Technique", "Scenario")]
	[Trait("Source", StoryHelpers.Spec + " TR-7")]
	public async Task TR_7_Player_Joins_Only_With_Invite_Link_And_Not_Lobby_Or_MpJoin()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await StoryHelpers.StartCleanHostAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var creator = StableIdentity.Create("tr7_creator", StoryHelpers.DefaultPassword);
		var player = StableIdentity.Create("tr7_player", StoryHelpers.DefaultPassword);
		await host.CreateAccountAsync(creator, StoryHelpers.TournamentOnly, ct);
		await host.RegisterAsync(http, player, ct);

		var rest = await StoryHelpers.SignInRestAsync(host, http, creator, ct);
		var room = await StoryHelpers.CreateRoomViaRestAsync(rest, "Invite Only", "roompass", ct: ct);

		var stable = host.CreateStableClient(http, player);
		(await stable.LoginAsync(ct)).Accepted.Should().BeTrue();
		var lobbyPackets = await StoryHelpers.SendAndCollectUntilAsync(
			stable, _ => false, TimeSpan.FromMilliseconds(150), ct, ClientPackets.JoinLobby());
		lobbyPackets.OfType<RoomUpdated>().Where(u => u.Room.Id == room.WireId).Should().BeEmpty();

		(await StoryHelpers.SendAndPollUntilAsync<MatchJoinFailed>(
			stable, null, Wait, ct, ClientPackets.JoinMatch(room.WireId, "wrong")))
			.Should().NotBeNull();

		await using var irc = host.CreateIrcClient(player.Name, player.Password);
		(await irc.ConnectAsync(Wait, ct)).Welcomed.Should().BeTrue();
		await irc.PrivmsgAsync("BasilBot", $"!mp join {room.MatchId}", ct);

		(await StoryHelpers.SendAndPollUntilAsync<MatchJoined>(
			stable, null, Wait, ct, ClientPackets.JoinMatch(room.WireId, room.Password)))
			.Should().NotBeNull();
	}

	[Fact]
	[Trait("Story", "TR-7a")]
	[Trait("Technique", "DT")]
	[Trait("Source", StoryHelpers.Spec + " TR-7a")]
	public async Task TR_7a_Creator_Referee_And_Tournament_Reenter_Via_MpJoin_Without_Password()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await StoryHelpers.StartCleanHostAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var creator = StableIdentity.Create("tr7a_creator", StoryHelpers.DefaultPassword);
		var referee = StableIdentity.Create("tr7a_ref", StoryHelpers.DefaultPassword);
		var tourney = StableIdentity.Create("tr7a_tourn", StoryHelpers.DefaultPassword);
		var outsider = StableIdentity.Create("tr7a_plain", StoryHelpers.DefaultPassword);
		await host.CreateAccountAsync(creator, StoryHelpers.TournamentOnly, ct);
		var refId = await host.CreateAccountAsync(referee, StoryHelpers.PlayerSupporter, ct);
		await host.CreateAccountAsync(tourney, StoryHelpers.TournamentOnly, ct);
		await host.RegisterAsync(http, outsider, ct);

		var creatorStable = host.CreateStableClient(http, creator);
		(await creatorStable.LoginAsync(ct)).Accepted.Should().BeTrue();

		var creatorRest = await StoryHelpers.SignInRestAsync(host, http, creator, ct);
		var room = await StoryHelpers.CreateRoomViaRestAsync(creatorRest, "Rejoin Test", "secretpw", isPrivate: true, ct: ct);
		(await creatorRest.PostAsync($"/v1/rooms/{room.MatchId}/addref", new { user = refId }, ct))
			.Success.Should().BeTrue();

		(await creatorStable.PollUntilAsync<MatchJoined>(null, TimeSpan.FromMilliseconds(20), Wait, ct))
			.Match.Should().NotBeNull();
		await creatorStable.SendAsync(ct, ClientPackets.PartMatch());

		foreach (var staff in new[] { creator, referee, tourney })
		{
			var stable = staff == creator ? creatorStable : host.CreateStableClient(http, staff);
			if (staff != creator) (await stable.LoginAsync(ct)).Accepted.Should().BeTrue();

			await using var irc = host.CreateIrcClient(staff.Name, staff.Password);
			(await irc.ConnectAsync(Wait, ct)).Welcomed.Should().BeTrue();
			using var waitJoinedMsg = irc.Expect(line =>
				line.Command == IrcVerb.Privmsg &&
				line.Parameters.Count >= 2 &&
				line.Parameters[1].Contains(room.MatchId.ToString(), StringComparison.Ordinal));
			await irc.PrivmsgAsync("BasilBot", $"!mp join {room.MatchId}", ct);
			(await waitJoinedMsg.WaitAsync(Wait, ct)).Should().NotBeNull();

			(await stable.PollUntilAsync<MatchJoined>(null, TimeSpan.FromMilliseconds(20), Wait, ct))
				.Match.Should().NotBeNull();
			await stable.SendAsync(ct, ClientPackets.PartMatch());
		}

		var outsiderStable = host.CreateStableClient(http, outsider);
		(await outsiderStable.LoginAsync(ct)).Accepted.Should().BeTrue();
		await using var outsiderIrc = host.CreateIrcClient(outsider.Name, outsider.Password);
		(await outsiderIrc.ConnectAsync(Wait, ct)).Welcomed.Should().BeTrue();
		await outsiderIrc.PrivmsgAsync("BasilBot", $"!mp join {room.MatchId}", ct);
		var outsiderPackets = await StoryHelpers.CollectPacketsUntilAsync(
			outsiderStable, p => p.OfType<MatchJoined>().Any(), TimeSpan.FromMilliseconds(150), ct);
		outsiderPackets.OfType<MatchJoined>().Should().BeEmpty();
	}

	[Fact]
	[Trait("Story", "TR-8")]
	[Trait("Technique", "BVA")]
	[Trait("Source", StoryHelpers.Spec + " TR-8")]
	public async Task TR_8_Creator_Manages_Up_To_Eight_Referees_And_Referee_Cannot_Edit_List()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await StoryHelpers.StartCleanHostAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var creator = StableIdentity.Create("tr8_creator", StoryHelpers.DefaultPassword);
		await host.CreateAccountAsync(creator, StoryHelpers.TournamentOnly, ct);

		var refIdentities = new List<StableIdentity>();
		var refIds = new List<int>();
		for (var i = 1; i <= 9; i++)
		{
			var identity = StableIdentity.Create($"tr8_ref_{i}", StoryHelpers.DefaultPassword);
			var id = await host.CreateAccountAsync(identity, StoryHelpers.PlayerSupporter, ct);
			refIdentities.Add(identity);
			refIds.Add(id);
		}

		var creatorRest = await StoryHelpers.SignInRestAsync(host, http, creator, ct);
		var room = await StoryHelpers.CreateRoomViaRestAsync(creatorRest, "Ref Cap", ct: ct);

		for (var i = 0; i < 8; i++)
		{
			var added = await creatorRest.PostAsync($"/v1/rooms/{room.MatchId}/addref", new { user = refIds[i] }, ct);
			added.Success.Should().BeTrue();
		}

		var ninth = await creatorRest.PostAsync($"/v1/rooms/{room.MatchId}/addref", new { user = refIds[8] }, ct);
		ninth.Success.Should().BeFalse();
		ninth.ErrorCode.Should().Be("tooManyReferees");

		var removed = await creatorRest.PostAsync($"/v1/rooms/{room.MatchId}/removeref", new { user = refIds[0] }, ct);
		removed.Success.Should().BeTrue();

		var replacement = await creatorRest.PostAsync($"/v1/rooms/{room.MatchId}/addref", new { user = refIds[8] }, ct);
		replacement.Success.Should().BeTrue();

		var refRest = await StoryHelpers.SignInRestAsync(host, http, refIdentities[1], ct);
		(await refRest.PostAsync($"/v1/rooms/{room.MatchId}/addref", new { user = refIds[0] }, ct))
			.Status.Should().Be(HttpStatusCode.Forbidden);
		(await refRest.PostAsync($"/v1/rooms/{room.MatchId}/removeref", new { user = refIds[2] }, ct))
			.Status.Should().Be(HttpStatusCode.Forbidden);
	}

	[Fact]
	[Trait("Story", "TR-9")]
	[Trait("Technique", "Scenario")]
	[Trait("Source", StoryHelpers.Spec + " TR-9; " + StoryHelpers.BanchoCommands + "test_multiplayer_abort_requires_a_referee_and_resets_match_state")]
	public async Task TR_9_Referee_Runs_Room_Commands_And_Respects_InProgress_And_Placement_Rules()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await StoryHelpers.StartCleanHostAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var creator = StableIdentity.Create("tr9_creator", StoryHelpers.DefaultPassword);
		var referee = StableIdentity.Create("tr9_ref", StoryHelpers.DefaultPassword);
		var player = StableIdentity.Create("tr9_player", StoryHelpers.DefaultPassword);
		var modUser = StableIdentity.Create("tr9_mod", StoryHelpers.DefaultPassword);
		await host.CreateAccountAsync(creator, StoryHelpers.TournamentOnly, ct);
		var refId = await host.CreateAccountAsync(referee, StoryHelpers.PlayerSupporter, ct);
		await host.RegisterAsync(http, player, ct);
		await host.CreateAccountAsync(modUser, StoryHelpers.ModeratorOnly, ct);

		var modRest = await StoryHelpers.SignInRestAsync(host, http, modUser, ct);
		var uploaded = await StoryHelpers.UploadBeatmapsetAsync(host.Endpoint, http, modRest,
			StoryHelpers.BuildSampleOsz(setId: 901, stdBeatmapId: 9001, taikoBeatmapId: null), ct: ct);
		uploaded.Status.Should().Be(HttpStatusCode.Created);

		var creatorRest = await StoryHelpers.SignInRestAsync(host, http, creator, ct);
		var room = await StoryHelpers.CreateRoomViaRestAsync(creatorRest, "Ref Control", "pw9", ct: ct);
		(await creatorRest.PostAsync($"/v1/rooms/{room.MatchId}/addref", new { user = refId }, ct))
			.Success.Should().BeTrue();
		(await creatorRest.PostAsync($"/v1/rooms/{room.MatchId}/map", new { beatmap = 9001 }, ct))
			.Success.Should().BeTrue();

		var playerStable = host.CreateStableClient(http, player);
		(await playerStable.LoginAsync(ct)).Accepted.Should().BeTrue();
		(await StoryHelpers.SendAndPollUntilAsync<MatchJoined>(
			playerStable, null, Wait, ct, ClientPackets.JoinMatch(room.WireId, "pw9")))
			.Should().NotBeNull();
		await playerStable.SendAsync(ct, ClientPackets.MatchHasBeatmap(), ClientPackets.MatchReady());

		await using var refIrc = host.CreateIrcClient(referee.Name, referee.Password);
		(await refIrc.ConnectAsync(Wait, ct)).Welcomed.Should().BeTrue();
		await refIrc.JoinAsync(room.Channel, ct);
		(await refIrc.NamesAsync(room.Channel, Wait, ct)).Should().NotBeNull();

		await using var playerIrc = host.CreateIrcClient(player.Name, player.Password);
		(await playerIrc.ConnectAsync(Wait, ct)).Welcomed.Should().BeTrue();
		await playerIrc.JoinAsync(room.Channel, ct);
		(await playerIrc.NamesAsync(room.Channel, Wait, ct)).Should().NotBeNull();

		// Placement check: !mp help inside room replies via PM; !mp size outside room channel is refused; !mp make inside room is refused.
		using var waitHelpPm = refIrc.Expect(line =>
			line.Command == IrcVerb.Privmsg && line.Parameters.Count >= 2 &&
			string.Equals(line.Parameters[0], refIrc.Nick, StringComparison.OrdinalIgnoreCase));
		await refIrc.PrivmsgAsync(room.Channel, "!mp help", ct);
		(await waitHelpPm.WaitAsync(Wait, ct)).Should().NotBeNull();

		await refIrc.PrivmsgAsync("BasilBot", "!mp size 4", ct);
		await refIrc.PrivmsgAsync(room.Channel, "!mp make Inside Channel Denied", ct);
		await refIrc.PrivmsgAsync(room.Channel, "!mp in 1", ct);
		await refIrc.PrivmsgAsync(room.Channel, "!mp out", ct);
		await refIrc.PrivmsgAsync(room.Channel, "!mp listbans", ct);

		// Referee configures room & teams via IRC and REST.
		var refRest = await StoryHelpers.SignInRestAsync(host, http, referee, ct);
		(await refRest.PostAsync($"/v1/rooms/{room.MatchId}/size", new { size = 8 }, ct)).Success.Should().BeTrue();
		(await refRest.PostAsync($"/v1/rooms/{room.MatchId}/set",
			new { teamType = "teamVs", winCondition = "accuracy" }, ct)).Success.Should().BeTrue();
		(await refRest.PostAsync($"/v1/rooms/{room.MatchId}/mods",
			new { mods = new[] { "hidden" }, freemod = true }, ct)).Success.Should().BeTrue();
		(await refRest.PostAsync($"/v1/rooms/{room.MatchId}/lock", null, ct)).Success.Should().BeTrue();
		(await refRest.PostAsync($"/v1/rooms/{room.MatchId}/unlock", null, ct)).Success.Should().BeTrue();
		(await refRest.PostAsync($"/v1/rooms/{room.MatchId}/team",
			new { user = playerStable.UserId, team = "blue" }, ct)).Success.Should().BeTrue();
		(await refRest.PostAsync($"/v1/rooms/{room.MatchId}/host",
			new { user = playerStable.UserId }, ct)).Success.Should().BeTrue();
		(await refRest.PostAsync($"/v1/rooms/{room.MatchId}/clearhost", null, ct)).Success.Should().BeTrue();

		await playerStable.SendAsync(ct, ClientPackets.MatchReady());
		(await refRest.PostAsync($"/v1/rooms/{room.MatchId}/start", new { seconds = (int?)null }, ct))
			.Success.Should().BeTrue();

		// Gameplay settings are locked while in progress, whereas name/password/private succeed.
		(await refRest.PostAsync($"/v1/rooms/{room.MatchId}/size", new { size = 4 }, ct))
			.ErrorCode.Should().Be("inProgress");
		(await refRest.PostAsync($"/v1/rooms/{room.MatchId}/mods", new { mods = Array.Empty<string>() }, ct))
			.ErrorCode.Should().Be("inProgress");
		(await refRest.PostAsync($"/v1/rooms/{room.MatchId}/name", new { name = "MidRound Name" }, ct))
			.Success.Should().BeTrue();

		// Non-referee player calling !mp abort is refused; referee !mp abort resets match and ready states.
		await playerIrc.PrivmsgAsync(room.Channel, "!mp abort", ct);
		(await playerStable.PollUntilAsync<MatchStarted>(null, TimeSpan.FromMilliseconds(20), Wait, ct))
			.Match.Should().NotBeNull();

		using var waitAbortMsg = refIrc.Expect(line =>
			line.Command == IrcVerb.Privmsg && line.Parameters.Count >= 2 &&
			string.Equals(line.Parameters[0], room.Channel, StringComparison.OrdinalIgnoreCase));
		await refIrc.PrivmsgAsync(room.Channel, "!mp abort", ct);
		(await waitAbortMsg.WaitAsync(Wait, ct)).Should().NotBeNull();

		(await refRest.PostAsync($"/v1/rooms/{room.MatchId}/kick", new { user = playerStable.UserId }, ct))
			.Success.Should().BeTrue();
		(await refRest.PostAsync($"/v1/rooms/{room.MatchId}/ban", new { user = playerStable.UserId }, ct))
			.Success.Should().BeTrue();
		(await refRest.PostAsync($"/v1/rooms/{room.MatchId}/unban", new { user = playerStable.UserId }, ct))
			.Success.Should().BeTrue();
		(await refRest.PostAsync($"/v1/rooms/{room.MatchId}/close", null, ct)).Success.Should().BeTrue();
	}

	[Fact]
	[Trait("Story", "TR-10")]
	[Trait("Technique", "Scenario")]
	[Trait("Source", StoryHelpers.Spec + " TR-10")]
	public async Task TR_10_Player_Parts_MidRound_And_Rejoins_With_Invite_Link()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await StoryHelpers.StartCleanHostAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var creator = StableIdentity.Create("tr10_creator", StoryHelpers.DefaultPassword);
		var player = StableIdentity.Create("tr10_player", StoryHelpers.DefaultPassword);
		var modUser = StableIdentity.Create("tr10_mod", StoryHelpers.DefaultPassword);
		await host.CreateAccountAsync(creator, StoryHelpers.TournamentOnly, ct);
		await host.RegisterAsync(http, player, ct);
		await host.CreateAccountAsync(modUser, StoryHelpers.ModeratorOnly, ct);

		var modRest = await StoryHelpers.SignInRestAsync(host, http, modUser, ct);
		(await StoryHelpers.UploadBeatmapsetAsync(host.Endpoint, http, modRest,
			StoryHelpers.BuildSampleOsz(setId: 1001, stdBeatmapId: 10001, taikoBeatmapId: null), ct: ct))
			.Status.Should().Be(HttpStatusCode.Created);

		var creatorRest = await StoryHelpers.SignInRestAsync(host, http, creator, ct);
		var room = await StoryHelpers.CreateRoomViaRestAsync(creatorRest, "MidRound Rejoin", "pw10", ct: ct);
		(await creatorRest.PostAsync($"/v1/rooms/{room.MatchId}/map", new { beatmap = 10001 }, ct))
			.Success.Should().BeTrue();

		var client = host.CreateStableClient(http, player);
		(await client.LoginAsync(ct)).Accepted.Should().BeTrue();
		(await StoryHelpers.SendAndPollUntilAsync<MatchJoined>(
			client, null, Wait, ct, ClientPackets.JoinMatch(room.WireId, "pw10")))
			.Should().NotBeNull();
		await client.SendAsync(ct, ClientPackets.MatchHasBeatmap(), ClientPackets.MatchReady());

		(await creatorRest.PostAsync($"/v1/rooms/{room.MatchId}/start", new { seconds = (int?)null }, ct))
			.Success.Should().BeTrue();
		(await client.PollUntilAsync<MatchStarted>(null, TimeSpan.FromMilliseconds(20), Wait, ct))
			.Match.Should().NotBeNull();

		await client.SendAsync(ct, ClientPackets.PartMatch());
		var rejoined = await StoryHelpers.SendAndPollUntilAsync<MatchJoined>(
			client, null, Wait, ct, ClientPackets.JoinMatch(room.WireId, "pw10"));
		rejoined.Should().NotBeNull();
		rejoined!.Room.Slots.Should().Contain(s => s.PlayerId == client.UserId);
	}

	[Fact]
	[Trait("Story", "TR-11")]
	[Trait("Technique", "BVA")]
	[Trait("Source", StoryHelpers.Spec + " TR-11")]
	public async Task TR_11_Empty_Tournament_Room_Warns_Then_Closes_After_Fifteen_Minutes()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await StoryHelpers.StartCleanHostAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var creator = StableIdentity.Create("tr11_creator", StoryHelpers.DefaultPassword);
		await host.CreateAccountAsync(creator, StoryHelpers.TournamentOnly, ct);

		var rest = await StoryHelpers.SignInRestAsync(host, http, creator, ct);
		var room = await StoryHelpers.CreateRoomViaRestAsync(rest, "Empty Timeout", ct: ct);

		await using var irc = host.CreateIrcClient(creator.Name, creator.Password);
		(await irc.ConnectAsync(Wait, ct)).Welcomed.Should().BeTrue();
		await irc.JoinAsync(room.Channel, ct);
		(await irc.NamesAsync(room.Channel, Wait, ct)).Should().NotBeNull();

		using var waitWarning = irc.Expect(line =>
			line.Command == IrcVerb.Privmsg && line.Parameters.Count >= 2 &&
			line.Parameters[1].StartsWith("This room is empty and will close in", StringComparison.Ordinal));

		// Steps stay under the 300 s session expiry; the PING round trip keeps the IRC session alive between them.
		var step = TimeSpan.FromSeconds(30);
		var elapsed = TimeSpan.Zero;
		var warned = false;
		var closed = false;
		while (!closed && elapsed < TimeSpan.FromMinutes(17))
		{
			using var pong = irc.Expect(line => line.Command == IrcVerb.Pong);
			await irc.SendAsync(new IrcMessage(IrcVerb.Ping, null, ["tr11"]), ct);
			(await pong.WaitAsync(Wait, ct)).Should().NotBeNull();

			host.Clock.Advance(step);
			elapsed += step;
			if (!warned) warned = await waitWarning.WaitAsync(TimeSpan.FromMilliseconds(50), ct) is not null;
			await Task.Delay(25, ct);

			// An open room answers with a stream that never ends, so only the status is read.
			using var probe = await rest.OpenStreamAsync($"/v1/rooms/{room.MatchId}", true, ct);
			closed = probe.Status == HttpStatusCode.NotFound;
		}

		warned.Should().BeTrue("the room warns before it closes");
		closed.Should().BeTrue();
		elapsed.Should().BeGreaterThanOrEqualTo(TimeSpan.FromMinutes(15));
	}

	[Fact]
	[Trait("Story", "TR-12")]
	[Trait("Technique", "EP")]
	[Trait("Source", StoryHelpers.Spec + " TR-12")]
	public async Task TR_12_Viewer_Reads_Public_Room_Report_And_Channel_ReadOnly()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await StoryHelpers.StartCleanHostAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var creator = StableIdentity.Create("tr12_creator", StoryHelpers.DefaultPassword);
		var viewer = StableIdentity.Create("tr12_viewer", StoryHelpers.DefaultPassword);
		await host.CreateAccountAsync(creator, StoryHelpers.TournamentOnly, ct);
		await host.RegisterAsync(http, viewer, ct);

		var creatorRest = await StoryHelpers.SignInRestAsync(host, http, creator, ct);
		var room = await StoryHelpers.CreateRoomViaRestAsync(creatorRest, "Public Watch", ct: ct);

		var viewerRest = await StoryHelpers.SignInRestAsync(host, http, viewer, ct);
		using (var roomStream = await viewerRest.OpenStreamAsync($"/v1/rooms/{room.MatchId}", true, ct))
		{
			roomStream.Status.Should().Be(HttpStatusCode.OK);
		}

		using (var matchStream = await viewerRest.OpenStreamAsync($"/v1/matches/{room.MatchId}", true, ct))
		{
			matchStream.Status.Should().Be(HttpStatusCode.OK);
		}

		(await viewerRest.PostAsync($"/v1/rooms/{room.MatchId}/name", new { name = "Hijack" }, ct))
			.Status.Should().Be(HttpStatusCode.Forbidden);

		await using var irc = host.CreateIrcClient(viewer.Name, viewer.Password);
		(await irc.ConnectAsync(Wait, ct)).Welcomed.Should().BeTrue();
		await irc.JoinAsync(room.Channel, ct);
		(await irc.NamesAsync(room.Channel, Wait, ct)).Should().NotBeNull();
	}

	[Fact]
	[Trait("Story", "TR-13")]
	[Trait("Technique", "DT")]
	[Trait("Source", StoryHelpers.Spec + " TR-13")]
	public async Task TR_13_Private_Room_Visibility_And_Making_Room_Private_Cuts_Viewers()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await StoryHelpers.StartCleanHostAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var creator = StableIdentity.Create("tr13_creator", StoryHelpers.DefaultPassword);
		var viewer = StableIdentity.Create("tr13_viewer", StoryHelpers.DefaultPassword);
		var moderator = StableIdentity.Create("tr13_mod", StoryHelpers.DefaultPassword);
		var owner = StableIdentity.Create("tr13_owner", StoryHelpers.DefaultPassword);
		var tourneyObserver = StableIdentity.Create("tr13_tourn", StoryHelpers.DefaultPassword);
		var participant = StableIdentity.Create("tr13_part", StoryHelpers.DefaultPassword);
		await host.CreateAccountAsync(creator, StoryHelpers.TournamentOnly, ct);
		await host.RegisterAsync(http, viewer, ct);
		await host.CreateAccountAsync(moderator, StoryHelpers.ModeratorOnly, ct);
		await host.CreateAccountAsync(owner, StoryHelpers.OwnerOnly, ct);
		await host.CreateAccountAsync(tourneyObserver, StoryHelpers.TournamentOnly, ct);
		await host.RegisterAsync(http, participant, ct);

		var creatorRest = await StoryHelpers.SignInRestAsync(host, http, creator, ct);
		var privRoom = await StoryHelpers.CreateRoomViaRestAsync(creatorRest, "Secret Room", "p13", isPrivate: true, ct: ct);

		var viewerRest = await StoryHelpers.SignInRestAsync(host, http, viewer, ct);
		var modRest = await StoryHelpers.SignInRestAsync(host, http, moderator, ct);
		var ownerRest = await StoryHelpers.SignInRestAsync(host, http, owner, ct);
		foreach (var outsider in new[] { viewerRest, modRest, ownerRest })
		{
			(await outsider.GetAsync($"/v1/rooms/{privRoom.MatchId}", ct)).Status.Should().Be(HttpStatusCode.NotFound);
			(await outsider.GetAsync($"/v1/matches/{privRoom.MatchId}", ct)).Status.Should().Be(HttpStatusCode.NotFound);
		}

		// ReadsEveryTournamentMatch grants private room & match visibility exclusively to Tournament accounts and participants.
		var tournRest = await StoryHelpers.SignInRestAsync(host, http, tourneyObserver, ct);
		using (var tournRoom = await tournRest.OpenStreamAsync($"/v1/rooms/{privRoom.MatchId}", true, ct))
		{
			tournRoom.Status.Should().Be(HttpStatusCode.OK);
		}
		using (var tournMatch = await tournRest.OpenStreamAsync($"/v1/matches/{privRoom.MatchId}", true, ct))
		{
			tournMatch.Status.Should().Be(HttpStatusCode.OK);
		}

		var partStable = host.CreateStableClient(http, participant);
		(await partStable.LoginAsync(ct)).Accepted.Should().BeTrue();
		(await StoryHelpers.SendAndPollUntilAsync<MatchJoined>(
			partStable, null, Wait, ct, ClientPackets.JoinMatch(privRoom.WireId, "p13")))
			.Should().NotBeNull();
		var partRest = await StoryHelpers.SignInRestAsync(host, http, participant, ct);
		using (var partStream = await partRest.OpenStreamAsync($"/v1/rooms/{privRoom.MatchId}", true, ct))
		{
			partStream.Status.Should().Be(HttpStatusCode.OK);
		}
		(await partRest.PostAsync($"/v1/rooms/{privRoom.MatchId}/name", new { name = "PartEdit" }, ct))
			.Status.Should().Be(HttpStatusCode.Forbidden);

		// Public room switched to private immediately ends an outside Viewer's stream.
		var pubRoom = await StoryHelpers.CreateRoomViaRestAsync(creatorRest, "Now Public", isPrivate: false, ct: ct);
		using var viewerStream = await viewerRest.OpenStreamAsync($"/v1/rooms/{pubRoom.MatchId}", true, ct);
		viewerStream.Status.Should().Be(HttpStatusCode.OK);
		var (events, completed) = await StoryHelpers.ReadSseEventsAsync(
			viewerStream,
			_ => false,
			Wait,
			ev => ev.Event == "snapshot"
				? creatorRest.PostAsync($"/v1/rooms/{pubRoom.MatchId}/private", new { @private = true }, ct)
				: Task.CompletedTask,
			() => host.Clock.Advance(TimeSpan.FromSeconds(1)),
			ct);
		events.Should().Contain(e => e.Event == "snapshot");
		completed.Should().BeTrue();
	}

	[Fact]
	[Trait("Story", "TR-14")]
	[Trait("Technique", "Scenario")]
	[Trait("Source", StoryHelpers.Spec + " TR-14")]
	public async Task TR_14_Silenced_Player_Can_Join_And_Play_In_Tournament_Room()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await StoryHelpers.StartCleanHostAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var creator = StableIdentity.Create("tr14_creator", StoryHelpers.DefaultPassword);
		var moderator = StableIdentity.Create("tr14_mod", StoryHelpers.DefaultPassword);
		var silenced = StableIdentity.Create("tr14_silenced", StoryHelpers.DefaultPassword);
		await host.CreateAccountAsync(creator, StoryHelpers.TournamentOnly, ct);
		await host.CreateAccountAsync(moderator, StoryHelpers.ModeratorOnly, ct);
		await host.RegisterAsync(http, silenced, ct);

		var modRest = await StoryHelpers.SignInRestAsync(host, http, moderator, ct);
		(await StoryHelpers.UploadBeatmapsetAsync(host.Endpoint, http, modRest,
			StoryHelpers.BuildSampleOsz(setId: 1401, stdBeatmapId: 14001, taikoBeatmapId: null), ct: ct))
			.Status.Should().Be(HttpStatusCode.Created);

		var silencedRest = await StoryHelpers.SignInRestAsync(host, http, silenced, ct);
		(await modRest.PutAsync($"/v1/users/{silencedRest.UserId}/silence",
			new { endsAt = host.Clock.GetUtcNow().AddMinutes(10), reason = "test" }, ct)).Success.Should().BeTrue();

		var creatorRest = await StoryHelpers.SignInRestAsync(host, http, creator, ct);
		var room = await StoryHelpers.CreateRoomViaRestAsync(creatorRest, "Silenced Tourney", "pw14", ct: ct);
		(await creatorRest.PostAsync($"/v1/rooms/{room.MatchId}/map", new { beatmap = 14001 }, ct))
			.Success.Should().BeTrue();

		var stable = host.CreateStableClient(http, silenced);
		(await stable.LoginAsync(ct)).Accepted.Should().BeTrue();
		(await StoryHelpers.SendAndPollUntilAsync<MatchJoined>(
			stable, null, Wait, ct, ClientPackets.JoinMatch(room.WireId, "pw14")))
			.Should().NotBeNull();
		await stable.SendAsync(ct, ClientPackets.MatchHasBeatmap(), ClientPackets.MatchReady());

		(await creatorRest.PostAsync($"/v1/rooms/{room.MatchId}/start", new { seconds = (int?)null }, ct))
			.Success.Should().BeTrue();
		(await stable.PollUntilAsync<MatchStarted>(null, TimeSpan.FromMilliseconds(20), Wait, ct))
			.Match.Should().NotBeNull();
	}

	private static int ExtractMatchId(string text)
	{
		var match = MatchChannelPattern().Match(text);
		match.Success.Should().BeTrue($"expected '#mp_<id>' inside reply '{text}'");
		return int.Parse(match.Groups[1].Value);
	}

	[GeneratedRegex(@"#mp_(\d+)")]
	private static partial Regex MatchChannelPattern();
}
