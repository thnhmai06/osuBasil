using Basil.Application.Shared.Settings;
using Basil.Domain.Users;
using Basil.Gateway.Admission;

namespace Basil.Gateway.Limits;

public sealed record GatewayLimits
{
	public ServerSettings.Limit Poll { get; init; } = new(1200, TimeSpan.FromMinutes(1));

	/// <summary>The window of each per-user allowance but the poll.</summary>
	public ServerSettings.WindowSettings Windows { get; init; } = new();

	/// <summary>The counts of each privilege for each per-user allowance but the poll.</summary>
	public ServerSettings.AllowanceSettings Allowances { get; init; } = new();

	public int InteractiveConcurrency { get; init; } = 256;

	public int ListingConcurrency { get; init; } = 32;

	public int UploadConcurrency { get; init; } = 8;

	public int LiveConcurrency { get; init; } = 1024;

	public int ScoresConcurrency { get; init; } = 32;

	public int AssetConcurrency { get; init; } = 64;

	/// <summary>The one load from which every class of work is refused and the server reports itself shedding.</summary>
	public double HardShedAbove { get; init; } = 0.9;

	public TimeSpan BusyRetryAfter { get; init; } = TimeSpan.FromSeconds(5);

	/// <summary>The allowance a kind of work is counted against.</summary>
	public static Allowance AllowanceOf(WorkClass workClass)
	{
		return workClass switch
		{
			WorkClass.Poll => Allowance.Poll,
			WorkClass.Listing or WorkClass.Scores => Allowance.Reads,
			WorkClass.Upload => Allowance.Uploads,
			WorkClass.Live => Allowance.Streams,
			_ => Allowance.Actions
		};
	}

	/// <summary>The window an allowance is counted over.</summary>
	public TimeSpan WindowOf(Allowance allowance)
	{
		return allowance switch
		{
			Allowance.Poll => Poll.Window,
			Allowance.Reads => Windows.Reads,
			Allowance.Uploads => Windows.Uploads,
			Allowance.Streams => Windows.Streams,
			_ => Windows.Actions
		};
	}

	/// <summary>The count an allowance gives an account holding the privileges; 0 is unlimited.</summary>
	public int CountOf(Allowance allowance, UserPrivileges held)
	{
		return allowance switch
		{
			Allowance.Poll => Poll.Count,
			Allowance.Reads => Allowances.CountOf(held, static a => a.Reads),
			Allowance.Uploads => Allowances.CountOf(held, static a => a.UploadRequests),
			Allowance.Streams => Allowances.CountOf(held, static a => a.StreamsOpened),
			_ => Allowances.CountOf(held, static a => a.Actions)
		};
	}

	/// <summary>The streams an account holding the privileges may have open at once; 0 is unlimited.</summary>
	public int StreamsOpenOf(UserPrivileges held)
	{
		return Allowances.CountOf(held, static a => a.StreamsOpen);
	}

	/// <summary>The bytes an account holding the privileges may upload in an hour; 0 is unlimited.</summary>
	public long UploadBytesPerHourOf(UserPrivileges held)
	{
		return Allowances.CountOf(held, static a => a.UploadBytesPerHour);
	}

	public int ConcurrencyOf(WorkClass workClass)
	{
		return workClass switch
		{
			WorkClass.Listing => ListingConcurrency,
			WorkClass.Upload => UploadConcurrency,
			WorkClass.Live => LiveConcurrency,
			WorkClass.Asset => AssetConcurrency,
			WorkClass.Scores => ScoresConcurrency,
			// A poll shares the cap of interactive work; the two are counted apart.
			_ => InteractiveConcurrency
		};
	}

	public bool Sheds(double load)
	{
		return load >= HardShedAbove;
	}

	public AdmissionHealth HealthAt(double load)
	{
		return Sheds(load) ? AdmissionHealth.Shedding : AdmissionHealth.Healthy;
	}
}
