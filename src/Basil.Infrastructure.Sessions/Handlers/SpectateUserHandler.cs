using Basil.Application.Sessions.Messages;
using Basil.Application.Sessions.Objects;
using Basil.Application.Sessions.Registry;
using Basil.Domain.Users;
using Mediator;

namespace Basil.Infrastructure.Sessions.Handlers;

internal sealed class SpectateUserHandler(SessionRegistry registry)
	: IRequestHandler<SpectateUser, (SessionAuthResult Result, UserStatus? Status)>
{
	public ValueTask<(SessionAuthResult Result, UserStatus? Status)> Handle(SpectateUser request,
		CancellationToken ct)
	{
		if (SpectatedClients.Find(registry, request.TargetId) is not { } host)
			return ValueTask.FromResult<(SessionAuthResult, UserStatus?)>((SessionAuthResult.TargetOffline, null));

		var result = host.ScopeTo(request.Actor).Spectate();
		return ValueTask.FromResult<(SessionAuthResult, UserStatus?)>((result,
			result == SessionAuthResult.Ok ? host.Status : null));
	}
}

internal static class SpectatedClients
{
	public static StableSession? Find(SessionRegistry registry, int userId)
	{
		var user = registry.Online.FirstOrDefault(pair => pair.Key.Id == userId && pair.Value.HasPresence);
		return user.Key is null ? null : registry.OpenStableClient(user.Key);
	}
}
