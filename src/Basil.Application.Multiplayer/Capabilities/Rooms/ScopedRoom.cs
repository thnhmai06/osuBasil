using Basil.Application.Sessions.Objects;
using Basil.Domain.Multiplayer.Room;
using Basil.Domain.Users;
using Room = Basil.Application.Multiplayer.Objects.Rooms.Room;

namespace Basil.Application.Multiplayer.Capabilities.Rooms;

public readonly struct ScopedRoom
{
	private readonly UserPrivileges _global;

	public Session Actor { get; }

	public RoomPrivileges Privileges { get; }

	internal ScopedRoom(Room room, Session actor) : this(room, actor, Snapshot(room, actor))
	{
	}

	private ScopedRoom(Room room, Session actor,
		(UserPrivileges Global, RoomPrivileges Privileges) snapshot)
	{
		Actor = actor;
		Privileges = snapshot.Privileges;
		Room = room;
		_global = snapshot.Global;
		ManagesAnyRoom = _global.Allows(UserPrivileges.Tournament) && room.Kind is RoomKind.Tournament;
	}

	public Room Room { get; }

	public ScopedRoomSlots Slots => new(this);

	public ScopedRoomRounds Rounds => new(this);

	public ScopedRoomSettings Settings => new(this);

	public ScopedRoomAuthority Authority => new(this);

	public ScopedRoomMembers Members => new(this);

	public ScopedRoomHostControls HostControls => new(this);

	/// <summary>Gets the roles that manage this room: its host when normal, its referees and creator when a tournament room.</summary>
	internal RoomPrivileges Managers => Room.State.Managers;

	internal bool ManagesAnyRoom { get; }

	private static (UserPrivileges Global, RoomPrivileges Privileges) Snapshot(Room room, Session actor)
	{
		var global = actor.EffectivePrivileges(room.Context.Clock.GetUtcNow());

		// Managing every tournament room acts with the creator's authority, joined or not; in a normal room the
		// Tournament (and the console) acts with the host's authority without becoming its host. Otherwise a user without
		// the player privilege has no room privileges.
		var privileges = global.Allows(UserPrivileges.Tournament) && room.Kind is RoomKind.Tournament
			? RoomPrivileges.Creator
			: global.Allows(UserPrivileges.Tournament) && room.Kind is RoomKind.Normal
				? RoleGroups(room, actor) | RoomPrivileges.Host
				: global.Allows(UserPrivileges.Player)
					? RoleGroups(room, actor)
					: RoomPrivileges.Viewer;

		return (global, privileges);
	}

	private static RoomPrivileges RoleGroups(Room room, Session actor)
	{
		var privileges = RoomPrivileges.Viewer;

		// Player: seated StableSession
		if (actor is StableSession stable && room.SlotOf(stable) is not null)
			privileges |= RoomPrivileges.Player;

		// Host: reference equals
		if (ReferenceEquals(actor, room.Host))
			privileges |= RoomPrivileges.Host;

		// Referee and Creator exist only in a tournament room.
		if (room.Kind is not RoomKind.Tournament) return privileges;

		// Referee: managed by but not creator
		if (room.IsManagedBy(actor.Record) && !Equals(room.Creator, actor.Record))
			privileges |= RoomPrivileges.Referee;

		// Creator: creator equals
		if (Equals(room.Creator, actor.Record))
			privileges |= RoomPrivileges.Creator;

		return privileges;
	}

	// Succeeds when the caller holds at least one of the allowed roles.
	internal RoomActionResult? Require(RoomPrivileges allowed)
	{
		if ((Privileges & allowed) != 0)
			return null;

		return RoomActionResult.Denied;
	}

	/// <summary>Tells whether the caller holds one of the roles a command asks for; the manager roles it names mean the roles that manage this kind of room, and the player role counts only in a normal room.</summary>
	/// <param name="roles">The roles the command asks for.</param>
	public RoomActionResult MayAct(RoomPrivileges roles)
	{
		var counted = Room.Kind is RoomKind.Tournament ? Managers : Managers | RoomPrivileges.Player;
		return Require(roles & counted) ?? RoomActionResult.Ok;
	}

	public bool CanView => Room.CanBeViewedBy(Actor);

	internal RoomActionResult? RequireJoin()
	{
		return _global.Allows(UserPrivileges.Player)
			? null
			: RoomActionResult.Denied;
	}

	public Task<RoomActionResult> CloseAsync()
	{
		return Task.FromResult(Require(Managers) ?? Room.Close(Actor.Record));
	}
}