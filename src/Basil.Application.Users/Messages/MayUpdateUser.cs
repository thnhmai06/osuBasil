using Basil.Application.Shared.Actors;
using Basil.Domain.Users;
using Mediator;

namespace Basil.Application.Users.Messages;

/// <summary>Asks whether an actor may change an account at all, so a refused change is not read.</summary>
/// <param name="Actor">The actor asking.</param>
/// <param name="TargetId">The id of the account.</param>
public sealed record MayUpdateUser(IActor Actor, int TargetId) : IRequest<UserActionResult>;
