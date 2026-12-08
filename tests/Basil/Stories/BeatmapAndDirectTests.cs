using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Basil.Protocol.Game.Stable.Models.Multiplayer;
using Basil.Protocol.Game.Stable.Wire.Packets;
using Basil.Tests.Shared.Clients.Stable;
using Basil.Tests.Support;

namespace Basil.Tests.Stories;

[Collection(BasilCollection.Name)]
public sealed partial class BeatmapAndDirectTests(PostgresServer server)
{
	private static readonly TimeSpan Wait = TimeSpan.FromSeconds(5);

	[Fact]
	[Trait("Story", "MAP-1")]
	[Trait("Technique", "EP")]
	[Trait("Source", StoryHelpers.Spec + " MAP-1")]
	public async Task MAP_1_Moderator_Uploads_Osz_And_Player_Or_Invalid_Is_Refused()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await StoryHelpers.StartCleanHostAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var moderator = StableIdentity.Create("map1_mod", StoryHelpers.DefaultPassword);
		var player = StableIdentity.Create("map1_player", StoryHelpers.DefaultPassword);
		await host.CreateAccountAsync(moderator, StoryHelpers.ModeratorOnly, ct);
		await host.RegisterAsync(http, player, ct);

		var modRest = await StoryHelpers.SignInRestAsync(host, http, moderator, ct);
		var playerRest = await StoryHelpers.SignInRestAsync(host, http, player, ct);

		var osz = StoryHelpers.BuildSampleOsz(setId: 210, stdBeatmapId: 2101, taikoBeatmapId: 2102);
		var created = await StoryHelpers.UploadBeatmapsetAsync(host.Endpoint, http, modRest, osz, ct: ct);
		created.Status.Should().Be(HttpStatusCode.Created);
		created.Success.Should().BeTrue();
		var setId = created.Data.GetProperty("set").GetProperty("id").GetInt32();
		created.Data.GetProperty("beatmaps").GetArrayLength().Should().Be(2);

		var fetched = await playerRest.GetAsync($"/v1/beatmapsets/{setId}", ct);
		fetched.Status.Should().Be(HttpStatusCode.OK);
		fetched.Data.GetProperty("beatmaps").GetArrayLength().Should().Be(2);

		try
		{
			var byPlayer = await StoryHelpers.UploadBeatmapsetAsync(host.Endpoint, http, playerRest, osz, ct: ct);
			byPlayer.Status.Should().Be(HttpStatusCode.Forbidden);
		}
		catch (HttpRequestException)
		{
			// Upload endpoint rejects forbidden callers before draining the multipart body.
		}

		try
		{
			var corrupt = await StoryHelpers.UploadBeatmapsetAsync(
				host.Endpoint, http, modRest, "not-a-zip-archive"u8.ToArray(), "bad.osz", ct);
			corrupt.Success.Should().BeFalse();
		}
		catch (HttpRequestException)
		{
			// Upload guard may close connection before draining non-zip multipart payload.
		}
	}

	[Fact]
	[Trait("Story", "MAP-2")]
	[Trait("Technique", "DT")]
	[Trait("Source", StoryHelpers.Spec + " MAP-2")]
	public async Task MAP_2_Set_Status_Affects_Leaderboard_Not_Room_Selection()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await StoryHelpers.StartCleanHostAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var moderator = StableIdentity.Create("map2_mod", StoryHelpers.DefaultPassword);
		var creator = StableIdentity.Create("map2_creator", StoryHelpers.DefaultPassword);
		var player = StableIdentity.Create("map2_player", StoryHelpers.DefaultPassword);
		await host.CreateAccountAsync(moderator, StoryHelpers.ModeratorOnly, ct);
		await host.CreateAccountAsync(creator, StoryHelpers.TournamentOnly, ct);
		await host.RegisterAsync(http, player, ct);

		var (osz, md5) = BuildSingleOsuOsz(setId: 220, mapId: 2201, mode: 0, title: "Status Map");
		var modRest = await StoryHelpers.SignInRestAsync(host, http, moderator, ct);
		var uploaded = await StoryHelpers.UploadBeatmapsetAsync(host.Endpoint, http, modRest, osz, ct: ct);
		uploaded.Status.Should().Be(HttpStatusCode.Created);
		var setId = uploaded.Data.GetProperty("set").GetProperty("id").GetInt32();
		(await modRest.PatchAsync($"/v1/beatmapsets/{setId}", new { status = "pending" }, ct)).Success.Should().BeTrue();

		var client = host.CreateStableClient(http, player);
		(await client.LoginAsync(ct)).Accepted.Should().BeTrue();
		var web = host.CreateOsuWebClient(http, player);

		var pendingBoard = await web.GetScoresAsync(md5, 0, 0, 1, ct);
		pendingBoard.Status.Should().Be(HttpStatusCode.OK);
		pendingBoard.Body.Should().BeNull();

		var creatorRest = await StoryHelpers.SignInRestAsync(host, http, creator, ct);
		var room = await StoryHelpers.CreateRoomViaRestAsync(creatorRest, "Pending Map Room", ct: ct);
		(await creatorRest.PostAsync($"/v1/rooms/{room.MatchId}/map", new { beatmap = 2201 }, ct))
			.Success.Should().BeTrue();

		var patched = await modRest.PatchAsync($"/v1/beatmapsets/{setId}", new { status = "ranked" }, ct);
		patched.Success.Should().BeTrue();

		var rankedBoard = await web.GetScoresAsync(md5, 0, 0, 1, ct);
		rankedBoard.Status.Should().Be(HttpStatusCode.OK);
		rankedBoard.Body.Should().NotBeNull();
	}

	[Fact]
	[Trait("Story", "MAP-3")]
	[Trait("Technique", "DT")]
	[Trait("Source", StoryHelpers.Spec + " MAP-3")]
	public async Task MAP_3_Hidden_Set_Is_Invisible_To_Players_Visible_To_Tournament_And_Moderator()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await StoryHelpers.StartCleanHostAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var moderator = StableIdentity.Create("map3_mod", StoryHelpers.DefaultPassword);
		var tourney = StableIdentity.Create("map3_tourn", StoryHelpers.DefaultPassword);
		var player = StableIdentity.Create("map3_player", StoryHelpers.DefaultPassword);
		await host.CreateAccountAsync(moderator, StoryHelpers.ModeratorOnly, ct);
		await host.CreateAccountAsync(tourney, StoryHelpers.TournamentOnly, ct);
		await host.RegisterAsync(http, player, ct);

		var modRest = await StoryHelpers.SignInRestAsync(host, http, moderator, ct);
		var uploaded = await StoryHelpers.UploadBeatmapsetAsync(host.Endpoint, http, modRest,
			StoryHelpers.BuildSampleOsz(setId: 230, stdBeatmapId: 2301, taikoBeatmapId: null, title: "HiddenMappool"), ct: ct);
		uploaded.Status.Should().Be(HttpStatusCode.Created);
		var setId = uploaded.Data.GetProperty("set").GetProperty("id").GetInt32();

		(await modRest.PatchAsync($"/v1/beatmapsets/{setId}", new { visible = false }, ct)).Success.Should().BeTrue();

		var playerRest = await StoryHelpers.SignInRestAsync(host, http, player, ct);
		var tourneyRest = await StoryHelpers.SignInRestAsync(host, http, tourney, ct);
		(await playerRest.GetAsync("/v1/beatmapsets?query=HiddenMappool", ct)).Data.GetArrayLength().Should().Be(0);
		(await tourneyRest.GetAsync("/v1/beatmapsets?query=HiddenMappool", ct)).Data.GetArrayLength().Should().Be(1);
		(await modRest.GetAsync("/v1/beatmapsets?query=HiddenMappool", ct)).Data.GetArrayLength().Should().Be(1);

		var playerClient = host.CreateStableClient(http, player);
		(await playerClient.LoginAsync(ct)).Accepted.Should().BeTrue();
		var directPlayer = await host.CreateOsuWebClient(http, player).SearchAsync("HiddenMappool", 4, -1, 0, ct);
		directPlayer.Body.Should().NotContain("HiddenMappool");

		var tourneyClient = host.CreateStableClient(http, tourney);
		(await tourneyClient.LoginAsync(ct)).Accepted.Should().BeTrue();
		var directTourney = await host.CreateOsuWebClient(http, tourney).SearchAsync("HiddenMappool", 4, -1, 0, ct);
		directTourney.Body.Should().Contain("HiddenMappool");
	}

	[Fact]
	[Trait("Story", "MAP-4")]
	[Trait("Technique", "EP")]
	[Trait("Source", StoryHelpers.Spec + " MAP-4")]
	public async Task MAP_4_Supporter_Receives_Supporter_Privilege_Bit_And_Browses_Direct()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await StoryHelpers.StartCleanHostAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var moderator = StableIdentity.Create("map4_mod", StoryHelpers.DefaultPassword);
		var supporter = StableIdentity.Create("map4_supp", StoryHelpers.DefaultPassword);
		await host.CreateAccountAsync(moderator, StoryHelpers.ModeratorOnly, ct);
		await host.RegisterAsync(http, supporter, ct);

		var modRest = await StoryHelpers.SignInRestAsync(host, http, moderator, ct);
		var uploaded = await StoryHelpers.UploadBeatmapsetAsync(host.Endpoint, http, modRest,
			StoryHelpers.BuildSampleOsz(setId: 240, stdBeatmapId: 2401, taikoBeatmapId: null, title: "DirectSong"), ct: ct);
		uploaded.Status.Should().Be(HttpStatusCode.Created);

		var client = host.CreateStableClient(http, supporter);
		var login = await client.LoginAsync(ct);
		login.Accepted.Should().BeTrue();

		var privPacket = login.Packets.OfType<OtherPacket>()
			.FirstOrDefault(p => p.Id == (int)ServerPacketType.Privileges);
		privPacket.Should().NotBeNull();
		var bitmask = BitConverter.ToInt32(privPacket!.Payload);
		(bitmask & (int)StoryHelpers.PlayerSupporter).Should().Be((int)StoryHelpers.PlayerSupporter);

		var web = host.CreateOsuWebClient(http, supporter);
		var search = await web.SearchAsync("DirectSong", 4, -1, 0, ct);
		search.Status.Should().Be(HttpStatusCode.OK);
		search.Body.Should().Contain("DirectSong");

		var bySet = await web.SearchSetAsync(240, ct);
		bySet.Status.Should().Be(HttpStatusCode.OK);
		bySet.Body.Should().Contain("DirectSong");
	}

	[Fact]
	[Trait("Story", "MAP-5")]
	[Trait("Technique", "EP")]
	[Trait("Source", StoryHelpers.Spec + " MAP-5")]
	public async Task MAP_5_Player_Without_Supporter_Can_Download_Beatmapset()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await StoryHelpers.StartCleanHostAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var moderator = StableIdentity.Create("map5_mod", StoryHelpers.DefaultPassword);
		var player = StableIdentity.Create("map5_plain", StoryHelpers.DefaultPassword);
		await host.CreateAccountAsync(moderator, StoryHelpers.ModeratorOnly, ct);
		await host.CreateAccountAsync(player, StoryHelpers.PlayerOnly, ct);

		var modRest = await StoryHelpers.SignInRestAsync(host, http, moderator, ct);
		var uploaded = await StoryHelpers.UploadBeatmapsetAsync(host.Endpoint, http, modRest,
			StoryHelpers.BuildSampleOsz(setId: 250, stdBeatmapId: 2501, taikoBeatmapId: null), ct: ct);
		var setId = uploaded.Data.GetProperty("set").GetProperty("id").GetInt32();

		var client = host.CreateStableClient(http, player);
		(await client.LoginAsync(ct)).Accepted.Should().BeTrue();

		var download = await host.CreateOsuWebClient(http, player).DownloadSetAsync(setId, true, ct);
		download.Status.Should().Be(HttpStatusCode.OK);
		download.Body.Should().BeGreaterThan(0);
	}

	[Fact]
	[Trait("Story", "MAP-6")]
	[Trait("Technique", "EP")]
	[Trait("Source", StoryHelpers.Spec + " MAP-6")]
	public async Task MAP_6_Direct_Line_Formats_OsuApi_Status_TwoDecimal_Stars_And_Modes()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await StoryHelpers.StartCleanHostAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var moderator = StableIdentity.Create("map6_mod", StoryHelpers.DefaultPassword);
		var player = StableIdentity.Create("map6_player", StoryHelpers.DefaultPassword);
		await host.CreateAccountAsync(moderator, StoryHelpers.ModeratorOnly, ct);
		await host.RegisterAsync(http, player, ct);

		var modRest = await StoryHelpers.SignInRestAsync(host, http, moderator, ct);
		var uploaded = await StoryHelpers.UploadBeatmapsetAsync(host.Endpoint, http, modRest,
			StoryHelpers.BuildSampleOsz(setId: 260, stdBeatmapId: 2601, taikoBeatmapId: 2602, title: "MultiModeSet"),
			ct: ct);
		var setId = uploaded.Data.GetProperty("set").GetProperty("id").GetInt32();
		(await modRest.PatchAsync($"/v1/beatmapsets/{setId}", new { status = "ranked" }, ct)).Success.Should().BeTrue();

		var client = host.CreateStableClient(http, player);
		(await client.LoginAsync(ct)).Accepted.Should().BeTrue();
		var direct = await host.CreateOsuWebClient(http, player).SearchAsync("MultiModeSet", 4, -1, 0, ct);

		direct.Status.Should().Be(HttpStatusCode.OK);
		var line = direct.Body.Split('\n', StringSplitOptions.RemoveEmptyEntries)
			.FirstOrDefault(l => l.StartsWith($"{setId}.osz|", StringComparison.Ordinal));
		line.Should().NotBeNull();
		var columns = line!.Split('|');
		columns[4].Should().Be("1");
		TwoDecimalStarPattern().IsMatch(line).Should().BeTrue();
		line.Should().Contain("@0");
		line.Should().Contain("@1");
	}

	[Fact]
	[Trait("Story", "MAP-7")]
	[Trait("Technique", "Scenario")]
	[Trait("Source", StoryHelpers.Spec + " MAP-7")]
	public async Task MAP_7_Host_Selects_Unknown_Map_Hash_And_NoMap_Blocks_Start()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await StoryHelpers.StartCleanHostAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var hostId = StableIdentity.Create("map7_host", StoryHelpers.DefaultPassword);
		var guestId = StableIdentity.Create("map7_guest", StoryHelpers.DefaultPassword);
		await host.RegisterAsync(http, hostId, ct);
		await host.RegisterAsync(http, guestId, ct);

		var hostClient = host.CreateStableClient(http, hostId);
		var guestClient = host.CreateStableClient(http, guestId);
		(await hostClient.LoginAsync(ct)).Accepted.Should().BeTrue();
		(await guestClient.LoginAsync(ct)).Accepted.Should().BeTrue();

		var initialRoom = StoryHelpers.NewNormalRoomPacket("Unknown Map", "p7");
		var created = await StoryHelpers.SendAndPollUntilAsync<MatchJoined>(
			hostClient, null, Wait, ct, ClientPackets.CreateMatch(initialRoom));
		created.Should().NotBeNull();
		var room = created!.Room;

		const string unknownHash = "fedcba9876543210fedcba9876543210";
		var withUnknownHash = room with { MapMd5 = unknownHash, MapName = "Missing - Beatmap [Diff]", MapId = 0 };
		var updated = await StoryHelpers.SendAndPollUntilAsync<RoomUpdated>(
			hostClient, u => u.Room.MapMd5 == unknownHash, Wait, ct, ClientPackets.MatchChangeSettings(withUnknownHash));
		updated.Should().NotBeNull();

		(await StoryHelpers.SendAndPollUntilAsync<MatchJoined>(
			guestClient, null, Wait, ct, ClientPackets.JoinMatch(room.Id, "p7")))
			.Should().NotBeNull();
		await hostClient.SendAsync(ct, ClientPackets.MatchNoBeatmap());
		await guestClient.SendAsync(ct, ClientPackets.MatchNoBeatmap());

		var noMapSeen = await hostClient.PollUntilAsync<RoomUpdated>(
			u => u.Room.Slots.Any(s => s.PlayerId == guestClient.UserId && s.Status == 16) &&
			     u.Room.Slots.Any(s => s.PlayerId == hostClient.UserId && s.Status == 16),
			TimeSpan.FromMilliseconds(20), Wait, ct);
		noMapSeen.Match.Should().NotBeNull();

		var startedWhileNoMap = await StoryHelpers.SendAndCollectUntilAsync(
			hostClient, p => p.OfType<MatchStarted>().Any(), TimeSpan.FromMilliseconds(120), ct,
			ClientPackets.MatchStart());
		startedWhileNoMap.OfType<MatchStarted>().Should().BeEmpty();

		await hostClient.SendAsync(ct, ClientPackets.MatchHasBeatmap(), ClientPackets.MatchReady());
		await guestClient.SendAsync(ct, ClientPackets.MatchHasBeatmap(), ClientPackets.MatchReady());
		(await hostClient.PollUntilAsync<RoomUpdated>(
			u => u.Room.Slots.Any(s => s.PlayerId == guestClient.UserId && s.Status == 8),
			TimeSpan.FromMilliseconds(20), Wait, ct)).Match.Should().NotBeNull();

		(await StoryHelpers.SendAndPollUntilAsync<MatchStarted>(
			hostClient, null, Wait, ct, ClientPackets.MatchStart()))
			.Should().NotBeNull();
	}

	[Fact]
	[Trait("Story", "MAP-8")]
	[Trait("Technique", "EP")]
	[Trait("Source", StoryHelpers.Spec + " MAP-8")]
	public async Task MAP_8_Developer_Reloads_Beatmaps_While_Others_Are_Refused()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await StoryHelpers.StartCleanHostAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var developer = StableIdentity.Create("map8_dev", StoryHelpers.DefaultPassword);
		var moderator = StableIdentity.Create("map8_mod", StoryHelpers.DefaultPassword);
		var player = StableIdentity.Create("map8_player", StoryHelpers.DefaultPassword);
		await host.CreateAccountAsync(developer, StoryHelpers.DeveloperOnly, ct);
		await host.CreateAccountAsync(moderator, StoryHelpers.ModeratorOnly, ct);
		await host.RegisterAsync(http, player, ct);

		var devRest = await StoryHelpers.SignInRestAsync(host, http, developer, ct);
		var modRest = await StoryHelpers.SignInRestAsync(host, http, moderator, ct);
		var playerRest = await StoryHelpers.SignInRestAsync(host, http, player, ct);

		(await modRest.PostAsync("/v1/beatmapsets/reload", null, ct)).Status.Should().Be(HttpStatusCode.Forbidden);
		(await playerRest.PostAsync("/v1/beatmapsets/reload", null, ct)).Status.Should().Be(HttpStatusCode.Forbidden);

		var reloaded = await devRest.PostAsync("/v1/beatmapsets/reload", null, ct);
		reloaded.Status.Should().Be(HttpStatusCode.Accepted);
		reloaded.Success.Should().BeTrue();
	}

	private static (byte[] Osz, string Md5) BuildSingleOsuOsz(int setId, int mapId, int mode, string title)
	{
		var osu = $"""
		          osu file format v14

		          [General]
		          AudioFilename: audio.mp3
		          AudioLeadIn: 0
		          PreviewTime: 1000
		          Countdown: 0
		          SampleSet: Normal
		          StackLeniency: 0.7
		          Mode: {mode}
		          LetterboxInBreaks: 0
		          WidescreenStoryboard: 0

		          [Metadata]
		          Title:{title}
		          TitleUnicode:{title}
		          Artist:Basil
		          ArtistUnicode:Basil
		          Creator:Mapper
		          Version:Normal
		          Source:
		          Tags:basil
		          BeatmapID:{mapId}
		          BeatmapSetID:{setId}

		          [Difficulty]
		          HPDrainRate:5
		          CircleSize:4
		          OverallDifficulty:7
		          ApproachRate:9
		          SliderMultiplier:1.4
		          SliderTickRate:1

		          [Events]

		          [TimingPoints]
		          0,500,4,1,0,100,1,0

		          [HitObjects]
		          256,192,1000,1,0,0:0:0:0:
		          256,192,2000,1,0,0:0:0:0:
		          """;
		var osuBytes = Encoding.UTF8.GetBytes(osu);
		var md5 = Convert.ToHexStringLower(MD5.HashData(osuBytes));
		using var memory = new MemoryStream();
		using (var zip = new System.IO.Compression.ZipArchive(memory, System.IO.Compression.ZipArchiveMode.Create, true))
		{
			var audio = zip.CreateEntry("audio.mp3");
			using (var s = audio.Open()) s.Write("ID3"u8);
			var entry = zip.CreateEntry($"Basil - {title} (Mapper) [Normal].osu");
			using (var s = entry.Open()) s.Write(osuBytes);
		}

		return (memory.ToArray(), md5);
	}

	[GeneratedRegex(@"\[\d+\.\d{2}")]
	private static partial Regex TwoDecimalStarPattern();
}
