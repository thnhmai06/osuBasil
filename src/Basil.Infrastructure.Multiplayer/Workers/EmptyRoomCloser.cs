using Basil.Application.Multiplayer.Registry;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Basil.Infrastructure.Multiplayer.Workers;

internal sealed class EmptyRoomCloser(
	Lobby lobby,
	TimeProvider time,
	ILogger<EmptyRoomCloser> logger) : BackgroundService
{
	internal static readonly TimeSpan Period = TimeSpan.FromSeconds(30);

	protected override async Task ExecuteAsync(CancellationToken stoppingToken)
	{
		using var timer = new PeriodicTimer(Period, time);
		while (await timer.WaitForNextTickAsync(stoppingToken))
			try
			{
				var closed = lobby.CloseEmptyRooms();
				if (closed > 0) logger.LogDebug("- close empty rooms count={RoomCount}", closed);
			}
			catch (Exception exception)
			{
				logger.LogError(exception, "✗ fail close empty rooms");
			}
	}
}