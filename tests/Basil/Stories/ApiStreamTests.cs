using System.Net;
using System.Text.Json;
using Basil.Tests.Shared.Clients.Rest;
using Basil.Tests.Shared.Clients.Stable;
using Basil.Tests.Support;

namespace Basil.Tests.Stories;

[Collection(BasilCollection.Name)]
public sealed class ApiStreamTests(PostgresServer server)
{
	private static readonly TimeSpan Wait = TimeSpan.FromSeconds(5);

	[Fact]
	[Trait("Story", "API-1")]
	[Trait("Technique", "Scenario")]
	[Trait("Source", StoryHelpers.Spec + " API-1")]
	public async Task API_1_Match_Stream_Streams_Live_Then_Closes_On_End_And_Snapshot_Only_After_Finished()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await StoryHelpers.StartCleanHostAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var creator = StableIdentity.Create("api1_creator", StoryHelpers.DefaultPassword);
		var viewer = StableIdentity.Create("api1_viewer", StoryHelpers.DefaultPassword);
		await host.CreateAccountAsync(creator, StoryHelpers.TournamentOnly, ct);
		await host.RegisterAsync(http, viewer, ct);

		var creatorRest = await StoryHelpers.SignInRestAsync(host, http, creator, ct);
		var viewerRest = await StoryHelpers.SignInRestAsync(host, http, viewer, ct);
		var pubRoom = await StoryHelpers.CreateRoomViaRestAsync(creatorRest, "Match Report Pub", ct: ct);
		var privRoom = await StoryHelpers.CreateRoomViaRestAsync(creatorRest, "Match Report Priv", isPrivate: true, ct: ct);

		(await viewerRest.GetAsync($"/v1/matches/{privRoom.MatchId}", ct)).Status.Should().Be(HttpStatusCode.NotFound);

		using (var live = await viewerRest.OpenStreamAsync($"/v1/matches/{pubRoom.MatchId}", true, ct))
		{
			live.Status.Should().Be(HttpStatusCode.OK);
			var (liveEvents, _) = await StoryHelpers.ReadSseEventsAsync(
				live,
				_ => false,
				Wait,
				async ev =>
				{
					if (ev.Event == "snapshot")
						(await creatorRest.PostAsync($"/v1/rooms/{pubRoom.MatchId}/close", null, ct))
							.Success.Should().BeTrue();
				},
				() => host.Clock.Advance(TimeSpan.FromSeconds(1)),
				ct);
			liveEvents.Should().Contain(e => e.Event == "snapshot");
			liveEvents.Should().Contain(e => e.Data.Contains("closed", StringComparison.Ordinal));
		}

		(await StoryHelpers.WaitUntilMatchEndedAsync(viewerRest, pubRoom.MatchId, Wait, ct)).Should().BeTrue();

		using var finished = await viewerRest.OpenStreamAsync($"/v1/matches/{pubRoom.MatchId}", true, ct);
		finished.Status.Should().Be(HttpStatusCode.OK);
		var (doneEvents, completedNaturally) = await StoryHelpers.ReadSseEventsAsync(
			finished, _ => false, Wait, ct: ct);
		completedNaturally.Should().BeTrue();
		doneEvents.Should().ContainSingle(e => e.Event == "snapshot");
	}

	[Fact]
	[Trait("Story", "API-2")]
	[Trait("Technique", "Scenario")]
	[Trait("Source", StoryHelpers.Spec + " API-2")]
	public async Task API_2_Room_Stream_Streams_Live_And_Returns_404_Once_Closed()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await StoryHelpers.StartCleanHostAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var creator = StableIdentity.Create("api2_creator", StoryHelpers.DefaultPassword);
		var viewer = StableIdentity.Create("api2_viewer", StoryHelpers.DefaultPassword);
		await host.CreateAccountAsync(creator, StoryHelpers.TournamentOnly, ct);
		await host.RegisterAsync(http, viewer, ct);

		var creatorRest = await StoryHelpers.SignInRestAsync(host, http, creator, ct);
		var viewerRest = await StoryHelpers.SignInRestAsync(host, http, viewer, ct);
		var room = await StoryHelpers.CreateRoomViaRestAsync(creatorRest, "Live Room SSE", ct: ct);

		using (var stream = await viewerRest.OpenStreamAsync($"/v1/rooms/{room.MatchId}", true, ct))
		{
			stream.Status.Should().Be(HttpStatusCode.OK);
			var (events, completed) = await StoryHelpers.ReadSseEventsAsync(
				stream,
				_ => false,
				Wait,
				async ev =>
				{
					if (ev.Event == "snapshot")
						(await creatorRest.PostAsync($"/v1/rooms/{room.MatchId}/close", null, ct))
							.Success.Should().BeTrue();
				},
				() => host.Clock.Advance(TimeSpan.FromSeconds(1)),
				ct);
			events.Should().Contain(e => e.Event == "snapshot");
			completed.Should().BeTrue();
		}

		(await StoryHelpers.WaitUntilMatchEndedAsync(viewerRest, room.MatchId, Wait, ct)).Should().BeTrue();
		(await viewerRest.GetAsync($"/v1/rooms/{room.MatchId}", ct)).Status.Should().Be(HttpStatusCode.NotFound);

		using var finishedReport = await viewerRest.OpenStreamAsync($"/v1/matches/{room.MatchId}", true, ct);
		finishedReport.Status.Should().Be(HttpStatusCode.OK);
		var (reportEvents, reportClosed) = await StoryHelpers.ReadSseEventsAsync(
			finishedReport, _ => false, Wait, ct: ct);
		reportClosed.Should().BeTrue();
		reportEvents.Should().ContainSingle(e => e.Event == "snapshot");
	}

	[Fact]
	[Trait("Story", "API-3")]
	[Trait("Technique", "EP")]
	[Trait("Source", StoryHelpers.Spec + " API-3")]
	public async Task API_3_Normal_Room_Is_Not_Found_On_Rooms_And_Matches_Routes()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await StoryHelpers.StartCleanHostAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var player = StableIdentity.Create("api3_player", StoryHelpers.DefaultPassword);
		await host.RegisterAsync(http, player, ct);

		var client = host.CreateStableClient(http, player);
		(await client.LoginAsync(ct)).Accepted.Should().BeTrue();
		var joined = await StoryHelpers.SendAndPollUntilAsync<MatchJoined>(
			client, null, Wait, ct, ClientPackets.CreateMatch(StoryHelpers.NewNormalRoomPacket("Normal Api")));
		joined.Should().NotBeNull();
		var normalWireId = joined!.Room.Id;

		var rest = await StoryHelpers.SignInRestAsync(host, http, player, ct);
		(await rest.GetAsync($"/v1/rooms/{normalWireId}", ct)).Status.Should().Be(HttpStatusCode.NotFound);
		(await rest.GetAsync($"/v1/matches/{normalWireId}", ct)).Status.Should().Be(HttpStatusCode.NotFound);
	}

	[Fact]
	[Trait("Story", "API-4")]
	[Trait("Technique", "BVA")]
	[Trait("Source", StoryHelpers.Spec + " API-4")]
	public async Task API_4_Streams_Require_Token_And_Enforce_Concurrent_Limit()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await StoryHelpers.StartCleanHostAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var creator = StableIdentity.Create("api4_creator", StoryHelpers.DefaultPassword);
		var player = StableIdentity.Create("api4_player", StoryHelpers.DefaultPassword);
		await host.CreateAccountAsync(creator, StoryHelpers.TournamentOnly, ct);
		await host.RegisterAsync(http, player, ct);

		var creatorRest = await StoryHelpers.SignInRestAsync(host, http, creator, ct);
		var room = await StoryHelpers.CreateRoomViaRestAsync(creatorRest, "Stream Cap", ct: ct);

		var playerRest = await StoryHelpers.SignInRestAsync(host, http, player, ct);
		using var anonymous = await playerRest.OpenStreamAsync($"/v1/rooms/{room.MatchId}", false, ct);
		anonymous.Status.Should().Be(HttpStatusCode.Unauthorized);

		var open = new List<SseStream>();
		try
		{
			for (var i = 0; i < 20; i++)
			{
				var stream = await playerRest.OpenStreamAsync($"/v1/rooms/{room.MatchId}", true, ct);
				open.Add(stream);
				stream.Status.Should().Be(HttpStatusCode.OK);
			}

			using var twentyFirst = await playerRest.OpenStreamAsync($"/v1/rooms/{room.MatchId}", true, ct);
			twentyFirst.Status.Should().Be(HttpStatusCode.TooManyRequests);
		}
		finally
		{
			foreach (var stream in open) stream.Dispose();
		}
	}

	[Fact]
	[Trait("Story", "API-5")]
	[Trait("Technique", "Scenario")]
	[Trait("Source", StoryHelpers.Spec + " API-5")]
	public async Task API_5_Live_Stream_Pushes_Event_Immediately_Upon_Room_Change()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await StoryHelpers.StartCleanHostAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var creator = StableIdentity.Create("api5_creator", StoryHelpers.DefaultPassword);
		await host.CreateAccountAsync(creator, StoryHelpers.TournamentOnly, ct);

		var rest = await StoryHelpers.SignInRestAsync(host, http, creator, ct);
		var room = await StoryHelpers.CreateRoomViaRestAsync(rest, "Before Event", ct: ct);

		using var stream = await rest.OpenStreamAsync($"/v1/rooms/{room.MatchId}", true, ct);
		stream.Status.Should().Be(HttpStatusCode.OK);
		var (events, _) = await StoryHelpers.ReadSseEventsAsync(
			stream,
			evs => evs.Any(e => e.Event == "bundle" && e.Data.Contains("After Event Push", StringComparison.Ordinal)),
			Wait,
			async ev =>
			{
				if (ev.Event == "snapshot")
					(await rest.PostAsync($"/v1/rooms/{room.MatchId}/name", new { name = "After Event Push" }, ct))
						.Success.Should().BeTrue();
			},
			() => host.Clock.Advance(TimeSpan.FromSeconds(1)),
			ct);
		events.Should().Contain(e => e.Event == "bundle" && e.Data.Contains("After Event Push", StringComparison.Ordinal));
	}

	[Fact]
	[Trait("Story", "API-6")]
	[Trait("Technique", "EP")]
	[Trait("Source", StoryHelpers.Spec + " API-6")]
	public async Task API_6_Get_User_Returns_Plain_Json_Not_Sse()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await StoryHelpers.StartCleanHostAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var player = StableIdentity.Create("api6_user", StoryHelpers.DefaultPassword);
		await host.RegisterAsync(http, player, ct);

		var rest = await StoryHelpers.SignInRestAsync(host, http, player, ct);
		using var req = host.Endpoint.Request(HttpMethod.Get, "api", $"/v1/users/{rest.UserId}");
		req.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", rest.Token);
		using var response = await http.SendAsync(req, ct);

		response.StatusCode.Should().Be(HttpStatusCode.OK);
		response.Content.Headers.ContentType?.MediaType.Should().Be("application/json");
		using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
		doc.RootElement.GetProperty("data").GetProperty("name").GetString().Should().Be(player.Name);
	}
}
