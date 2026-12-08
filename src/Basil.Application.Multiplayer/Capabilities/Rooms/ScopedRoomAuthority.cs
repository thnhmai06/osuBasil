using Basil.Application.Multiplayer.Objects;
using Basil.Application.Users;
using Basil.Application.Sessions.Objects;
using Basil.Domain.Multiplayer.Room;

namespace Basil.Application.Multiplayer.Capabilities.Rooms;

public readonly struct ScopedRoomAuthority
{
	private readonly ScopedRoom _scoped;

	internal ScopedRoomAuthority(ScopedRoom scoped)
	{
		_scoped = scoped;
	}

	// Managers reach a normal room's refusal; a tournament room's referee list is the creator's alone.
	private RoomActionResult? RequireRefereeList()
	{
		return _scoped.Require(_scoped.Managers) ??
		       (_scoped.Room.Kind is RoomKind.Tournament ? _scoped.Require(RoomPrivileges.Creator) : null);
	}

	public async Task<RoomTargetResult> AddRefereeAsync(int userId)
	{
		if (RequireRefereeList() is not null) return RoomTargetResult.Denied;
		return await _scoped.Room.Context.Users.FindAsync(userId) is { } record
			? RoomTargetResults.Of(_scoped.Room.AddReferee(_scoped.Actor.Record, record))
			: RoomTargetResult.NotFound;
	}

	public async Task<RoomTargetResult> RemoveRefereeAsync(int userId)
	{
		if (RequireRefereeList() is not null) return RoomTargetResult.Denied;
		return await _scoped.Room.Context.Users.FindAsync(userId) is { } record
			? RoomTargetResults.Of(_scoped.Room.RemoveReferee(_scoped.Actor.Record, record))
			: RoomTargetResult.NotFound;
	}

	public async Task<RoomActionResult> SetHostAsync(int? userId)
	{
		if (_scoped.Require(_scoped.Managers) is { } refusal) return refusal;
		if (userId is not { } id) return _scoped.Room.SetHost(_scoped.Actor.Record, null);

		return await _scoped.Room.Context.Users.FindAsync(id) is { } record
			? _scoped.Room.SetHost(_scoped.Actor.Record, record)
			: RoomActionResult.NotInRoom;
	}
}