using Basil.Domain.Users;

namespace Basil.Host.Stable.Web;

internal static class OsuWebReplies
{
	public const string SubmissionRefused = "error: no";

	public const string BeatmapChartId = "beatmap";

	public const string BeatmapChartName = "Beatmap Ranking";

	public const string OverallChartId = "overall";

	public const string OverallChartName = "Overall Ranking";

	public const string TooManyRegistrations = "Too many registrations.";

	public static readonly string PasswordLength =
		$"Must be {PasswordRules.MinLength}-{PasswordRules.MaxLength} characters in length.";

	public const string NotRanked = "not ranked";

	public const int MaxErrorFieldLength = 4000;

	public const int DirectPageSize = 100;

	public const int DirectMorePages = 101;

	public const int DirectAllModes = -1;

	public const int DirectAllStatuses = 4;

	public static readonly string[] DirectSortTabs = ["Newest", "Top+Rated", "Most+Played"];
}