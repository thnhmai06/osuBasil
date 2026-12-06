using Basil.Application.Sessions.Messages;
using Basil.Application.Sessions.Registry;
using Mediator;

namespace Basil.Infrastructure.Sessions.Handlers;

internal sealed class StopSpectatingHandler(SessionRegistry registry) : IRequestHandler<StopSpectating, bool>
{
	public ValueTask<bool> Handle(StopSpectating request, CancellationToken ct)
	{
		return ValueTask.FromResult(SpectatedClients.Find(registry, request.TargetId) is { } host &&
		                            host.ScopeTo(request.Actor).StopSpectating());
	}
}
