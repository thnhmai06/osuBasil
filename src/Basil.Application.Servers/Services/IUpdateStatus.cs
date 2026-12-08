namespace Basil.Application.Servers.Services;

/// <summary>How far the check for a newer release got.</summary>
public enum UpdateState
{
	NotChecked,

	UpToDate,

	Available,

	Skipped,

	Failed
}

/// <summary>What the last check found for Basil.</summary>
public sealed record UpdateReport(
	UpdateState Basil,
	string? BasilVersion);

/// <summary>Reports whether a newer release exists and checks again on request.</summary>
public interface IUpdateStatus
{
	/// <summary>What the last check found.</summary>
	UpdateReport Status { get; }

	/// <summary>When the last check finished, or <see langword="null"/> when none has.</summary>
	DateTimeOffset? LastCheck { get; }

	/// <summary>Checks now and updates <see cref="Status"/>.</summary>
	Task CheckNowAsync(CancellationToken ct = default);
}