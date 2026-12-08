using System.Text.Json.Nodes;
using Basil.Domain.Game;
using Basil.Domain.Users;
using Basil.Host.Rest.Routes;
using Basil.Host.Rest.Sse;
using Basil.Host.Shared.Views;

namespace Basil.Host.Rest.Http.Samples;

/// <summary>
///     The examples of the API reference: typed instances of the real views and requests, taken from one sample world (see
///     <see cref="SampleUsers"/>, <see cref="SampleBeatmaps"/>, <see cref="SampleRooms"/> and <see cref="SampleContent"/>), found by the
///     type a route declares or, where one type means different things, by the route itself.
/// </summary>
/// <remarks>A route or event with no example throws, so the reference cannot silently fall back to invented placeholders.</remarks>
internal static class ApiSamples
{
	private const string RoomRoute = "POST /v1/rooms/{id}/";

	private static readonly UserRecord[] SearchedUsers = [SampleUsers.Mirai, SampleUsers.Aki, SampleUsers.Kuroneko];

	private static readonly Dictionary<Type, object> Singles = new()
	{
		[typeof(UserView)] = SampleUsers.View(SampleUsers.Mirai),
		[typeof(SessionView)] = SampleUsers.ApiSession,
		[typeof(IReadOnlyList<UserRef>)] = new[] { SampleUsers.Ref(SampleUsers.Kuroneko), SampleUsers.Ref(SampleUsers.Aki) },
		[typeof(IReadOnlyList<string>)] = SampleContent.FaqEntries,
		[typeof(FaqView)] = new FaqView(SampleContent.FaqEntry, SampleContent.FaqText),
		[typeof(IReadOnlyList<BannerView>)] = new[] { SampleContent.Banner, SampleContent.OldBanner },
		[typeof(BannerView)] = SampleContent.Banner,
		[typeof(string)] = "winter-2025-3.jpg",
		[typeof(IconView)] = SampleContent.Icon,
		[typeof(IReadOnlyList<ChannelView>)] = new[] { SampleContent.Osu, SampleContent.Announce },
		[typeof(ChannelView)] = SampleContent.Osu,
		[typeof(IReadOnlyList<ScreenshotView>)] = SampleContent.Screenshots,
		[typeof(SetView)] = SampleBeatmaps.MoonlitGarden,
		[typeof(SetDetailView)] = SampleBeatmaps.MoonlitGardenDetail,
		[typeof(BeatmapView)] = SampleBeatmaps.InsaneWithSet,
		[typeof(ScoreView)] = SampleRooms.AkiScore,
		[typeof(RoomView)] = SampleRooms.Room,
		[typeof(CreatedRoomView)] = SampleRooms.Created,
		[typeof(RoomPasswordView)] = new RoomPasswordView(SampleRooms.Room, SampleRooms.Password),
		[typeof(RoomStreamItem)] = new RoomStreamItem(RoomStreamItem.RoomChanged, SampleRooms.Room),
		[typeof(MatchView)] = SampleRooms.Report.Match,
		[typeof(ReportView)] = SampleRooms.Report,
		[typeof(SpectateSnapshotView)] = SampleContent.SpectateSnapshot,
		[typeof(SpectateReplayView)] = SampleContent.SpectateReplay,
		[typeof(SpectatedStatusView)] = SampleContent.SpectateActivity,
		[typeof(ServerNotice)] = new ServerNotice(ServerNotice.ShuttingDown),
		[typeof(AuthRoutes.LoginResponse)] = new AuthRoutes.LoginResponse("fFJ9doLL7a-4xo7OAzoOhBD0WrGZvOViD-BW8AYfNjc",
			SampleUsers.Mirai.Id, SampleUsers.ApiSession.Id, SampleUsers.ApiSession.StartedAt.AddHours(8)),
		[typeof(AuthRoutes.SessionView)] = new AuthRoutes.SessionView(SampleUsers.ApiSession.Id, SampleUsers.Mirai.Id,
			SampleUsers.ApiSession.StartedAt, SampleUsers.ApiSession.LastActiveAt.AddHours(8)),
		[typeof(ContentRoutes.AnnounceResponse)] = new ContentRoutes.AnnounceResponse(3),
		[typeof(VersionRoutes.VersionBody)] = new VersionRoutes.VersionBody("1.0.0", "2025.1121.0"),

		[typeof(AuthRoutes.LoginRequest)] = new AuthRoutes.LoginRequest(SampleUsers.Mirai.Value.Name, "Wq7!pL2x9Tzs"),
		[typeof(CreateRoomRequest)] = new CreateRoomRequest("Basil Cup 2026: Semifinal 2", null, false),
		[typeof(UserRequest)] = new UserRequest(SampleUsers.Aki.Id),
		[typeof(MoveRequest)] = new MoveRequest(SampleUsers.PixelFox.Id, 5),
		[typeof(TeamRequest)] = new TeamRequest(SampleUsers.PixelFox.Id, GameTeam.Red),
		[typeof(SizeRequest)] = new SizeRequest(10),
		[typeof(SetRequest)] = new SetRequest(GameTeamType.TeamVs, GameWinCondition.Accuracy, 8),
		[typeof(MapRequest)] = new MapRequest(SampleBeatmaps.Hard.Id, GameMode.Standard),
		[typeof(ModsRequest)] = new ModsRequest(GameMods.Hidden | GameMods.DoubleTime, false),
		[typeof(CountdownRequest)] = new CountdownRequest(10),
		[typeof(PasswordRequest)] = new PasswordRequest("m4x9k2tz"),
		[typeof(NameRequest)] = new NameRequest("Basil Cup 2026: Semifinal 1 (rematch)"),
		[typeof(PrivateRequest)] = new PrivateRequest(true),
		[typeof(UserRoutes.CreateUserRequest)] = new UserRoutes.CreateUserRequest("Lumen", "r7Hk29xPqm4w", "fr", UserPrivileges.Player),
		[typeof(UserRoutes.PatchUserRequest)] = new UserRoutes.PatchUserRequest(null, null,
			"Refereeing the Basil Cup, back at 22:00", true, null, null),
		[typeof(UserRoutes.PasswordRequest)] = new UserRoutes.PasswordRequest("Wq7!pL2x9Tzs", "Hb4#nT8vRk2e", false),
		[typeof(UserRoutes.CloseSessionsRequest)] = new UserRoutes.CloseSessionsRequest(true),
		[typeof(UserRoutes.SilenceRequest)] = new UserRoutes.SilenceRequest(SampleUsers.Now.AddDays(1),
			"Spamming the match chat"),
		[typeof(ChannelRoutes.CreateChannelRequest)] = new ChannelRoutes.CreateChannelRequest(SampleContent.BasilCup.Name,
			SampleContent.BasilCup.Topic, null, null, false, true),
		[typeof(ChannelRoutes.PatchChannelRequest)] = new ChannelRoutes.PatchChannelRequest(SampleContent.OsuTopic, null, null,
			null, null),
		[typeof(ContentRoutes.AnnounceRequest)] = new ContentRoutes.AnnounceRequest(
			"The Basil Cup semifinals start in ten minutes.", [SampleUsers.Aki.Id, SampleUsers.Nimbus.Id, SampleUsers.PixelFox.Id]),
		[typeof(MenuRoutes.FaqRequest)] = new MenuRoutes.FaqRequest(SampleContent.FaqText),
		[typeof(BeatmapRoutes.PatchSetRequest)] = new BeatmapRoutes.PatchSetRequest(null, null, true)
	};

	private static readonly Dictionary<Type, IReadOnlyList<object>> Lists = new()
	{
		[typeof(UserView)] = [.. SearchedUsers.Select(SampleUsers.View)],
		[typeof(SessionView)] = [SampleUsers.StableSession, SampleUsers.ApiSession],
		[typeof(SetView)] = [SampleBeatmaps.AuroraBridge, SampleBeatmaps.MoonlitGarden, SampleBeatmaps.SkylineOverdrive],
		[typeof(RoomView)] = [SampleRooms.Room, SampleRooms.Created.Room],
		[typeof(MatchView)] = SampleRooms.Matches,
		[typeof(ScoreView)] = [SampleRooms.AkiScore],
		[typeof(MatchEntryView)] = [.. SampleRooms.Bundle]
	};

	// The answers where the type alone does not say what the route shows.
	private static readonly Dictionary<string, object?> Answers = new()
	{
		["GET /v1/menu/seasonals"] = SampleContent.Seasonals,
		["POST /v1/users"] = SampleUsers.View(SampleUsers.Lumen),
		["POST /v1/channels"] = SampleContent.BasilCup,
		["PATCH /v1/channels/{name}"] = SampleContent.Osu,
		["POST /v1/beatmapsets"] = SampleBeatmaps.AuroraBridgeDetail,
		["PATCH /v1/beatmapsets/{id}"] = SampleBeatmaps.MoonlitGarden with { Locked = true },
		[RoomRoute + "lock"] = SampleRooms.Room with { Locked = true },
		[RoomRoute + "size"] = SampleRooms.Room with { Slots = [.. SampleRooms.Room.Slots.Select(slot => slot.Index is 9 or 10 ? slot with { Locked = false } : slot)] },
		[RoomRoute + "set"] = SampleRooms.Room with { WinCondition = GameWinCondition.Accuracy },
		[RoomRoute + "name"] = SampleRooms.Room with { Name = "Basil Cup 2026: Semifinal 1 (rematch)" },
		[RoomRoute + "password"] = new RoomPasswordView(SampleRooms.Room, "m4x9k2tz"),
		[RoomRoute + "private"] = SampleRooms.Room with { IsPrivate = true },
		[RoomRoute + "map"] = SampleRooms.Room with { BeatmapId = SampleBeatmaps.Hard.Id },
		[RoomRoute + "mods"] = SampleRooms.Room with { Mods = GameMods.Hidden | GameMods.DoubleTime },
		[RoomRoute + "move"] = SampleRooms.Room with
		{
			Slots = [.. SampleRooms.Room.Slots.Select(slot => slot.Index switch
			{
				4 => slot with { Status = null, Team = null, Player = null },
				5 => slot with { Status = SampleRooms.Room.Slots[3].Status, Team = SampleRooms.Room.Slots[3].Team, Player = SampleRooms.Room.Slots[3].Player },
				_ => slot
			})]
		},
		[RoomRoute + "team"] = SampleRooms.Room with
		{
			Slots = [.. SampleRooms.Room.Slots.Select(slot => slot.Player?.Id == SampleUsers.PixelFox.Id ? slot with { Team = GameTeam.Red } : slot)]
		},
		[RoomRoute + "host"] = SampleRooms.Room with
		{
			Host = SampleUsers.Ref(SampleUsers.Aki),
			Slots = [.. SampleRooms.Room.Slots.Select(slot => slot with { IsHost = slot.Player?.Id == SampleUsers.Aki.Id })]
		},
		[RoomRoute + "clearhost"] = SampleRooms.Room with
		{
			Host = null, Slots = [.. SampleRooms.Room.Slots.Select(slot => slot with { IsHost = false })]
		},
		[RoomRoute + "kick"] = SampleRooms.Room with
		{
			Slots = [.. SampleRooms.Room.Slots.Select(slot => slot.Player?.Id == SampleUsers.PixelFox.Id
				? slot with { Status = null, Team = null, Player = null }
				: slot)]
		},
		[RoomRoute + "unban"] = SampleRooms.Room with { Bans = [SampleUsers.Ref(SampleUsers.TrollVex)] },
		[RoomRoute + "addref"] = SampleRooms.Room with
			{ Referees = [SampleUsers.Ref(SampleUsers.Kuroneko), SampleUsers.Ref(SampleUsers.Lumen)] },
		[RoomRoute + "removeref"] = SampleRooms.Room with { Referees = [] },
		["POST /v1/diagnostics/{category}/{action}"] = new ClearedCachesView(128),
		["GET /v1/diagnostics"] = SampleContent.DiagnosticsAll,
		["GET /v1/diagnostics/{category}"] = SampleContent.DiagnosticsProcess
	};

	// The bodies where the type alone does not say what the route reads.
	private static readonly Dictionary<string, object> Bodies = new()
	{
		[RoomRoute + "ban"] = new UserRequest(SampleUsers.TrollVex.Id),
		[RoomRoute + "kick"] = new UserRequest(SampleUsers.PixelFox.Id),
		[RoomRoute + "unban"] = new UserRequest(SampleUsers.Ghost.Id),
		[RoomRoute + "invite"] = new UserRequest(SampleUsers.Lumen.Id),
		[RoomRoute + "addref"] = new UserRequest(SampleUsers.Lumen.Id),
		[RoomRoute + "removeref"] = new UserRequest(SampleUsers.Kuroneko.Id)
	};

	/// <summary>The data of the success answer of a route.</summary>
	/// <param name="route">The route, as <c>METHOD /v1/path/{id}</c>.</param>
	/// <param name="type">The type the route declares for <c>data</c>.</param>
	/// <param name="isList">Whether the route answers a page of a list of the type.</param>
	public static object Answer(string route, Type type, bool isList)
	{
		if (Answers.TryGetValue(route, out var routed)) return routed!;

		return isList ? Lists.TryGetValue(type, out var list) ? list : throw Missing(route, type) : Single(route, type);
	}

	/// <summary>The JSON body a route reads.</summary>
	public static object Body(string route, Type type)
	{
		return Bodies.TryGetValue(route, out var routed) ? routed : Single(route, type);
	}

	/// <summary>The <c>data</c> of an event of a live route: a list of one or more items when the event carries a list.</summary>
	public static object Event(string route, StreamEvent sent)
	{
		if (sent.Data != typeof(ServerNotice) && Answers.TryGetValue(route, out var routed) && routed is not null)
			return sent.IsList ? new[] { routed } : routed;

		if (!sent.IsList) return Single(route, sent.Data);

		return Lists.TryGetValue(sent.Data, out var list) ? list : new[] { Single(route, sent.Data) };
	}

	/// <summary>What the category of the settings the route names holds, as the body of a change or the answer.</summary>
	public static object SettingsCategory(string category)
	{
		return SettingsCategories.Get(category, SampleContent.Settings);
	}

	/// <summary>Every settings category, by name.</summary>
	public static object AllSettings()
	{
		return SettingsCategories.GetAll(SampleContent.Settings);
	}

	/// <summary>The body of a change of the <c>general</c> settings category: the message of the day.</summary>
	public static JsonObject SettingsChange()
	{
		return new JsonObject { ["motd"] = SampleContent.Motd };
	}

	/// <summary>The example of a path or query parameter, or <see langword="null"/> when it has none.</summary>
	public static JsonNode? Parameter(string method, string pattern, string name)
	{
		var area = pattern.Split('/')[2];
		object? example = name switch
		{
			"offset" => 0,
			"limit" => 25,
			"id" => area switch
			{
				"users" when pattern.EndsWith("/spectate") => SampleUsers.Aki.Id,
				"users" when pattern.EndsWith("/silence") || (method == "DELETE" && pattern.EndsWith("{id}")) =>
					SampleUsers.TrollVex.Id,
				"users" => SampleUsers.Mirai.Id,
				"rooms" or "matches" => SampleRooms.RoomId,
				"beatmapsets" => SampleBeatmaps.MoonlitGarden.Id,
				"beatmaps" => SampleBeatmaps.Insane.Id,
				"scores" => SampleRooms.AkiScore.Id,
				"screenshots" => SampleContent.Screenshots[0].Id,
				_ => null
			},
			"sid" => SampleUsers.ApiSession.Id,
			"otherId" => pattern.Contains("/blocks/") ? SampleUsers.TrollVex.Id : SampleUsers.Aki.Id,
			"entry" => SampleContent.FaqEntry,
			"image" => pattern.Contains("/seasonals/") ? SampleContent.SeasonalImage : SampleContent.BannerImage,
			"category" => area == "settings" ? "general" : method == "POST" ? "caches" : "process",
			"action" => "clear",
			"name" => "%23osu",
			"query" => area switch
			{
				"users" => "rank<5000",
				"rooms" => "creator:Mirai status:open",
				"matches" => "private:no",
				"beatmapsets" => "mode:standard stars>2",
				_ => null
			},
			"beatmap" => SampleBeatmaps.Insane.Id,
			"user" => SampleUsers.Aki.Id,
			"state" => "online",
			"types" => 9,
			"noVideo" => "1",
			"all" => false,
			_ => null
		};
		return example switch
		{
			null => null,
			int number => JsonValue.Create(number),
			long number => JsonValue.Create(number),
			bool flag => JsonValue.Create(flag),
			_ => JsonValue.Create(example.ToString())
		};
	}

	private static object Single(string route, Type type)
	{
		return Singles.TryGetValue(type, out var sample) ? sample : throw Missing(route, type);
	}

	private static InvalidOperationException Missing(string route, Type type)
	{
		return new InvalidOperationException($"The API reference has no example of {type} for {route}; add one to ApiSamples.");
	}
}
