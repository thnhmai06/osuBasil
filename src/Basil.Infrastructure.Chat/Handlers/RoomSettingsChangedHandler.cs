using Basil.Application.Chat.Registry;
using Basil.Application.Multiplayer.Objects.Events;
using Mediator;

namespace Basil.Infrastructure.Chat.Handlers;

internal sealed class RoomSettingsChangedHandler(RoomChannels channels) : INotificationHandler<RoomSettingsChanged>
{
	public ValueTask Handle(RoomSettingsChanged @event, CancellationToken ct)
	{
		if (@event.Change.IsPrivate is not null) channels.Find(@event.Room)?.ReleaseUnreadable();
		return ValueTask.CompletedTask;
	}
}
