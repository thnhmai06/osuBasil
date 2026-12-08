using Basil.Application.Sessions.Objects;
using Basil.Domain.Users;
using Mediator;
using Session = Basil.Application.Sessions.Objects.Session;

namespace Basil.Application.Sessions.Messages;

/// <summary>Asks for the actor to spectate the player's open osu! client; the answer is <see cref="SessionAuthResult.TargetOffline"/> when the player has none, with the player's in-game status when it succeeds.</summary>
/// <param name="Actor">The connection that spectates.</param>
/// <param name="TargetId">The id of the player to watch.</param>
public sealed record SpectateUser(Session Actor, int TargetId) : IRequest<(SessionAuthResult Result, UserStatus? Status)>;
