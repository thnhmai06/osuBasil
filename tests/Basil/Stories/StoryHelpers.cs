using System.IO.Compression;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Basil.Domain.Users;
using Basil.Protocol.Game.Stable.Models.Multiplayer;
using Basil.Tests.Shared.Clients;
using Basil.Tests.Shared.Clients.Rest;
using Basil.Tests.Shared.Clients.Stable;
using Basil.Tests.Support;

namespace Basil.Tests.Stories;

internal sealed record CreatedRoomInfo(int MatchId, int WireId, string Password, string InviteLink, string Channel);

internal static class StoryHelpers
{
	public const string DefaultPassword = "SecretPass123!";

	public const string Spec = "docs/user-stories.md (before d811eba05)";

	public const string BanchoCommands = "bancho.py tests/unit/commands_test.py::";

	public const UserPrivileges PlayerOnly = UserPrivileges.Player;

	public const UserPrivileges PlayerSupporter = UserPrivileges.Player | UserPrivileges.Supporter;

	public const UserPrivileges TournamentOnly = UserPrivileges.Player | UserPrivileges.Tournament;

	public const UserPrivileges ModeratorOnly = UserPrivileges.Player | UserPrivileges.Moderator;

	public const UserPrivileges DeveloperOnly = UserPrivileges.Player | UserPrivileges.Developer;

	public const UserPrivileges OwnerOnly = UserPrivileges.Player | UserPrivileges.Owner;

	public const UserPrivileges ModeratorOwner = UserPrivileges.Player | UserPrivileges.Moderator | UserPrivileges.Owner;

	private static readonly string[] MutableDataDirs =
	[
		"Data/Avatars",
		"Data/Beatmapsets",
		"Data/Faqs",
		"Data/Menu/Banners",
		"Data/Menu/Seasonals",
		"Data/Menu/Icon",
		"Data/Replays",
		"Data/Screenshots",
		"Cache",
		"Temp"
	];

	public static Task<BasilHost> StartCleanHostAsync(PostgresFixture postgres, CancellationToken ct)
	{
		var install = AppContext.BaseDirectory;
		foreach (var rel in MutableDataDirs)
		{
			var dir = Path.Combine(install, rel);
			if (Directory.Exists(dir)) Directory.Delete(dir, true);
		}

		var metadata = Path.Combine(install, "Data", "metadata.json");
		if (File.Exists(metadata)) File.Delete(metadata);

		return BasilHost.StartAsync(postgres, ct);
	}

	public static async Task<RestClient> SignInRestAsync(BasilHost host, HttpClient http, StableIdentity identity,
		CancellationToken ct)
	{
		var rest = host.CreateRestClient(http);
		var reply = await rest.SignInAsync(identity.Name, identity.Password, ct);
		reply.Success.Should().BeTrue($"account '{identity.Name}' should sign in via REST");
		return rest;
	}

	public static async Task<CreatedRoomInfo> CreateRoomViaRestAsync(RestClient rest, string name,
		string? password = null, bool? isPrivate = null, CancellationToken ct = default)
	{
		var reply = await rest.PostAsync("/v1/rooms", new { name, password, isPrivate }, ct);
		reply.Status.Should().Be(HttpStatusCode.Created);
		reply.Success.Should().BeTrue();
		return ParseCreatedRoom(reply.Data);
	}

	public static CreatedRoomInfo ParseCreatedRoom(JsonElement data)
	{
		var matchId = data.GetProperty("room").GetProperty("id").GetInt32();
		var roomPassword = data.GetProperty("password").GetString()!;
		var inviteLink = data.GetProperty("inviteLink").GetString()!;
		var channel = data.GetProperty("channel").GetString()!;
		var wireText = inviteLink["osump://".Length..].Split('/')[0];
		return new CreatedRoomInfo(matchId, int.Parse(wireText), roomPassword, inviteLink, channel);
	}

	public static RoomPacket NewNormalRoomPacket(string name, string password = "", int size = 8, int hostId = 0)
	{
		var slots = Enumerable.Range(0, 16)
			.Select(i => new RoomSlotPacket(i < size ? 1 : 2, 0, 0, null))
			.ToList();
		return new RoomPacket(0, false, 0, name, password, "Sample - Beatmap [Normal]", 0,
			"0123456789abcdef0123456789abcdef", slots, hostId, 0, 0, 0, false, 0);
	}

	public static async Task<T?> SendAndPollUntilAsync<T>(
		StableClient client,
		Func<T, bool>? match,
		TimeSpan timeout,
		CancellationToken ct,
		params byte[][] packets) where T : StablePacket
	{
		var first = await client.SendAsync(ct, packets);
		var immediate = first.Packets.OfType<T>().FirstOrDefault(p => match is null || match(p));
		if (immediate is not null || !first.IsSuccess) return immediate;

		var waited = await client.PollUntilAsync(match, TimeSpan.FromMilliseconds(20), timeout, ct);
		return waited.Match;
	}

	public static async Task<IReadOnlyList<StablePacket>> SendAndCollectUntilAsync(
		StableClient client,
		Func<IReadOnlyList<StablePacket>, bool> condition,
		TimeSpan timeout,
		CancellationToken ct,
		params byte[][] packets)
	{
		var first = await client.SendAsync(ct, packets);
		var collected = new List<StablePacket>(first.Packets);
		if (condition(collected) || !first.IsSuccess) return collected;

		var deadline = DateTime.UtcNow + timeout;
		while (DateTime.UtcNow < deadline)
		{
			var exchange = await client.PollAsync(ct);
			collected.AddRange(exchange.Packets);
			if (condition(collected) || !exchange.IsSuccess) return collected;

			await Task.Delay(25, ct);
		}

		return collected;
	}

	public static async Task<IReadOnlyList<StablePacket>> CollectPacketsUntilAsync(
		StableClient client,
		Func<IReadOnlyList<StablePacket>, bool> condition,
		TimeSpan timeout,
		CancellationToken ct)
	{
		var collected = new List<StablePacket>();
		var deadline = DateTime.UtcNow + timeout;
		while (DateTime.UtcNow < deadline)
		{
			var exchange = await client.PollAsync(ct);
			collected.AddRange(exchange.Packets);
			if (condition(collected) || !exchange.IsSuccess) return collected;

			await Task.Delay(25, ct);
		}

		return collected;
	}

	public static async Task<(IReadOnlyList<SseEvent> Events, bool CompletedNaturally)> ReadSseEventsAsync(
		SseStream stream,
		Func<IReadOnlyList<SseEvent>, bool> stopWhen,
		TimeSpan timeout,
		Func<SseEvent, Task>? onEvent = null,
		Action? onWaitTick = null,
		CancellationToken ct = default)
	{
		var events = new List<SseEvent>();
		var completedNaturally = true;
		using var linked = CancellationTokenSource.CreateLinkedTokenSource(ct);
		linked.CancelAfter(timeout);

		Task? ticker = null;
		if (onWaitTick is not null)
		{
			ticker = Task.Run(async () =>
			{
				while (!linked.IsCancellationRequested)
				{
					try
					{
						await Task.Delay(30, linked.Token);
						onWaitTick();
					}
					catch (OperationCanceledException)
					{
						break;
					}
				}
			}, CancellationToken.None);
		}

		try
		{
			await foreach (var ev in stream.ReadAsync(linked.Token))
			{
				events.Add(ev);
				if (onEvent is not null) await onEvent(ev);
				if (stopWhen(events))
				{
					completedNaturally = false;
					await linked.CancelAsync();
					break;
				}
			}

			if (linked.IsCancellationRequested) completedNaturally = false;
		}
		catch (OperationCanceledException) when (!ct.IsCancellationRequested)
		{
			completedNaturally = false;
		}
		finally
		{
			await linked.CancelAsync();
			if (ticker is not null) await ticker;
		}

		return (events, completedNaturally);
	}

	public static async Task<bool> WaitUntilMatchEndedAsync(
		RestClient rest,
		int matchId,
		TimeSpan timeout,
		CancellationToken ct)
	{
		var deadline = DateTime.UtcNow + timeout;
		while (DateTime.UtcNow < deadline)
		{
			var ended = await rest.GetAsync("/v1/matches?query=ended:yes", ct);
			if (ended.Success && ended.Data.ValueKind == JsonValueKind.Array &&
			    ended.Data.EnumerateArray().Any(item => item.TryGetProperty("id", out var id) && id.GetInt32() == matchId))
				return true;

			await Task.Delay(25, ct);
		}

		return false;
	}

	public static byte[] BuildSampleOsz(
		int setId = 100,
		int stdBeatmapId = 1001,
		int? taikoBeatmapId = 1002,
		string title = "S6 Sample",
		string artist = "Basil",
		string creator = "Mapper")
	{
		using var memory = new MemoryStream();
		using (var zip = new ZipArchive(memory, ZipArchiveMode.Create, true))
		{
			WriteEntry(zip, "audio.mp3", "ID3"u8.ToArray());
			WriteEntry(zip, $"{artist} - {title} ({creator}) [Normal].osu",
				Encoding.UTF8.GetBytes(BuildOsuText(setId, stdBeatmapId, 0, title, artist, creator, "Normal")));
			if (taikoBeatmapId is { } tid)
				WriteEntry(zip, $"{artist} - {title} ({creator}) [Oni].osu",
					Encoding.UTF8.GetBytes(BuildOsuText(setId, tid, 1, title, artist, creator, "Oni")));
		}

		return memory.ToArray();
	}

	public static async Task<RestReply> UploadBeatmapsetAsync(
		Endpoint endpoint,
		HttpClient http,
		RestClient rest,
		byte[] oszBytes,
		string fileName = "sample.osz",
		CancellationToken ct = default)
	{
		using var request = endpoint.Request(HttpMethod.Post, "api", "/v1/beatmapsets");
		request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", rest.Token);
		using var form = new MultipartFormDataContent();
		form.Add(new ByteArrayContent(oszBytes), "file", fileName);
		request.Content = form;
		using var response = await http.SendAsync(request, ct);
		var raw = await response.Content.ReadAsStringAsync(ct);
		return ParseReply(response.StatusCode, raw);
	}

	public static RestReply ParseReply(HttpStatusCode status, string raw)
	{
		try
		{
			using var document = JsonDocument.Parse(raw);
			var root = document.RootElement;
			if (root.ValueKind != JsonValueKind.Object)
				return new RestReply(status, false, string.Empty, null, default, default, raw);

			return new RestReply(status,
				root.TryGetProperty("success", out var success) && success.ValueKind == JsonValueKind.True,
				root.TryGetProperty("message", out var message) ? message.GetString() ?? string.Empty : string.Empty,
				root.TryGetProperty("errors", out var errors) && errors.ValueKind == JsonValueKind.Object &&
				errors.TryGetProperty("code", out var code)
					? code.GetString()
					: null,
				root.TryGetProperty("data", out var data) ? data.Clone() : default,
				root.TryGetProperty("meta", out var meta) ? meta.Clone() : default,
				raw);
		}
		catch (JsonException)
		{
			return new RestReply(status, false, string.Empty, null, default, default, raw);
		}
	}

	private static void WriteEntry(ZipArchive zip, string entryName, byte[] bytes)
	{
		var entry = zip.CreateEntry(entryName);
		using var stream = entry.Open();
		stream.Write(bytes);
	}

	private static string BuildOsuText(int setId, int mapId, int mode, string title, string artist, string creator,
		string version)
	{
		return $"""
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
		        Artist:{artist}
		        ArtistUnicode:{artist}
		        Creator:{creator}
		        Version:{version}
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
		        256,192,3000,1,0,0:0:0:0:
		        """;
	}
}
