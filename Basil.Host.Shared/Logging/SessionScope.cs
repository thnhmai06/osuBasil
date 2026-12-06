using Basil.Application.Sessions.Objects;
using Basil.Domain.Sessions;
using Session = Basil.Application.Sessions.Objects.Session;
using Microsoft.Extensions.Logging;

namespace Basil.Host.Shared.Logging;

/// <summary>The log scope of a session.</summary>
public static class SessionScope
{
	// The names are the scope's own: a scope value replaces a message value of the same name.
	private static readonly Func<ILogger, SessionType, long, int, IDisposable?> Scope =
		LoggerMessage.DefineScope<SessionType, long, int>("{ActorType} session {ActorSessionId} of user {ActorUserId}");

	extension(ILogger logger)
	{
		/// <summary>Marks every log line written until the scope is disposed with the session and its user.</summary>
		public IDisposable? BeginSessionScope(Session session)
		{
			return Scope(logger, session.Type, session.State.Record.Id, session.Record.Id);
		}
	}
}
