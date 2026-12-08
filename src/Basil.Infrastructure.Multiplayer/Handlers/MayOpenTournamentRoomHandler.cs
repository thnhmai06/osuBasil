using Basil.Application.Multiplayer.Messages;
using Basil.Application.Multiplayer.Objects;
using Basil.Application.Multiplayer.Registry;
using Mediator;

namespace Basil.Infrastructure.Multiplayer.Handlers;

internal sealed class MayOpenTournamentRoomHandler(Lobby lobby) : IRequestHandler<MayOpenTournamentRoom, LobbyResult>
{
	public ValueTask<LobbyResult> Handle(MayOpenTournamentRoom request, CancellationToken ct)
	{
		return ValueTask.FromResult(lobby.ScopeTo(request.Actor).MayOpenTournamentRoom());
	}
}
