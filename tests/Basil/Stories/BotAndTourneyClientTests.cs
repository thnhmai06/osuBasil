using System.Net;
using Basil.Protocol.Irc;
using Basil.Tests.Shared.Clients.Stable;
using Basil.Tests.Support;

namespace Basil.Tests.Stories;

[Collection(BasilCollection.Name)]
public sealed class BotAndTourneyClientTests(PostgresServer server)
{
	private static readonly TimeSpan Wait = TimeSpan.FromSeconds(5);

	[Fact]
	[Trait("Story", "BOT-1")]
	[Trait("Technique", "Scenario")]
	[Trait("Source", StoryHelpers.Spec + " BOT-1")]
	public async Task BOT_1_SignedIn_Users_Run_Help_Roll_Where_And_Faq_Over_Osu_And_Irc()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await StoryHelpers.StartCleanHostAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var modUser = StableIdentity.Create("bot1_mod", StoryHelpers.DefaultPassword);
		var player = StableIdentity.Create("bot1_player", StoryHelpers.DefaultPassword);
		await host.CreateAccountAsync(modUser, StoryHelpers.ModeratorOnly, ct);
		await host.RegisterAsync(http, player, ct);

		var modRest = await StoryHelpers.SignInRestAsync(host, http, modUser, ct);
		(await modRest.PutAsync("/v1/faqs/rules", new { text = "Play fair." }, ct)).Success.Should().BeTrue();

		var stable = host.CreateStableClient(http, player);
		(await stable.LoginAsync(ct)).Accepted.Should().BeTrue();

		await stable.SendAsync(ct,
			ClientPackets.SendPrivateMessage("BasilBot", "!help"),
			ClientPackets.SendPrivateMessage("BasilBot", "!roll 100"),
			ClientPackets.SendPrivateMessage("BasilBot", $"!where {player.Name}"),
			ClientPackets.SendPrivateMessage("BasilBot", "!faq rules"));
		var osuReplies = await StoryHelpers.CollectPacketsUntilAsync(
			stable,
			p => p.OfType<MessageReceived>().Count(m => m.Message.Sender == "BasilBot") >= 4,
			Wait, ct);
		osuReplies.OfType<MessageReceived>().Count(m => m.Message.Sender == "BasilBot")
			.Should().BeGreaterThanOrEqualTo(4);

		await using var irc = host.CreateIrcClient(player.Name, player.Password);
		(await irc.ConnectAsync(Wait, ct)).Welcomed.Should().BeTrue();
		await irc.JoinAsync("#osu", ct);
		(await irc.NamesAsync("#osu", Wait, ct)).Should().NotBeNull();

		using var waitRoll = irc.Expect(line =>
			line.Command == IrcVerb.Privmsg && line.Parameters.Count >= 2 &&
			string.Equals(line.Parameters[0], "#osu", StringComparison.OrdinalIgnoreCase) &&
			line.Prefix is { } prefix && prefix.StartsWith("BasilBot!", StringComparison.OrdinalIgnoreCase));
		await irc.PrivmsgAsync("#osu", "!roll 50", ct);
		(await waitRoll.WaitAsync(Wait, ct)).Should().NotBeNull();
	}

	[Fact]
	[Trait("Story", "BOT-2")]
	[Trait("Technique", "EP")]
	[Trait("Source", StoryHelpers.Spec + " BOT-2")]
	public async Task BOT_2_Moderator_Manages_Faq_And_Channels_While_Player_Is_Refused()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await StoryHelpers.StartCleanHostAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var moderator = StableIdentity.Create("bot2_mod", StoryHelpers.DefaultPassword);
		var player = StableIdentity.Create("bot2_player", StoryHelpers.DefaultPassword);
		await host.CreateAccountAsync(moderator, StoryHelpers.ModeratorOnly, ct);
		await host.RegisterAsync(http, player, ct);

		var modRest = await StoryHelpers.SignInRestAsync(host, http, moderator, ct);
		var playerRest = await StoryHelpers.SignInRestAsync(host, http, player, ct);

		(await modRest.PutAsync("/v1/faqs/guide", new { text = "Use links." }, ct)).Success.Should().BeTrue();
		(await playerRest.PutAsync("/v1/faqs/hack", new { text = "Denied" }, ct))
			.Status.Should().Be(HttpStatusCode.Forbidden);

		await using var modIrc = host.CreateIrcClient(moderator.Name, moderator.Password);
		(await modIrc.ConnectAsync(Wait, ct)).Welcomed.Should().BeTrue();
		await modIrc.PrivmsgAsync("BasilBot", "!channel create #tourney topic=TourneyChat", ct);
		await modIrc.PrivmsgAsync("BasilBot", "!channel list", ct);

		var listed = false;
		for (var i = 0; i < 20; i++)
		{
			var channels = await modRest.GetAsync("/v1/channels", ct);
			if (channels.Raw.Contains("#tourney", StringComparison.Ordinal))
			{
				listed = true;
				break;
			}

			await Task.Delay(25, ct);
		}

		listed.Should().BeTrue();

		await modIrc.PrivmsgAsync("BasilBot", "!channel delete #tourney", ct);
		var deleted = false;
		for (var i = 0; i < 20; i++)
		{
			var channels = await modRest.GetAsync("/v1/channels", ct);
			if (!channels.Raw.Contains("#tourney", StringComparison.Ordinal))
			{
				deleted = true;
				break;
			}

			await Task.Delay(25, ct);
		}

		deleted.Should().BeTrue();
		(await modRest.DeleteAsync("/v1/faqs/guide", null, ct)).Success.Should().BeTrue();
	}

	[Fact]
	[Trait("Story", "BOT-3")]
	[Trait("Technique", "DT")]
	[Trait("Source", StoryHelpers.Spec + " BOT-3")]
	public async Task BOT_3_Moderator_Silences_And_Unsilences_Player_Via_Bot_Not_Staff()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await StoryHelpers.StartCleanHostAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var moderator = StableIdentity.Create("bot3_mod", StoryHelpers.DefaultPassword);
		var target = StableIdentity.Create("bot3_target", StoryHelpers.DefaultPassword);
		var staff = StableIdentity.Create("bot3_staff", StoryHelpers.DefaultPassword);
		await host.CreateAccountAsync(moderator, StoryHelpers.ModeratorOnly, ct);
		await host.RegisterAsync(http, target, ct);
		await host.CreateAccountAsync(staff, StoryHelpers.TournamentOnly, ct);

		var modRest = await StoryHelpers.SignInRestAsync(host, http, moderator, ct);
		var targetRest = await StoryHelpers.SignInRestAsync(host, http, target, ct);

		await using var modIrc = host.CreateIrcClient(moderator.Name, moderator.Password);
		(await modIrc.ConnectAsync(Wait, ct)).Welcomed.Should().BeTrue();

		using var waitSilenced = modIrc.Expect(line => line.Command == IrcVerb.Privmsg && line.Parameters.Count >= 2);
		await modIrc.PrivmsgAsync("BasilBot", $"!silence {target.Name} 10m spam", ct);
		(await waitSilenced.WaitAsync(Wait, ct)).Should().NotBeNull();

		var profileAfterSilence = await targetRest.GetAsync($"/v1/users/{targetRest.UserId}", ct);
		profileAfterSilence.Data.GetProperty("silencedUntil").ValueKind.Should().NotBe(System.Text.Json.JsonValueKind.Null);

		using var waitUnsilenced = modIrc.Expect(line => line.Command == IrcVerb.Privmsg && line.Parameters.Count >= 2);
		await modIrc.PrivmsgAsync("BasilBot", $"!unsilence {target.Name}", ct);
		(await waitUnsilenced.WaitAsync(Wait, ct)).Should().NotBeNull();

		var profileAfterUnsilence = await targetRest.GetAsync($"/v1/users/{targetRest.UserId}", ct);
		profileAfterUnsilence.Data.GetProperty("silencedUntil").ValueKind.Should().Be(System.Text.Json.JsonValueKind.Null);

		await modIrc.PrivmsgAsync("BasilBot", $"!silence {staff.Name} 10m unauthorized", ct);
		var staffRest = await StoryHelpers.SignInRestAsync(host, http, staff, ct);
		var staffProfile = await staffRest.GetAsync($"/v1/users/{staffRest.UserId}", ct);
		staffProfile.Data.GetProperty("silencedUntil").ValueKind.Should().Be(System.Text.Json.JsonValueKind.Null);
		_ = modRest;
	}

	[Fact]
	[Trait("Story", "BOT-4")]
	[Trait("Technique", "EP")]
	[Trait("Source", StoryHelpers.Spec + " BOT-4; " + StoryHelpers.BanchoCommands + "test_command_dispatch_requires_the_commands_privilege")]
	public async Task BOT_4_Bot_Commands_Execute_With_Typist_Privileges_Not_BasilBot()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await StoryHelpers.StartCleanHostAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var plain = StableIdentity.Create("bot4_plain", StoryHelpers.DefaultPassword);
		var victim = StableIdentity.Create("bot4_victim", StoryHelpers.DefaultPassword);
		await host.RegisterAsync(http, plain, ct);
		await host.RegisterAsync(http, victim, ct);

		var plainRest = await StoryHelpers.SignInRestAsync(host, http, plain, ct);
		var victimRest = await StoryHelpers.SignInRestAsync(host, http, victim, ct);

		await using var irc = host.CreateIrcClient(plain.Name, plain.Password);
		(await irc.ConnectAsync(Wait, ct)).Welcomed.Should().BeTrue();
		await irc.PrivmsgAsync("BasilBot", $"!silence {victim.Name} 10m no privs", ct);
		await irc.PrivmsgAsync("BasilBot", "!channel create #illegal No permission", ct);
		await irc.PrivmsgAsync("BasilBot", "!mp make Unauthorized Room", ct);

		// Give the command handler loop a brief window before verifying zero side effects.
		await Task.Delay(100, ct);
		(await victimRest.GetAsync($"/v1/users/{victimRest.UserId}", ct))
			.Data.GetProperty("silencedUntil").ValueKind.Should().Be(System.Text.Json.JsonValueKind.Null);
		(await plainRest.GetAsync("/v1/channels", ct)).Raw.Should().NotContain("#illegal");
		(await plainRest.GetAsync("/v1/rooms", ct)).Data.GetArrayLength().Should().Be(0);
	}

	[Fact]
	[Trait("Story", "TC-1")]
	[Trait("Technique", "EP")]
	[Trait("Source", StoryHelpers.Spec + " TC-1")]
	public async Task TC_1_Tourney_Client_Watches_Public_And_Private_Tournament_Rooms_Without_Password()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await StoryHelpers.StartCleanHostAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var creator = StableIdentity.Create("tc1_creator", StoryHelpers.DefaultPassword);
		var watcher = StableIdentity.Create("tc1_watcher", StoryHelpers.DefaultPassword, tourney: true);
		await host.CreateAccountAsync(creator, StoryHelpers.TournamentOnly, ct);
		await host.CreateAccountAsync(watcher, StoryHelpers.TournamentOnly, ct);

		var creatorRest = await StoryHelpers.SignInRestAsync(host, http, creator, ct);
		var publicRoom = await StoryHelpers.CreateRoomViaRestAsync(creatorRest, "TC Public", "p1", false, ct);
		var privateRoom = await StoryHelpers.CreateRoomViaRestAsync(creatorRest, "TC Private", "p2", true, ct);

		var tourney = host.CreateStableClient(http, watcher);
		(await tourney.LoginAsync(ct)).Accepted.Should().BeTrue();

		var received = await StoryHelpers.SendAndCollectUntilAsync(
			tourney,
			p => p.OfType<RoomUpdated>().Any(u => u.Room.Id == publicRoom.WireId) &&
			     p.OfType<RoomUpdated>().Any(u => u.Room.Id == privateRoom.WireId) &&
			     p.OfType<ChannelJoined>().Count(c => c.Name == "#multiplayer") >= 2,
			Wait, ct,
			ClientPackets.TournamentMatchInfoRequest(publicRoom.WireId),
			ClientPackets.TournamentJoinMatchChannel(publicRoom.WireId),
			ClientPackets.TournamentMatchInfoRequest(privateRoom.WireId),
			ClientPackets.TournamentJoinMatchChannel(privateRoom.WireId));

		received.OfType<RoomUpdated>().Should().Contain(u => u.Room.Id == publicRoom.WireId);
		received.OfType<RoomUpdated>().Should().Contain(u => u.Room.Id == privateRoom.WireId);
		received.OfType<ChannelJoined>().Count(c => c.Name == "#multiplayer").Should().BeGreaterThanOrEqualTo(2);
	}

	[Fact]
	[Trait("Story", "TC-2")]
	[Trait("Technique", "EP")]
	[Trait("Source", StoryHelpers.Spec + " TC-2")]
	public async Task TC_2_Tourney_Client_Does_Not_See_Normal_Room()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await StoryHelpers.StartCleanHostAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var hostPlayer = StableIdentity.Create("tc2_host", StoryHelpers.DefaultPassword);
		var watcher = StableIdentity.Create("tc2_watcher", StoryHelpers.DefaultPassword, tourney: true);
		await host.RegisterAsync(http, hostPlayer, ct);
		await host.CreateAccountAsync(watcher, StoryHelpers.TournamentOnly, ct);

		var player = host.CreateStableClient(http, hostPlayer);
		(await player.LoginAsync(ct)).Accepted.Should().BeTrue();
		var normalJoined = await StoryHelpers.SendAndPollUntilAsync<MatchJoined>(
			player, null, Wait, ct, ClientPackets.CreateMatch(StoryHelpers.NewNormalRoomPacket("Normal Lobby")));
		normalJoined.Should().NotBeNull();
		var normalWireId = normalJoined!.Room.Id;

		var tourney = host.CreateStableClient(http, watcher);
		(await tourney.LoginAsync(ct)).Accepted.Should().BeTrue();
		var collected = await StoryHelpers.SendAndCollectUntilAsync(
			tourney, _ => false, TimeSpan.FromMilliseconds(150), ct,
			ClientPackets.TournamentMatchInfoRequest(normalWireId),
			ClientPackets.TournamentJoinMatchChannel(normalWireId));
		collected.OfType<RoomUpdated>().Should().NotContain(u => u.Room.Id == normalWireId);
		collected.OfType<ChannelJoined>().Should().NotContain(c => c.Name == "#multiplayer");
	}

	[Fact]
	[Trait("Story", "TC-3")]
	[Trait("Technique", "Scenario")]
	[Trait("Source", StoryHelpers.Spec + " TC-3")]
	public async Task TC_3_Tourney_Client_Reads_And_Writes_Tournament_Room_Channel()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await StoryHelpers.StartCleanHostAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var creator = StableIdentity.Create("tc3_creator", StoryHelpers.DefaultPassword);
		var player = StableIdentity.Create("tc3_player", StoryHelpers.DefaultPassword);
		var watcher = StableIdentity.Create("tc3_watcher", StoryHelpers.DefaultPassword, tourney: true);
		await host.CreateAccountAsync(creator, StoryHelpers.TournamentOnly, ct);
		await host.RegisterAsync(http, player, ct);
		await host.CreateAccountAsync(watcher, StoryHelpers.TournamentOnly, ct);

		var creatorRest = await StoryHelpers.SignInRestAsync(host, http, creator, ct);
		var room = await StoryHelpers.CreateRoomViaRestAsync(creatorRest, "TC Chat", "tc3pw", ct: ct);

		var playerClient = host.CreateStableClient(http, player);
		(await playerClient.LoginAsync(ct)).Accepted.Should().BeTrue();
		(await StoryHelpers.SendAndPollUntilAsync<MatchJoined>(
			playerClient, null, Wait, ct, ClientPackets.JoinMatch(room.WireId, "tc3pw")))
			.Should().NotBeNull();

		var tourney = host.CreateStableClient(http, watcher);
		(await tourney.LoginAsync(ct)).Accepted.Should().BeTrue();
		(await StoryHelpers.SendAndPollUntilAsync<ChannelJoined>(
			tourney, c => c.Name == "#multiplayer", Wait, ct, ClientPackets.TournamentJoinMatchChannel(room.WireId)))
			.Should().NotBeNull();

		await playerClient.SendAsync(ct, ClientPackets.SendPublicMessage("#multiplayer", "hello tourney"));
		var toTourney = await tourney.PollUntilAsync<MessageReceived>(
			m => m.Message.Recipient == "#multiplayer" && m.Message.Text == "hello tourney",
			TimeSpan.FromMilliseconds(20), Wait, ct);
		toTourney.Match.Should().NotBeNull();

		await tourney.SendAsync(ct, ClientPackets.SendPublicMessage(room.Channel, "hello from tourney"));
		var toPlayer = await playerClient.PollUntilAsync<MessageReceived>(
			m => m.Message.Recipient == "#multiplayer" && m.Message.Text == "hello from tourney",
			TimeSpan.FromMilliseconds(20), Wait, ct);
		toPlayer.Match.Should().NotBeNull();
	}
}
