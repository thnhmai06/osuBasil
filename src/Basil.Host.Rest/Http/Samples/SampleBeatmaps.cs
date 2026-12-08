using Basil.Domain.Beatmaps;
using Basil.Domain.Game;
using Basil.Host.Shared.Views;
using Basil.Shared.Structures.Cryptography;

namespace Basil.Host.Rest.Http.Samples;

/// <summary>The fictional beatmapsets and beatmaps of the sample world.</summary>
internal static class SampleBeatmaps
{
	public static readonly SetView MoonlitGarden = new(1827431, "Tsukiyo Quartet", "Moonlit Garden", "Sayuri",
		BeatmapsetStatus.Ranked, true, false, false, At(2025, 9, 12, 10, 22, 41), At(2025, 11, 3, 8, 15, 9));

	public static readonly SetView SkylineOverdrive = new(1693052, "NOVA CIRCUIT", "Skyline Overdrive", "Ikaros_Wing",
		BeatmapsetStatus.Loved, true, false, true, At(2025, 6, 2, 17, 4, 55), At(2025, 8, 21, 12, 40, 18));

	/// <summary>The beatmapset the upload example creates.</summary>
	public static readonly SetView AuroraBridge = new(1842077, "Hoshizora Orchestra", "Aurora Bridge", "Sayuri",
		BeatmapsetStatus.Pending, true, false, false, At(2025, 12, 31, 23, 48, 3), At(2025, 12, 31, 23, 48, 3));

	public static readonly string NormalHash = new Md5Hash("5d2b8e41c7a09f36b1e4d8a2c6f07391").HashValue;

	public static readonly string HardHash = new Md5Hash("a1d4c7e0f39b2586d1e4a7c0b3f69258").HashValue;

	/// <summary>The beatmap the sample room plays.</summary>
	public static readonly string InsaneHash = new Md5Hash("7f3c9a1e5b8d42e6a0c1f9d3b6e8a407").HashValue;

	public const double InsaneLengthSeconds = 214;

	public const int InsaneMaxCombo = 742;

	public static readonly BeatmapView Normal = Map(3851002, "Normal", 2.31, 168, 6, 3.5, 4, 3, 214);

	public static readonly BeatmapView Hard = Map(3851003, "Hard", 4.62, 168, 8, 4, 7.5, 6, 214);

	public static readonly BeatmapView Insane = Map(3851004, "Insane", 5.71, 168, 9, 4, 8.5, 6.5, InsaneLengthSeconds);

	public static readonly SetDetailView MoonlitGardenDetail = new(MoonlitGarden, [Normal, Hard, Insane]);

	public static readonly SetDetailView AuroraBridgeDetail = new(AuroraBridge,
		[Map(3862001, "Normal", 2.08, 140, 6, 4, 5, 4, 187)]);

	/// <summary>The beatmap as <c>GET /v1/beatmaps/{id}</c> answers: with the beatmapset it belongs to.</summary>
	public static readonly BeatmapView InsaneWithSet = Insane with { Set = MoonlitGarden };

	public static string HashOf(int beatmapId)
	{
		return beatmapId switch
		{
			3851002 => NormalHash,
			3851003 => HardHash,
			3851004 => InsaneHash,
			_ => throw new ArgumentOutOfRangeException(nameof(beatmapId), beatmapId, "The sample world has no such beatmap.")
		};
	}

	private static BeatmapView Map(int id, string version, double stars, double bpm, double ar, double cs, double od,
		double hp, double length)
	{
		return new BeatmapView(id, version, GameMode.Standard, stars, bpm, ar, cs, od, hp, length, true, false, null);
	}

	private static DateTimeOffset At(int year, int month, int day, int hour, int minute, int second)
	{
		return new DateTimeOffset(year, month, day, hour, minute, second, TimeSpan.Zero);
	}
}
