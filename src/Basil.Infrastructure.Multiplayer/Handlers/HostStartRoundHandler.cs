using Basil.Application.Multiplayer.Messages;
using Basil.Domain.Multiplayer.Room;
using Mediator;

namespace Basil.Infrastructure.Multiplayer.Handlers;

internal sealed class HostStartRoundHandler : IRequestHandler<HostStartRound, RoomActionResult>
{
	public ValueTask<RoomActionResult> Handle(HostStartRound request, CancellationToken ct)
	{
		return new ValueTask<RoomActionResult>(request.Room.ScopeTo(request.Actor).HostControls.StartAsync());
	}
}
