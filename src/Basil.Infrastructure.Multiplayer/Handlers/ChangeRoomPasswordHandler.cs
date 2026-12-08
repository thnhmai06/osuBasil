using Basil.Application.Multiplayer.Messages;
using Basil.Domain.Multiplayer.Room;
using Mediator;

namespace Basil.Infrastructure.Multiplayer.Handlers;

internal sealed class ChangeRoomPasswordHandler : IRequestHandler<ChangeRoomPassword, RoomActionResult>
{
	public ValueTask<RoomActionResult> Handle(ChangeRoomPassword request, CancellationToken ct)
	{
		return new ValueTask<RoomActionResult>(
			request.Room.ScopeTo(request.Actor).HostControls.ChangePasswordAsync(request.Password));
	}
}
