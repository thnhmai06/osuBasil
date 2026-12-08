using Basil.Application.Servers.Ports;
using Basil.Application.Servers.Services;
using Microsoft.Extensions.Logging;

namespace Basil.Application.Servers.Objects;

/// <summary>Keeps what is known about newer releases of Basil.</summary>
public sealed class UpdateStatus(
	IReleases releases,
	ILogger<UpdateStatus> logger,
	TimeProvider clock) : IUpdateStatus
{
	private readonly Lock _gate = new();
	private DateTimeOffset? _lastCheck;
	private UpdateReport _status = new(UpdateState.NotChecked, null);

	public UpdateReport Status
	{
		get
		{
			lock (_gate)
			{
				return _status;
			}
		}
	}

	public DateTimeOffset? LastCheck
	{
		get
		{
			lock (_gate)
			{
				return _lastCheck;
			}
		}
	}

	public async Task CheckNowAsync(CancellationToken ct = default)
	{
		await CheckAppAsync(ct);
		lock (_gate)
		{
			_lastCheck = clock.GetUtcNow();
		}
	}

	/// <summary>Records that checking was switched off, so the report says so instead of "not checked".</summary>
	public void Skip()
	{
		Set(_ => new UpdateReport(UpdateState.Skipped, null));
	}

	private void Set(Func<UpdateReport, UpdateReport> change)
	{
		lock (_gate)
		{
			_status = change(_status);
		}
	}

	private async Task CheckAppAsync(CancellationToken stoppingToken)
	{
		try
		{
			var latest = await releases.LatestAsync(stoppingToken);
			var available = Version.TryParse(latest.TrimStart('v'), out var tag) &&
			                Version.TryParse(releases.Installed, out var current) &&
			                Normalize(tag) > Normalize(current);
			Set(status => status with
			{
				Basil = available ? UpdateState.Available : UpdateState.UpToDate,
				BasilVersion = available ? latest.TrimStart('v') : null
			});
			if (available) logger.LogWarning("! update basil available={Version}", latest);
			else logger.LogInformation("■ end update check basil=latest");
		}
		catch (Exception exception) when (exception is not OperationCanceledException ||
		                                  !stoppingToken.IsCancellationRequested)
		{
			Set(status => status with { Basil = UpdateState.Failed, BasilVersion = null });
			logger.LogWarning(exception, "! error update check: release feed unreachable");
		}
	}

	// A four-part assembly version and a three-part release tag compare equal when they name the same release.
	private static Version Normalize(Version version)
	{
		return new Version(version.Major, version.Minor, Math.Max(version.Build, 0));
	}
}