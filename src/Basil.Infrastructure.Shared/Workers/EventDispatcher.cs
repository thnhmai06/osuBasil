using Basil.Infrastructure.Shared.Events;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Basil.Infrastructure.Shared.Workers;

internal sealed class EventDispatcher(EventQueue queue, ILogger<EventDispatcher> logger) : BackgroundService
{
	protected override async Task ExecuteAsync(CancellationToken stoppingToken)
	{
		try
		{
			await queue.RunAsync(stoppingToken);
		}
		catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
		{
			// The server is stopping.
		}
		catch (Exception exception)
		{
			logger.LogError(exception, "✗ fail event dispatcher");
		}
	}
}
