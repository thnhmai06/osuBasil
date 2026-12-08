using Basil.Application.Shared.Settings;
using Basil.Domain.Game;
using Basil.Domain.Spectating;
using Basil.Domain.Users;
using Basil.Host.Rest.Sse;
using Basil.Host.Shared.Views;

namespace Basil.Host.Rest.Http.Samples;

/// <summary>The channels, help entries, menu pictures, settings, live-stream payloads and diagnostics of the sample world.</summary>
internal static class SampleContent
{
	public const string Motd = "Basil Cup 2026 semifinals start at 21:00 UTC. Good luck to every player!";

	public const string OsuTopic = "Welcome to Basil. Be kind and read the FAQ.";

	public const string FaqEntry = "rules";

	public const string FaqText = "Be respectful. No cheating, no multi-accounting and no spam.";

	public const string BannerImage = "basil-cup-2026.png";

	public const string SeasonalImage = "winter-2025-1.jpg";

	public static readonly ServerSettings Settings = new()
		{ General = new ServerSettings.GeneralSettings { Motd = Motd } };

	public static readonly ChannelView Osu = new("#osu", OsuTopic, UserPrivileges.None, UserPrivileges.None, true, true);

	public static readonly ChannelView Announce = new("#announce", "Announcements from the staff.", UserPrivileges.None,
		UserPrivileges.Moderator, true, true);

	public static readonly ChannelView Staff = new("#staff", "Moderators only.", UserPrivileges.Moderator,
		UserPrivileges.Moderator, false, false);

	public static readonly ChannelView BasilCup = new("#basil-cup", "Basil Cup 2026 match talk.", UserPrivileges.None,
		UserPrivileges.None, false, true);

	public static readonly IReadOnlyList<string> FaqEntries =
		[FaqEntry, "multiplayer:tournament-rooms", "multiplayer:referee-commands", "help:getting-started"];

	public static readonly BannerView Banner = new(BannerImage, "https://basil.example/events/basil-cup-2026",
		SampleUsers.Now.AddDays(-12), SampleUsers.Now.AddDays(14), true);

	public static readonly BannerView OldBanner = new("autumn-open-2025.png", "https://basil.example/events/autumn-open-2025",
		SampleUsers.Now.AddDays(-80), SampleUsers.Now.AddDays(-50), false);

	public static readonly IconView Icon = new("basil-icon.png", "https://basil.example/events/basil-cup-2026");

	public static readonly IReadOnlyList<string> Seasonals = [SeasonalImage, "winter-2025-2.jpg"];

	public static readonly IReadOnlyList<ScreenshotView> Screenshots = [new("k3b9x1q8.jpg"), new("m7p2d5w0.png")];

	public static readonly SpectateSnapshotView SpectateSnapshot = new(
		new SpectatedUserView(SampleUsers.Aki.Id, SampleUsers.Aki.Value.Name, CountryOf(SampleUsers.Aki)), Status());

	public static readonly SpectateReplayView SpectateReplay = new(SpectatorAction.Standard, 12,
		[
			new object[] { 1, 0, 341.5f, 208f, 22140 }, new object[] { 1, 0, 352.25f, 221f, 22156 },
			new object[] { 0, 0, 366f, 233.5f, 22172 }
		],
		new SpectateScoreView(22156, 1884302, 128, 128, 109, 3, 0, 0, 0, 0, 192));

	/// <summary>What the stream of every category sends: the categories the sampler fills.</summary>
	public static readonly IReadOnlyDictionary<string, object> DiagnosticsAll = new Dictionary<string, object>
	{
		["process"] = ProcessSample(),
		["gc"] = new
		{
			heapBytes = 118_562_816L, generations = new[] { 4_194_304L, 11_534_336L, 94_371_840L },
			collections = new[] { 1204, 311, 42 }, pauseMilliseconds = 1873.4, allocatedBytesPerSecond = 6_291_456L
		},
		["threadpool"] = new { threads = 14, pendingWorkItems = 0L, completedPerSecond = 842L },
		["runtime"] = new
		{
			version = ".NET 11.0.0", os = "Linux 6.18.65 #1 SMP", build = "1.0.0.0", uptimeSeconds = 273_940L, cpus = 8,
			logsDropped = 0L, environment = "Production"
		},
		["exceptions"] = new
			{ perSecond = 0.0, total = 17L, recent = new[] { "OperationCanceledException", "IOException" } },
		["http"] = new Dictionary<string, object>
		{
			["api"] = new
			{
				requestsPerSecond = 14.0, p50Milliseconds = 3.1, p95Milliseconds = 18.4, p99Milliseconds = 41.2,
				statuses = new Dictionary<string, int> { ["2xx"] = 13, ["4xx"] = 1 }
			}
		},
		["stable"] = new { requestsPerSecond = 62.0, p50Milliseconds = 0.8, p95Milliseconds = 4.2, p99Milliseconds = 9.7 },
		["irc"] = new { requestsPerSecond = 3.0, p50Milliseconds = 0.4, p95Milliseconds = 1.9, p99Milliseconds = 3.3 },
		["admissionDenied"] = new Dictionary<string, long> { ["listing/rate"] = 4, ["upload/concurrency"] = 1 }
	};

	/// <summary>What the stream of one category sends.</summary>
	public static readonly object DiagnosticsProcess = ProcessSample();

	private static object ProcessSample()
	{
		return new
		{
			cpuPercent = 7.42, workingSetBytes = 412_139_520L, privateMemoryBytes = 536_870_912L, handles = 612, threads = 31
		};
	}

	private static SpectatedStatusView Status()
	{
		return new SpectatedStatusView(UserActivity.Multiplaying, "Tsukiyo Quartet - Moonlit Garden [Insane]",
			SampleBeatmaps.Insane.Id, GameMods.DoubleTime, GameMode.Standard);
	}

	public static SpectatedStatusView SpectateActivity { get; } = Status();

	private static string CountryOf(UserRecord user)
	{
		return UserView.Of(new Basil.Application.Users.Messages.UserStanding(user, user.Value.Privileges, null)).Country;
	}
}
