using Basil.Domain.Game;
using Basil.Domain.Multiplayer.Room;

namespace Basil.Application.Multiplayer.Capabilities.Rooms;

/// <summary>What the osu! client lets a room's host do: change the settings, the mods and the password, lock slots, hand the host on and start the round; the room's managers may do the same.</summary>
public readonly struct ScopedRoomHostControls
{
	private readonly ScopedRoom _scoped;

	internal ScopedRoomHostControls(ScopedRoom scoped)
	{
		_scoped = scoped;
	}

	/// <summary>Gets whether the caller holds the host controls: the host, or one of the managers of the room.</summary>
	public bool MayControl => Require() is null;

	private RoomActionResult? Require()
	{
		return _scoped.Require(RoomPrivileges.Host | _scoped.Managers);
	}

	/// <summary>Changes the room to the settings the client wants.</summary>
	/// <param name="wanted">The full settings wanted.</param>
	public Task<RoomActionResult> ChangeSettingsAsync(WantedRoomSettings wanted)
	{
		return Task.FromResult(Require() ?? _scoped.Room.ChangeSettings(_scoped.Actor, wanted));
	}

	/// <summary>Changes the password of the room; a tournament room always keeps one, and only its staff may change it, not its host.</summary>
	/// <param name="password">The new password.</param>
	public Task<RoomActionResult> ChangePasswordAsync(string password)
	{
		return Task.FromResult((_scoped.Room.Kind is RoomKind.Tournament ? _scoped.Require(_scoped.Managers) : Require()) ??
		                       _scoped.Room.Configure(_scoped.Actor, new RoomSettingsChange(Password: password)));
	}

	/// <summary>Changes the mods of the room; with free mods on, the caller's own mods take the part that is not speed-changing.</summary>
	/// <param name="mods">The mods wanted.</param>
	public Task<RoomActionResult> SetModsAsync(GameMods mods)
	{
		return Task.FromResult(Require() ??
		                       _scoped.Room.Configure(_scoped.Actor, new RoomSettingsChange(Mods: mods)));
	}

	/// <summary>Toggles the lock of one slot.</summary>
	/// <param name="index">The 1-based index of the slot.</param>
	public Task<RoomActionResult> ToggleSlotLockAsync(int index)
	{
		return Task.FromResult(Require() ?? _scoped.Room.ToggleSlotLock(_scoped.Actor, index));
	}

	/// <summary>Hands the host to a player.</summary>
	/// <param name="userId">The id of the new host.</param>
	public async Task<RoomActionResult> TransferHostAsync(int userId)
	{
		if (Require() is { } refusal) return refusal;

		return await _scoped.Room.Context.Users.FindAsync(userId) is { } record
			? _scoped.Room.SetHost(_scoped.Actor.Record, record)
			: RoomActionResult.NotInRoom;
	}

	/// <summary>Starts the round at once.</summary>
	public Task<RoomActionResult> StartAsync()
	{
		return Task.FromResult(Require() ?? _scoped.Room.StartRound());
	}
}
