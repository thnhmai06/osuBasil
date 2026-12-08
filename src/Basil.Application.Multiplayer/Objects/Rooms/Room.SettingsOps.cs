using Basil.Application.Multiplayer.Objects.Events;
using Basil.Application.Sessions.Objects;
using Basil.Domain.Multiplayer.Room;

namespace Basil.Application.Multiplayer.Objects.Rooms;

public sealed partial class Room
{
	internal RoomActionResult SetLocked(bool locked)
	{
		using (Enter())
		{
			var (outcome, changed) = State.Slots.SetLocked(locked);
			if (changed) Emit(new RoomLockChanged(this, locked));
			return outcome;
		}
	}

	internal RoomActionResult ChangeSettings(Session actor, WantedRoomSettings wanted)
	{
		using (Enter())
		{
			return Configure(actor, State.Settings.ChangeTowards(wanted));
		}
	}

	internal RoomActionResult Configure(Session actor, RoomSettingsChange change)
	{
		using (Enter())
		{
			// A tournament room never has an empty password: asking for none asks for a new random one.
			if (Kind is RoomKind.Tournament && change.Password is { Length: 0 })
				change = change with { Password = RoomPasswords.Generate() };

			var (outcome, changed) = State.Settings.Configure(PlayerOf(actor), change);
			if (changed)
				Emit(new RoomSettingsChanged(this, change with { Password = null },
					change.Password is not null));
			return outcome;
		}
	}
}