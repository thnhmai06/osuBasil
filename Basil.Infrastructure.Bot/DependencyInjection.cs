using Basil.Application.Shared.Replies;
using Basil.Application.Shared.Settings;
using Basil.Application.Bot.Replies;
using Basil.Infrastructure.Bot.Handlers.Commands;
using Basil.Infrastructure.Bot.Handlers.Commands.Mp;
using Basil.Infrastructure.Bot.Services;
using Basil.Infrastructure.Shared;
using Basil.Infrastructure.Shared.Replies;
using Basil.Infrastructure.Bot.Workers;
using Microsoft.Extensions.DependencyInjection;

namespace Basil.Infrastructure.Bot;

public static class DependencyInjection
{
	extension(IServiceCollection services)
	{
		public IServiceCollection AddBotInfrastructure()
		{
			services.AddReplies<BotReply>("bot", PrefixedReplies.Argument);
			// BasilBot's replies carry the command prefix; this registration wraps the plain catalog.
			services.AddSingleton<IReplies<BotReply>>(sp => new PrefixedReplies(
				sp.GetRequiredService<ReplyCatalog<BotReply>>(), sp.GetRequiredService<ISettingsRepository>()));
			services.AddSingleton<RoomCountdowns>();
			services.AddSingleton<RoomAnnouncements>();
			services.AddSingleton<MpCommands>();
			services.AddSingleton<ChannelCommands>();
			services.AddSingleton<SilenceCommands>();
			services.AddSingleton<ChatCommands>();
			services.AddSingleton<CommandWorker>();
			services.AddHostedService(sp => sp.GetRequiredService<CommandWorker>());
			return services;
		}
	}
}