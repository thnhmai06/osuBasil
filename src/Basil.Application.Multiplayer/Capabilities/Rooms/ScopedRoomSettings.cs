using Basil.Domain.Multiplayer.Room;

namespace Basil.Application.Multiplayer.Capabilities.Rooms;

public readonly struct ScopedRoomSettings
{
	private readonly ScopedRoom _scoped;

	internal ScopedRoomSettings(ScopedRoom scoped)
	{
		_scoped = scoped;
	}

	public RoomActionResult? RequireConfigure(RoomSettingsChange change)
	{
		return _scoped.Require(_scoped.Managers);
	}

	public Task<RoomActionResult> ConfigureAsync(RoomSettingsChange change)
	{
		return Task.FromResult(RequireConfigure(change) ?? _scoped.Room.Configure(_scoped.Actor, change));
	}

	public Task<RoomActionResult> SetLockedAsync(bool locked)
	{
		return Task.FromResult(_scoped.Require(_scoped.Managers) ??
		                       _scoped.Room.SetLocked(locked));
	}
}