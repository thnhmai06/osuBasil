using Basil.Application.Multiplayer.Objects.Events;
using Basil.Application.Sessions.Objects.Events;
using Basil.Application.Users.Objects;
using Basil.Application.Users.Objects.Events;
using Basil.Domain.Sessions;
using Mediator;

namespace Basil.Logging;

internal sealed class LoginLog(ILogger<LoginLog> logger) : INotificationHandler<SessionOpened>
{
	public ValueTask Handle(SessionOpened notification, CancellationToken ct)
	{
		var connection = notification.Session;
		logger.LogInformation("+ login {Type} {User}#{UserId} s:{SessionId}", Name(connection.Type),
			connection.Record.Value.Name, connection.Record.Id, connection.State.Record.Id);
		return ValueTask.CompletedTask;
	}

	internal static string Name(SessionType type)
	{
		return type.ToString().ToLowerInvariant();
	}
}

internal sealed class LogoutLog(ILogger<LogoutLog> logger) : INotificationHandler<SessionClosed>
{
	public ValueTask Handle(SessionClosed notification, CancellationToken ct)
	{
		var connection = notification.Session;
		logger.LogInformation("- logout {Type} {User}#{UserId} s:{SessionId} reason={Reason}",
			LoginLog.Name(connection.Type),
			connection.Record.Value.Name, connection.Record.Id, connection.State.Record.Id, notification.Reason);
		return ValueTask.CompletedTask;
	}
}

internal sealed class RoomOpenedLog(ILogger<RoomOpenedLog> logger) : INotificationHandler<LobbyRoomOpened>
{
	public ValueTask Handle(LobbyRoomOpened notification, CancellationToken ct)
	{
		logger.LogInformation("+ open r{RoomId} {Kind} {Name}", notification.Room.WireId, notification.Room.Kind, notification.Room.Settings.Name);
		return ValueTask.CompletedTask;
	}
}

internal sealed class RoomClosedLog(ILogger<RoomClosedLog> logger) : INotificationHandler<LobbyRoomClosed>
{
	public ValueTask Handle(LobbyRoomClosed notification, CancellationToken ct)
	{
		logger.LogInformation("- close r{RoomId}", notification.Room.WireId);
		return ValueTask.CompletedTask;
	}
}

internal sealed class RoundStartedLog(ILogger<RoundStartedLog> logger) : INotificationHandler<RoomRoundStarted>
{
	public ValueTask Handle(RoomRoundStarted notification, CancellationToken ct)
	{
		logger.LogInformation("▶ round r{RoomId}.{Round} players={PlayerCount}", notification.Room.WireId,
			notification.Round.Index, notification.Players.Count);
		return ValueTask.CompletedTask;
	}
}

internal sealed class RoundEndedLog(ILogger<RoundEndedLog> logger) : INotificationHandler<RoomRoundEnded>
{
	public ValueTask Handle(RoomRoundEnded notification, CancellationToken ct)
	{
		logger.LogInformation("■ end r{RoomId}.{Round}", notification.Room.WireId, notification.Round.Index);
		return ValueTask.CompletedTask;
	}
}

internal sealed class SilenceLog(ILogger<SilenceLog> logger) : INotificationHandler<UserSilenced>
{
	public ValueTask Handle(UserSilenced notification, CancellationToken ct)
	{
		logger.LogInformation("⊘ silence {User}#{UserId} until={Until:yyyy-MM-dd HH:mm}", notification.User.Value.Name,
			notification.User.Id, notification.Until.ToLocalTime());
		return ValueTask.CompletedTask;
	}
}