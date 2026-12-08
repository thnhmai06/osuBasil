using Basil.Application.Users.Messages;
using Basil.Application.Users.Registry;
using Basil.Domain.Users;
using Mediator;

namespace Basil.Infrastructure.Users.Handlers;

internal sealed class MayUpdateUserHandler(UserRegistry registry) : IRequestHandler<MayUpdateUser, UserActionResult>
{
	public ValueTask<UserActionResult> Handle(MayUpdateUser request, CancellationToken ct)
	{
		return ValueTask.FromResult(registry.ScopeTo(request.Actor, request.TargetId).MayUpdate());
	}
}
