using Basil.Application.Servers.Messages.Channels;
using Basil.Application.Servers.Objects;
using Mediator;

namespace Basil.Infrastructure.Servers.Handlers.Channels;

internal sealed class MayManageChannelsHandler(Server server) : IRequestHandler<MayManageChannels, ServerActionResult>
{
	public ValueTask<ServerActionResult> Handle(MayManageChannels request, CancellationToken ct)
	{
		return ValueTask.FromResult(server.ScopeTo(request.Actor).Channels.MayManage());
	}
}
