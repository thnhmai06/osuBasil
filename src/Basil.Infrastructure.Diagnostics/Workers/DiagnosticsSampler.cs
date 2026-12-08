using Basil.Application.Diagnostics.Services;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Basil.Infrastructure.Diagnostics.Workers;

internal sealed class DiagnosticsSampler(
	IDiagnosticsIntake intake,
	TimeProvider clock,
	ILogger<DiagnosticsSampler> logger) : BackgroundService
{
	protected override async Task ExecuteAsync(CancellationToken stoppingToken)
	{
		using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1), clock);
		try
		{
			do
			{
				try
				{
					// Each sample also measures the load the Gateway sheds by.
					await intake.TakeSampleAsync(stoppingToken);
				}
				catch (Exception exception) when (exception is not OperationCanceledException)
				{
					logger.LogError(exception, "✗ fail diagnostics sample");
				}
			} while (await timer.WaitForNextTickAsync(stoppingToken));
		}
		catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
		{
			// The server is stopping.
		}
	}
}