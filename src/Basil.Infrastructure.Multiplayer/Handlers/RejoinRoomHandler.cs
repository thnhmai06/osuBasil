using Basil.Application.Multiplayer.Messages;
using Basil.Application.Multiplayer.Objects;
using Mediator;

namespace Basil.Infrastructure.Multiplayer.Handlers;

internal sealed class RejoinRoomHandler : IRequestHandler<RejoinRoom, RoomJoinResult>
{
	public ValueTask<RoomJoinResult> Handle(RejoinRoom request, CancellationToken ct)
	{
		return new ValueTask<RoomJoinResult>(request.Room.ScopeTo(request.Actor).Members.RejoinAsync());
	}
}
