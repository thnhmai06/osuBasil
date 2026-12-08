using System.Drawing;
using System.Net;
using Basil.Domain.Scores;
using Basil.Domain.Spectating;
using Basil.Tests.Shared.Clients.Rest;
using Basil.Tests.Shared.Clients.Stable;
using Basil.Tests.Support;

namespace Basil.Tests.Stories;

[Collection(BasilCollection.Name)]
public sealed class SpectateTests(PostgresServer server)
{
	private static readonly TimeSpan Wait = TimeSpan.FromSeconds(5);

	[Fact]
	[Trait("Story", "SPEC-1")]
	[Trait("Technique", "Scenario")]
	[Trait("Source", StoryHelpers.Spec + " SPEC-1")]
	public async Task SPEC_1_SignedIn_User_Spectates_Player_Even_In_Private_Room()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await StoryHelpers.StartCleanHostAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var creator = StableIdentity.Create("spec1_creator", StoryHelpers.DefaultPassword);
		var hostPlayer = StableIdentity.Create("spec1_target", StoryHelpers.DefaultPassword);
		var watcher = StableIdentity.Create("spec1_watcher", StoryHelpers.DefaultPassword);
		await host.CreateAccountAsync(creator, StoryHelpers.TournamentOnly, ct);
		await host.RegisterAsync(http, hostPlayer, ct);
		await host.RegisterAsync(http, watcher, ct);

		var creatorRest = await StoryHelpers.SignInRestAsync(host, http, creator, ct);
		var privRoom = await StoryHelpers.CreateRoomViaRestAsync(creatorRest, "Private Spec", "p1", true, ct);

		var targetClient = host.CreateStableClient(http, hostPlayer);
		var watcherClient = host.CreateStableClient(http, watcher);
		(await targetClient.LoginAsync(ct)).Accepted.Should().BeTrue();
		(await watcherClient.LoginAsync(ct)).Accepted.Should().BeTrue();
		(await StoryHelpers.SendAndPollUntilAsync<MatchJoined>(
			targetClient, null, Wait, ct, ClientPackets.JoinMatch(privRoom.WireId, "p1")))
			.Should().NotBeNull();

		await watcherClient.SendAsync(ct, ClientPackets.StartSpectating(targetClient.UserId));
		var joined = await targetClient.PollUntilAsync<SpectatorJoined>(
			p => p.UserId == watcherClient.UserId, TimeSpan.FromMilliseconds(20), Wait, ct);
		joined.Match.Should().NotBeNull();

		var watcherRest = await StoryHelpers.SignInRestAsync(host, http, watcher, ct);
		using var stream = await watcherRest.OpenStreamAsync($"/v1/users/{targetClient.UserId}/spectate", true, ct);
		stream.Status.Should().Be(HttpStatusCode.OK);
		var (events, _) = await StoryHelpers.ReadSseEventsAsync(
			stream, evs => evs.Count >= 1, Wait, ct: ct);
		events.Should().ContainSingle(e => e.Event == "snapshot");
	}

	[Fact]
	[Trait("Story", "SPEC-2")]
	[Trait("Technique", "Scenario")]
	[Trait("Source", StoryHelpers.Spec + " SPEC-2")]
	public async Task SPEC_2_Client_Switch_Moves_Client_Spectator_Without_Touching_Api_Stream()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await StoryHelpers.StartCleanHostAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var targetX = StableIdentity.Create("spec2_x", StoryHelpers.DefaultPassword);
		var targetY = StableIdentity.Create("spec2_y", StoryHelpers.DefaultPassword);
		var targetZ = StableIdentity.Create("spec2_z", StoryHelpers.DefaultPassword);
		var watcher = StableIdentity.Create("spec2_w", StoryHelpers.DefaultPassword);
		await host.RegisterAsync(http, targetX, ct);
		await host.RegisterAsync(http, targetY, ct);
		await host.RegisterAsync(http, targetZ, ct);
		await host.RegisterAsync(http, watcher, ct);

		var clientX = host.CreateStableClient(http, targetX);
		var clientY = host.CreateStableClient(http, targetY);
		var clientZ = host.CreateStableClient(http, targetZ);
		var clientW = host.CreateStableClient(http, watcher);
		(await clientX.LoginAsync(ct)).Accepted.Should().BeTrue();
		(await clientY.LoginAsync(ct)).Accepted.Should().BeTrue();
		(await clientZ.LoginAsync(ct)).Accepted.Should().BeTrue();
		(await clientW.LoginAsync(ct)).Accepted.Should().BeTrue();

		await clientW.SendAsync(ct, ClientPackets.StartSpectating(clientX.UserId));
		(await clientX.PollUntilAsync<SpectatorJoined>(
			p => p.UserId == clientW.UserId, TimeSpan.FromMilliseconds(20), Wait, ct)).Match.Should().NotBeNull();

		var watcherRest = await StoryHelpers.SignInRestAsync(host, http, watcher, ct);
		using var yStream = await watcherRest.OpenStreamAsync($"/v1/users/{clientY.UserId}/spectate", true, ct);
		yStream.Status.Should().Be(HttpStatusCode.OK);
		var (yEvents, _) = await StoryHelpers.ReadSseEventsAsync(
			yStream,
			evs => evs.Any(e => e.Event == "replay"),
			Wait,
			async ev =>
			{
				if (ev.Event != "snapshot") return;

				await clientW.SendAsync(ct, ClientPackets.StartSpectating(clientZ.UserId));
				(await clientX.PollUntilAsync<SpectatorLeft>(
					p => p.UserId == clientW.UserId, TimeSpan.FromMilliseconds(20), Wait, ct)).Match.Should().NotBeNull();
				(await clientZ.PollUntilAsync<SpectatorJoined>(
					p => p.UserId == clientW.UserId, TimeSpan.FromMilliseconds(20), Wait, ct)).Match.Should().NotBeNull();

				await clientY.SendAsync(ct, ClientPackets.SpectateFrames(SampleBundle(SpectatorAction.Standard, 1)));
			},
			() => host.Clock.Advance(TimeSpan.FromSeconds(1)),
			ct);
		yEvents.Should().Contain(e => e.Event == "replay");
	}

	[Fact]
	[Trait("Story", "SPEC-3")]
	[Trait("Technique", "EP")]
	[Trait("Source", StoryHelpers.Spec + " SPEC-3")]
	public async Task SPEC_3_Tournament_Opens_Multiple_Concurrent_Spectate_Streams()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await StoryHelpers.StartCleanHostAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var tourney = StableIdentity.Create("spec3_tourn", StoryHelpers.DefaultPassword);
		await host.CreateAccountAsync(tourney, StoryHelpers.TournamentOnly, ct);

		var targets = new List<StableClient>();
		for (var i = 1; i <= 3; i++)
		{
			var identity = StableIdentity.Create($"spec3_p{i}", StoryHelpers.DefaultPassword);
			await host.RegisterAsync(http, identity, ct);
			var c = host.CreateStableClient(http, identity);
			(await c.LoginAsync(ct)).Accepted.Should().BeTrue();
			targets.Add(c);
		}

		var rest = await StoryHelpers.SignInRestAsync(host, http, tourney, ct);
		var streams = new List<SseStream>();
		try
		{
			foreach (var target in targets)
			{
				var stream = await rest.OpenStreamAsync($"/v1/users/{target.UserId}/spectate", true, ct);
				streams.Add(stream);
				stream.Status.Should().Be(HttpStatusCode.OK);
			}
		}
		finally
		{
			foreach (var stream in streams) stream.Dispose();
		}
	}

	[Fact]
	[Trait("Story", "SPEC-4")]
	[Trait("Technique", "EP")]
	[Trait("Source", StoryHelpers.Spec + " SPEC-4")]
	public async Task SPEC_4_Spectate_Stream_For_Offline_Player_Is_Refused()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await StoryHelpers.StartCleanHostAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var viewer = StableIdentity.Create("spec4_viewer", StoryHelpers.DefaultPassword);
		var offline = StableIdentity.Create("spec4_offline", StoryHelpers.DefaultPassword);
		await host.RegisterAsync(http, viewer, ct);
		await host.RegisterAsync(http, offline, ct);

		var offlineRest = await StoryHelpers.SignInRestAsync(host, http, offline, ct);
		var offlineId = offlineRest.UserId;
		await offlineRest.SignOutAsync(ct);

		var viewerRest = await StoryHelpers.SignInRestAsync(host, http, viewer, ct);
		using var stream = await viewerRest.OpenStreamAsync($"/v1/users/{offlineId}/spectate", true, ct);
		stream.Status.Should().Be(HttpStatusCode.Conflict);
	}

	[Fact]
	[Trait("Story", "SPEC-5")]
	[Trait("Technique", "EP")]
	[Trait("Source", StoryHelpers.Spec + " SPEC-5")]
	public async Task SPEC_5_Player_Spectating_Self_Via_Api_Is_Told_Of_The_Spectator()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await StoryHelpers.StartCleanHostAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var player = StableIdentity.Create("spec5_self", StoryHelpers.DefaultPassword);
		await host.RegisterAsync(http, player, ct);

		var client = host.CreateStableClient(http, player);
		(await client.LoginAsync(ct)).Accepted.Should().BeTrue();
		var rest = await StoryHelpers.SignInRestAsync(host, http, player, ct);

		using var stream = await rest.OpenStreamAsync($"/v1/users/{client.UserId}/spectate", true, ct);
		stream.Status.Should().Be(HttpStatusCode.OK);
		var (events, _) = await StoryHelpers.ReadSseEventsAsync(
			stream, evs => evs.Count >= 1, Wait, ct: ct);
		events.Should().NotBeEmpty();

		// The client sends replay frames only while it is watched (docs/explanation/servers/sse.md).
		var clientPackets = await StoryHelpers.CollectPacketsUntilAsync(
			client, packet => packet is SpectatorJoined, Wait, ct);
		clientPackets.OfType<SpectatorJoined>().Should().Contain(j => j.UserId == client.UserId);
	}

	[Fact]
	[Trait("Story", "SPEC-6")]
	[Trait("Technique", "EP")]
	[Trait("Source", StoryHelpers.Spec + " SPEC-6")]
	public async Task SPEC_6_Blocked_Player_Can_Still_Spectate_Via_Client_And_Api()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await StoryHelpers.StartCleanHostAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var blocker = StableIdentity.Create("spec6_blocker", StoryHelpers.DefaultPassword);
		var watcher = StableIdentity.Create("spec6_watcher", StoryHelpers.DefaultPassword);
		await host.RegisterAsync(http, blocker, ct);
		await host.RegisterAsync(http, watcher, ct);

		var blockerClient = host.CreateStableClient(http, blocker);
		var watcherClient = host.CreateStableClient(http, watcher);
		(await blockerClient.LoginAsync(ct)).Accepted.Should().BeTrue();
		(await watcherClient.LoginAsync(ct)).Accepted.Should().BeTrue();

		var blockerRest = await StoryHelpers.SignInRestAsync(host, http, blocker, ct);
		(await blockerRest.PutAsync($"/v1/users/{blockerClient.UserId}/blocks/{watcherClient.UserId}", null, ct))
			.Success.Should().BeTrue();

		await watcherClient.SendAsync(ct, ClientPackets.StartSpectating(blockerClient.UserId));
		(await blockerClient.PollUntilAsync<SpectatorJoined>(
			p => p.UserId == watcherClient.UserId, TimeSpan.FromMilliseconds(20), Wait, ct)).Match.Should().NotBeNull();

		var watcherRest = await StoryHelpers.SignInRestAsync(host, http, watcher, ct);
		using var stream = await watcherRest.OpenStreamAsync($"/v1/users/{blockerClient.UserId}/spectate", true, ct);
		stream.Status.Should().Be(HttpStatusCode.OK);
	}

	[Fact]
	[Trait("Story", "SPEC-7")]
	[Trait("Technique", "EP")]
	[Trait("Source", StoryHelpers.Spec + " SPEC-7")]
	public async Task SPEC_7_All_Spectator_Bundle_Actions_Are_Forwarded()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await StoryHelpers.StartCleanHostAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var hostPlayer = StableIdentity.Create("spec7_host", StoryHelpers.DefaultPassword);
		var watcher = StableIdentity.Create("spec7_watcher", StoryHelpers.DefaultPassword);
		await host.RegisterAsync(http, hostPlayer, ct);
		await host.RegisterAsync(http, watcher, ct);

		var hostClient = host.CreateStableClient(http, hostPlayer);
		var watcherClient = host.CreateStableClient(http, watcher);
		(await hostClient.LoginAsync(ct)).Accepted.Should().BeTrue();
		(await watcherClient.LoginAsync(ct)).Accepted.Should().BeTrue();

		await watcherClient.SendAsync(ct, ClientPackets.StartSpectating(hostClient.UserId));
		(await hostClient.PollUntilAsync<SpectatorJoined>(
			p => p.UserId == watcherClient.UserId, TimeSpan.FromMilliseconds(20), Wait, ct)).Match.Should().NotBeNull();

		var actions = new[]
		{
			SpectatorAction.NewSong,
			SpectatorAction.Standard,
			SpectatorAction.Pause,
			SpectatorAction.Unpause,
			SpectatorAction.Completion
		};

		for (var i = 0; i < actions.Length; i++)
			await hostClient.SendAsync(ct, ClientPackets.SpectateFrames(SampleBundle(actions[i], i)));

		var forwarded = await StoryHelpers.CollectPacketsUntilAsync(
			watcherClient,
			p => p.OfType<SpectateFramesReceived>().Count() >= actions.Length,
			Wait, ct);
		var receivedActions = forwarded.OfType<SpectateFramesReceived>()
			.Where(f => f.Bundle is not null)
			.Select(f => f.Bundle!.Action)
			.ToList();
		receivedActions.Should().ContainInOrder(actions);
	}

	private static SpectatorBundle SampleBundle(SpectatorAction action, int sequence)
	{
		return new SpectatorBundle(
			action,
			[new ReplayFrame(KeyState.Left1, TaikoDrumState.None, new PointF(256, 192), TimeSpan.FromMilliseconds(1000))],
			new ScoreFrame(TimeSpan.FromMilliseconds(1000), 1,
				new ScoreState(new HitCounts(1, 0, 0, 0, 0, 0), 300, 1, 1, true), 200, 0, null),
			sequence);
	}
}
