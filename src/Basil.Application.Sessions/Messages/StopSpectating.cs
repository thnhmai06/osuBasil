using Mediator;
using Session = Basil.Application.Sessions.Objects.Session;

namespace Basil.Application.Sessions.Messages;

/// <summary>Asks for the actor to stop spectating a player; the answer is whether it was spectating them.</summary>
/// <param name="Actor">The connection that spectates.</param>
/// <param name="TargetId">The id of the player being watched.</param>
public sealed record StopSpectating(Session Actor, int TargetId) : IRequest<bool>;
