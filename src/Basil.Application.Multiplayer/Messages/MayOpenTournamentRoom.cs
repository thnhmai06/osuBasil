using Basil.Application.Multiplayer.Objects;
using Basil.Application.Sessions.Objects;
using Mediator;

namespace Basil.Application.Multiplayer.Messages;

/// <summary>Asks whether a session may open a tournament room at all, so a refused request is not read.</summary>
public sealed record MayOpenTournamentRoom(Session Actor) : IRequest<LobbyResult>;
