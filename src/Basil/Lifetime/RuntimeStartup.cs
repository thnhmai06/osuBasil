using Basil.Application.Servers.Objects;

namespace Basil.Lifetime;

internal sealed class RuntimeStartup(Server server, ILogger<RuntimeStartup> logger) : IHostedService
{
	public async Task StartAsync(CancellationToken ct)
	{
		var recovery = await server.RecoverAsync(ct);
		logger.LogInformation("+ open channels count={ChannelCount}", recovery.OpenedChannels);
		if (recovery.BotOnline)
			logger.LogInformation("+ login BasilBot");
		else
			logger.LogWarning("! error BasilBot offline");
		logger.LogInformation("- close unfinished matches count={MatchCount}", recovery.ClosedMatches);
		logger.LogInformation("- close leftover connections count={ConnectionCount}", recovery.ClosedConnections);
	}

	public Task StopAsync(CancellationToken ct)
	{
		return Task.CompletedTask;
	}
}