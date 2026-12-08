using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Basil.Domain.Game;
using Basil.Tests.Shared.Clients;
using Basil.Tests.Shared.Clients.OsuWeb;
using Basil.Tests.Shared.Clients.Rest;
using Basil.Tests.Shared.Clients.Stable;
using Basil.Tests.Support;

namespace Basil.Tests.Stories;

[Collection(BasilCollection.Name)]
public sealed partial class ContentAndSystemTests(PostgresServer server)
{
	private static readonly TimeSpan Wait = TimeSpan.FromSeconds(5);

	[Fact]
	[Trait("Story", "CONTENT-1")]
	[Trait("Technique", "DT")]
	[Trait("Source", StoryHelpers.Spec + " CONTENT-1")]
	public async Task CONTENT_1_Moderator_Announces_To_Everyone_And_To_Chosen_Users()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await StoryHelpers.StartCleanHostAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var moderator = StableIdentity.Create("con1_mod", StoryHelpers.DefaultPassword);
		var userA = StableIdentity.Create("con1_a", StoryHelpers.DefaultPassword);
		var userB = StableIdentity.Create("con1_b", StoryHelpers.DefaultPassword);
		await host.CreateAccountAsync(moderator, StoryHelpers.ModeratorOnly, ct);
		await host.RegisterAsync(http, userA, ct);
		await host.RegisterAsync(http, userB, ct);

		var clientA = host.CreateStableClient(http, userA);
		var clientB = host.CreateStableClient(http, userB);
		(await clientA.LoginAsync(ct)).Accepted.Should().BeTrue();
		(await clientB.LoginAsync(ct)).Accepted.Should().BeTrue();

		var modRest = await StoryHelpers.SignInRestAsync(host, http, moderator, ct);
		var playerRest = await StoryHelpers.SignInRestAsync(host, http, userA, ct);
		(await playerRest.PostAsync("/v1/announce", new { text = "Denied" }, ct))
			.Status.Should().Be(HttpStatusCode.Forbidden);

		var broadcast = await modRest.PostAsync("/v1/announce", new { text = "Global Notice" }, ct);
		broadcast.Status.Should().Be(HttpStatusCode.OK);
		(await clientA.PollUntilAsync<NotificationReceived>(
			n => n.Text == "Global Notice", TimeSpan.FromMilliseconds(20), Wait, ct)).Match.Should().NotBeNull();
		(await clientB.PollUntilAsync<NotificationReceived>(
			n => n.Text == "Global Notice", TimeSpan.FromMilliseconds(20), Wait, ct)).Match.Should().NotBeNull();

		var targeted = await modRest.PostAsync("/v1/announce", new { text = "Private Notice", to = new[] { clientA.UserId } }, ct);
		targeted.Status.Should().Be(HttpStatusCode.OK);
		(await clientA.PollUntilAsync<NotificationReceived>(
			n => n.Text == "Private Notice", TimeSpan.FromMilliseconds(20), Wait, ct)).Match.Should().NotBeNull();
		var clientBPackets = await StoryHelpers.CollectPacketsUntilAsync(
			clientB, _ => false, TimeSpan.FromMilliseconds(120), ct);
		clientBPackets.OfType<NotificationReceived>().Should().NotContain(n => n.Text == "Private Notice");
	}

	[Fact]
	[Trait("Story", "CONTENT-2")]
	[Trait("Technique", "Scenario")]
	[Trait("Source", StoryHelpers.Spec + " CONTENT-2")]
	public async Task CONTENT_2_Moderator_Manages_Banners_Seasonals_And_Menu_Icon()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await StoryHelpers.StartCleanHostAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var moderator = StableIdentity.Create("con2_mod", StoryHelpers.DefaultPassword);
		var player = StableIdentity.Create("con2_player", StoryHelpers.DefaultPassword);
		await host.CreateAccountAsync(moderator, StoryHelpers.ModeratorOnly, ct);
		await host.RegisterAsync(http, player, ct);

		var modRest = await StoryHelpers.SignInRestAsync(host, http, moderator, ct);
		var assets = new AssetClient(host.Endpoint, http);

		var banner = await UploadImageAsync(host.Endpoint, http, modRest, HttpMethod.Post, "/v1/menu/banners",
			SampleFiles.Png, "banner.png", new Dictionary<string, string> { ["url"] = "https://example.org" }, ct);
		banner.Status.Should().Be(HttpStatusCode.Created);
		var bannerImage = banner.Data.GetProperty("image").GetString()!;
		(await assets.GetMenuImageAsync($"banners/{bannerImage}", ct)).Status.Should().Be(HttpStatusCode.OK);
		(await modRest.DeleteAsync($"/v1/menu/banners/{bannerImage}", null, ct)).Success.Should().BeTrue();

		var seasonal = await UploadImageAsync(host.Endpoint, http, modRest, HttpMethod.Post, "/v1/menu/seasonals",
			SampleFiles.Png, "summer.png", null, ct);
		seasonal.Status.Should().Be(HttpStatusCode.Created);
		var seasonalName = seasonal.Data.GetString()!;
		var playerClient = host.CreateStableClient(http, player);
		(await playerClient.LoginAsync(ct)).Accepted.Should().BeTrue();
		var seasonals = await host.CreateOsuWebClient(http, player).GetSeasonalsAsync(ct);
		seasonals.Status.Should().Be(HttpStatusCode.OK);
		seasonals.Body.Should().Contain(url => url.Contains(seasonalName, StringComparison.Ordinal));
		(await assets.GetMenuImageAsync($"seasonals/{seasonalName}", ct)).Status.Should().Be(HttpStatusCode.OK);
		(await modRest.DeleteAsync($"/v1/menu/seasonals/{seasonalName}", null, ct)).Success.Should().BeTrue();

		var icon = await UploadImageAsync(host.Endpoint, http, modRest, HttpMethod.Put, "/v1/menu/icon",
			SampleFiles.Png, "icon.png", new Dictionary<string, string> { ["url"] = "https://example.org/icon" }, ct);
		icon.Success.Should().BeTrue();

		var playerRest = await StoryHelpers.SignInRestAsync(host, http, player, ct);
		var refused = await UploadImageAsync(host.Endpoint, http, playerRest, HttpMethod.Post, "/v1/menu/seasonals",
			SampleFiles.Png, "denied.png", null, ct);
		refused.Status.Should().Be(HttpStatusCode.Forbidden);
	}

	[Fact]
	[Trait("Story", "CONTENT-3")]
	[Trait("Technique", "Scenario")]
	[Trait("Source", StoryHelpers.Spec + " CONTENT-3")]
	public async Task CONTENT_3_Moderator_Lists_And_Deletes_Screenshots()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await StoryHelpers.StartCleanHostAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var moderator = StableIdentity.Create("con3_mod", StoryHelpers.DefaultPassword);
		var player = StableIdentity.Create("con3_player", StoryHelpers.DefaultPassword);
		await host.CreateAccountAsync(moderator, StoryHelpers.ModeratorOnly, ct);
		await host.RegisterAsync(http, player, ct);

		var client = host.CreateStableClient(http, player);
		(await client.LoginAsync(ct)).Accepted.Should().BeTrue();
		var uploaded = await host.CreateOsuWebClient(http, player).UploadScreenshotAsync(SampleFiles.Png, ct);
		uploaded.Status.Should().Be(HttpStatusCode.OK);
		var fileName = Path.GetFileName(uploaded.Body.Trim());

		var playerRest = await StoryHelpers.SignInRestAsync(host, http, player, ct);
		(await playerRest.GetAsync("/v1/screenshots", ct)).Status.Should().Be(HttpStatusCode.Forbidden);
		(await playerRest.DeleteAsync($"/v1/screenshots/{fileName}", null, ct)).Status.Should().Be(HttpStatusCode.Forbidden);

		var modRest = await StoryHelpers.SignInRestAsync(host, http, moderator, ct);
		var list = await modRest.GetAsync("/v1/screenshots", ct);
		list.Status.Should().Be(HttpStatusCode.OK);
		list.Raw.Should().Contain(fileName);

		(await modRest.DeleteAsync($"/v1/screenshots/{fileName}", null, ct)).Success.Should().BeTrue();
		var assets = new AssetClient(host.Endpoint, http);
		(await assets.GetScreenshotAsync(fileName, ct)).Status.Should().Be(HttpStatusCode.NotFound);
	}

	[Fact]
	[Trait("Story", "CONTENT-4")]
	[Trait("Technique", "BVA")]
	[Trait("Source", StoryHelpers.Spec + " CONTENT-4")]
	public async Task CONTENT_4_Player_Uploads_Valid_Screenshot_And_Invalid_Or_Oversized_Is_Refused()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await StoryHelpers.StartCleanHostAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var developer = StableIdentity.Create("con4_dev", StoryHelpers.DefaultPassword);
		var player = StableIdentity.Create("con4_player", StoryHelpers.DefaultPassword);
		await host.CreateAccountAsync(developer, StoryHelpers.DeveloperOnly, ct);
		await host.RegisterAsync(http, player, ct);

		var client = host.CreateStableClient(http, player);
		(await client.LoginAsync(ct)).Accepted.Should().BeTrue();
		var web = host.CreateOsuWebClient(http, player);

		var ok = await web.UploadScreenshotAsync(SampleFiles.Png, ct);
		ok.Status.Should().Be(HttpStatusCode.OK);
		var fileName = Path.GetFileName(ok.Body.Trim());
		(await new AssetClient(host.Endpoint, http).GetScreenshotAsync(fileName, ct)).Status.Should().Be(HttpStatusCode.OK);

		try
		{
			var badBytes = await web.UploadScreenshotAsync("not-a-picture"u8.ToArray(), ct);
			badBytes.IsSuccess.Should().BeFalse();
		}
		catch (HttpRequestException)
		{
			// Upload guard may reject non-image payload before draining the multipart body.
		}

		var devRest = await StoryHelpers.SignInRestAsync(host, http, developer, ct);
		(await devRest.PatchAsync("/v1/settings/uploads", new { screenshotMaxSize = 16L }, ct)).Success.Should().BeTrue();

		var oversized = await Record.ExceptionAsync(() => web.UploadScreenshotAsync(SampleFiles.Png, ct));
		if (oversized is null)
		{
			var resp = await web.UploadScreenshotAsync(SampleFiles.Png, ct);
			resp.IsSuccess.Should().BeFalse();
		}
	}

	[Fact]
	[Trait("Story", "SYS-1")]
	[Trait("Technique", "EP")]
	[Trait("Source", StoryHelpers.Spec + " SYS-1")]
	public async Task SYS_1_Developer_Uses_Diagnostics_And_Maintenance_While_Others_Are_Refused()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await StoryHelpers.StartCleanHostAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var developer = StableIdentity.Create("sys1_dev", StoryHelpers.DefaultPassword);
		var moderator = StableIdentity.Create("sys1_mod", StoryHelpers.DefaultPassword);
		var player = StableIdentity.Create("sys1_player", StoryHelpers.DefaultPassword);
		await host.CreateAccountAsync(developer, StoryHelpers.DeveloperOnly, ct);
		await host.CreateAccountAsync(moderator, StoryHelpers.ModeratorOnly, ct);
		await host.RegisterAsync(http, player, ct);

		var devRest = await StoryHelpers.SignInRestAsync(host, http, developer, ct);
		var modRest = await StoryHelpers.SignInRestAsync(host, http, moderator, ct);
		var playerRest = await StoryHelpers.SignInRestAsync(host, http, player, ct);

		foreach (var nonDev in new[] { modRest, playerRest })
		{
			using var refusedStream = await nonDev.OpenStreamAsync("/v1/diagnostics", true, ct);
			refusedStream.Status.Should().Be(HttpStatusCode.Forbidden);
			(await nonDev.PostAsync("/v1/diagnostics/caches/clear", null, ct)).Status.Should().Be(HttpStatusCode.Forbidden);
		}

		host.Clock.Advance(TimeSpan.FromSeconds(5));
		var gc = await devRest.PostAsync("/v1/diagnostics/gc/collect", null, ct);
		gc.Success.Should().BeTrue($"status={gc.Status} raw={gc.Raw}");
		var gcRateLimited = await devRest.PostAsync("/v1/diagnostics/gc/collect", null, ct);
		gcRateLimited.Status.Should().Be(HttpStatusCode.TooManyRequests);
		gcRateLimited.ErrorCode.Should().Be("rateLimited");
		(await devRest.PostAsync("/v1/diagnostics/caches/clear", null, ct)).Success.Should().BeTrue();
		(await devRest.PostAsync("/v1/diagnostics/exceptions/reset", null, ct)).Success.Should().BeTrue();

		using var devStream = await devRest.OpenStreamAsync("/v1/diagnostics", true, ct);
		devStream.Status.Should().Be(HttpStatusCode.OK);
		var (events, _) = await StoryHelpers.ReadSseEventsAsync(
			devStream, evs => evs.Count >= 1, Wait, ct: ct);
		events.Should().ContainSingle(e => e.Event == "snapshot");
	}

	[Fact]
	[Trait("Story", "SYS-2")]
	[Trait("Technique", "EP")]
	[Trait("Source", StoryHelpers.Spec + " SYS-2")]
	public async Task SYS_2_Rulesets_Are_Fixed_With_No_Runtime_Ruleset_Management()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await StoryHelpers.StartCleanHostAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var developer = StableIdentity.Create("sys2_dev", StoryHelpers.DefaultPassword);
		await host.CreateAccountAsync(developer, StoryHelpers.DeveloperOnly, ct);
		var devRest = await StoryHelpers.SignInRestAsync(host, http, developer, ct);

		Enum.GetValues<GameMode>().Should().BeEquivalentTo(
			[GameMode.Standard, GameMode.Taiko, GameMode.Catch, GameMode.Mania]);
		Directory.Exists(Path.Combine(host.DataDirectory, "Rulesets")).Should().BeFalse();
		(await devRest.GetAsync("/v1/rulesets", ct)).Status.Should().Be(HttpStatusCode.NotFound);
	}

	[Fact]
	[Trait("Story", "SYS-3")]
	[Trait("Technique", "DT")]
	[Trait("Source", StoryHelpers.Spec + " SYS-3")]
	public async Task SYS_3_Developer_Changes_Settings_And_Locks_While_Moderator_Is_Refused()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await StoryHelpers.StartCleanHostAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var developer = StableIdentity.Create("sys3_dev", StoryHelpers.DefaultPassword);
		var moderator = StableIdentity.Create("sys3_mod", StoryHelpers.DefaultPassword);
		var tourney = StableIdentity.Create("sys3_tourn", StoryHelpers.DefaultPassword);
		var player = StableIdentity.Create("sys3_player", StoryHelpers.DefaultPassword);
		await host.CreateAccountAsync(developer, StoryHelpers.DeveloperOnly, ct);
		await host.CreateAccountAsync(moderator, StoryHelpers.ModeratorOnly, ct);
		await host.CreateAccountAsync(tourney, StoryHelpers.TournamentOnly, ct);
		await host.RegisterAsync(http, player, ct);

		var devRest = await StoryHelpers.SignInRestAsync(host, http, developer, ct);
		var modRest = await StoryHelpers.SignInRestAsync(host, http, moderator, ct);
		var playerRest = await StoryHelpers.SignInRestAsync(host, http, player, ct);

		(await modRest.GetAsync("/v1/settings", ct)).Status.Should().Be(HttpStatusCode.Forbidden);
		(await modRest.PatchAsync("/v1/settings/general", new { motd = "ModBlocked" }, ct))
			.Status.Should().Be(HttpStatusCode.Forbidden);
		(await playerRest.GetAsync("/v1/settings/locks", ct)).Status.Should().Be(HttpStatusCode.Forbidden);

		(await devRest.GetAsync("/v1/settings", ct)).Success.Should().BeTrue();
		(await devRest.PatchAsync("/v1/settings/locks", new { profiles = true, rooms = true }, ct))
			.Success.Should().BeTrue();

		// Profiles lock stops Player from changing own name, while Moderator is not held.
		(await playerRest.PatchAsync($"/v1/users/{playerRest.UserId}", new { name = "sys3_selfrename" }, ct))
			.ErrorCode.Should().Be("locked");
		(await modRest.PatchAsync($"/v1/users/{playerRest.UserId}", new { name = "sys3_modrename" }, ct))
			.Success.Should().BeTrue();

		// Rooms lock stops Player from opening a room, while Tournament still opens one.
		var playerClient = host.CreateStableClient(http, player with { Name = "sys3_modrename" });
		(await playerClient.LoginAsync(ct)).Accepted.Should().BeTrue();
		var playerLobby = await StoryHelpers.SendAndCollectUntilAsync(
			playerClient, p => p.OfType<MatchJoined>().Any() || p.OfType<MatchJoinFailed>().Any(), Wait, ct,
			ClientPackets.CreateMatch(StoryHelpers.NewNormalRoomPacket("Locked Room")));
		playerLobby.OfType<MatchJoined>().Should().BeEmpty();
		playerLobby.OfType<MatchJoinFailed>().Should().NotBeEmpty();

		var tourneyRest = await StoryHelpers.SignInRestAsync(host, http, tourney, ct);
		var tourneyRoom = await StoryHelpers.CreateRoomViaRestAsync(tourneyRest, "Lock Bypassed", ct: ct);
		tourneyRoom.MatchId.Should().BeGreaterThan(0);
	}

	[Fact]
	[Trait("Story", "SYS-4")]
	[Trait("Technique", "Scenario")]
	[Trait("Source", StoryHelpers.Spec + " SYS-4")]
	public async Task SYS_4_Console_Shutdown_Requires_Now_And_Stops_Server_Cleanly()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await StoryHelpers.StartCleanHostAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var player = StableIdentity.Create("sys4_player", StoryHelpers.DefaultPassword);
		await host.RegisterAsync(http, player, ct);

		var client = host.CreateStableClient(http, player);
		(await client.LoginAsync(ct)).Accepted.Should().BeTrue();

		var (missingExit, _) = await host.RunConsoleAsync(["shutdown"], ct);
		missingExit.Should().NotBe(0);

		var (exitCode, _) = await host.RunConsoleAsync(["shutdown", "--now"], ct);
		exitCode.Should().Be(0);
	}

	[Fact]
	[Trait("Story", "SYS-5")]
	[Trait("Technique", "Scenario")]
	[Trait("Source", StoryHelpers.Spec + " SYS-5")]
	public async Task SYS_5_Stable_Client_Auxiliary_Flows_Work_End_To_End()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await StoryHelpers.StartCleanHostAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var moderator = StableIdentity.Create("sys5_mod", StoryHelpers.DefaultPassword);
		var player = StableIdentity.Create("sys5_player", StoryHelpers.DefaultPassword);
		var friend = StableIdentity.Create("sys5_friend", StoryHelpers.DefaultPassword);
		await host.CreateAccountAsync(moderator, StoryHelpers.ModeratorOnly, ct);
		await host.RegisterAsync(http, player, ct);
		await host.RegisterAsync(http, friend, ct);

		var modRest = await StoryHelpers.SignInRestAsync(host, http, moderator, ct);
		var osz = StoryHelpers.BuildSampleOsz(setId: 550, stdBeatmapId: 5501, taikoBeatmapId: null, title: "AuxFlow");
		var uploaded = await StoryHelpers.UploadBeatmapsetAsync(host.Endpoint, http, modRest, osz, ct: ct);
		var setId = uploaded.Data.GetProperty("set").GetProperty("id").GetInt32();
		(await modRest.PatchAsync($"/v1/beatmapsets/{setId}", new { status = "ranked" }, ct)).Success.Should().BeTrue();

		var playerClient = host.CreateStableClient(http, player);
		var friendClient = host.CreateStableClient(http, friend);
		(await playerClient.LoginAsync(ct)).Accepted.Should().BeTrue();
		(await friendClient.LoginAsync(ct)).Accepted.Should().BeTrue();

		await playerClient.SendAsync(ct,
			ClientPackets.FriendAdd(friendClient.UserId),
			ClientPackets.UserPresenceRequestAll(),
			ClientPackets.UserStatsRequest([friendClient.UserId]));
		var web = host.CreateOsuWebClient(http, player);
		var friends = await web.GetFriendsAsync(ct);
		friends.Status.Should().Be(HttpStatusCode.OK);
		friends.Body.Should().Contain(friendClient.UserId);

		await playerClient.SendAsync(ct, ClientPackets.FriendRemove(friendClient.UserId));
		(await web.GetFriendsAsync(ct)).Body.Should().NotContain(friendClient.UserId);

		using var infoReq = host.Endpoint.Request(HttpMethod.Post, "osu",
			$"/web/osu-getbeatmapinfo.php?u={Uri.EscapeDataString(player.Name)}&h={player.PasswordMd5}");
		infoReq.Content = new StringContent(
			JsonSerializer.Serialize(new { Filenames = new[] { "Basil - AuxFlow (Mapper) [Normal].osu" } }),
			Encoding.UTF8,
			"application/json");
		using var infoRes = await http.SendAsync(infoReq, ct);
		infoRes.StatusCode.Should().Be(HttpStatusCode.OK);
		var infoBody = await infoRes.Content.ReadAsStringAsync(ct);
		infoBody.Should().NotBeNullOrWhiteSpace();
		var beatmapMd5 = infoBody.Split('|')[3];

		var rng = new Random(42);
		var replayBytes = SampleFiles.Replay(rng);
		var played = PlayedScore.Generate(rng, beatmapMd5, passed: true, at: host.Clock.GetUtcNow());
		var submitted = await web.SubmitScoreAsync(played, replayBytes, ct);
		submitted.Status.Should().Be(HttpStatusCode.OK);
		submitted.Body.Should().StartWith("beatmapId:");

		var scoreMatch = OnlineScoreIdPattern().Match(submitted.Body);
		scoreMatch.Success.Should().BeTrue($"expected onlineScoreId inside '{submitted.Body}'");
		var scoreId = long.Parse(scoreMatch.Groups[1].Value);
		var replayReply = await web.GetReplayAsync(scoreId, ct);
		replayReply.Status.Should().Be(HttpStatusCode.OK);
		replayReply.Body.Should().Be(replayBytes.Length);

		using var errReq = host.Endpoint.Request(HttpMethod.Post, "osu", "/web/osu-error.php");
		errReq.Content = new FormUrlEncodedContent(
		[
			new KeyValuePair<string, string>("version", player.VersionText),
			new KeyValuePair<string, string>("gamemode", "0"),
			new KeyValuePair<string, string>("beatmap_id", "5501"),
			new KeyValuePair<string, string>("beatmap_checksum", beatmapMd5),
			new KeyValuePair<string, string>("exception", "None"),
			new KeyValuePair<string, string>("feedback", "test"),
			new KeyValuePair<string, string>("stacktrace", "at Test()")
		]);
		using var errRes = await http.SendAsync(errReq, ct);
		errRes.StatusCode.Should().Be(HttpStatusCode.OK);
	}

	private static async Task<RestReply> UploadImageAsync(
		Endpoint endpoint,
		HttpClient http,
		RestClient rest,
		HttpMethod method,
		string path,
		byte[] imageBytes,
		string fileName,
		IReadOnlyDictionary<string, string>? fields,
		CancellationToken ct)
	{
		using var request = endpoint.Request(method, "api", path);
		request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", rest.Token);
		using var form = new MultipartFormDataContent();
		form.Add(new ByteArrayContent(imageBytes), "image", fileName);
		if (fields is not null)
			foreach (var (k, v) in fields)
				form.Add(new StringContent(v), k);
		request.Content = form;
		using var response = await http.SendAsync(request, ct);
		var raw = await response.Content.ReadAsStringAsync(ct);
		return StoryHelpers.ParseReply(response.StatusCode, raw);
	}

	[GeneratedRegex(@"onlineScoreId:(\d+)")]
	private static partial Regex OnlineScoreIdPattern();
}
