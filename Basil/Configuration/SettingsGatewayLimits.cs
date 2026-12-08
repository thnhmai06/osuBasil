using Basil.Application.Shared.Settings;
using Basil.Gateway.Limits;

namespace Basil.Configuration;

public sealed class SettingsGatewayLimits(ISettingsRepository settings)
{
	private (ServerSettings.RateLimitSettings Source, GatewayLimits Limits)? _cached;

	public GatewayLimits Current()
	{
		var source = settings.Current.RateLimits;
		if (_cached is { } cached && ReferenceEquals(cached.Source, source)) return cached.Limits;
		var admission = source.Admission;
		var limits = new GatewayLimits
		{
			Poll = source.Poll,
			Windows = source.Windows,
			Allowances = source.Allowances,
			InteractiveConcurrency = admission.InteractiveConcurrency,
			ListingConcurrency = admission.ListingConcurrency,
			UploadConcurrency = admission.UploadConcurrency,
			LiveConcurrency = admission.LiveConcurrency,
			ScoresConcurrency = admission.ScoresConcurrency,
			AssetConcurrency = admission.AssetConcurrency,
			HardShedAbove = admission.HardShedAbove,
			BusyRetryAfter = admission.BusyRetryAfter
		};
		_cached = (source, limits);
		return limits;
	}
}