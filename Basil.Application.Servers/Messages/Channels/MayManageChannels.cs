using Basil.Application.Servers.Objects;
using Basil.Application.Sessions.Objects;
using Mediator;

namespace Basil.Application.Servers.Messages.Channels;

/// <summary>Asks whether a session may create or change general channels, so a refused request is not read.</summary>
public sealed record MayManageChannels(Session Actor) : IRequest<ServerActionResult>;
