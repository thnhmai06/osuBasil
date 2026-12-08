using Basil.Application.Multiplayer.Objects.Events;
using Basil.Application.Sessions.Objects;
using Basil.Domain.Multiplayer.Room;
using Basil.Domain.Users;

namespace Basil.Application.Multiplayer.Objects.Rooms;

public sealed partial class Room
{
	internal (RoomActionResult Outcome, RoomSlot? Slot) Seat(StableSession player)
	{
		var added = _seats.TryAdd(player.Record, player);
		var seat = State.Slots.Seat(player.Record);
		if (seat.Slot is null && added) Unseat(player.Record);
		return seat;
	}

	internal RoomJoinResult TakeSeat(StableSession player, StableSession? stale)
	{
		if (stale is not null) return ReplaceSeat(player, stale);

		var hadHost = State.Members.Host is not null;
		var (outcome, slot) = Seat(player);
		if (slot is null) return RoomJoinResults.Of(outcome);

		MarkOccupied();
		Emit(new RoomPlayerJoined(this, player, slot.Index, null, null));
		// A room without a host hands it to the player who takes a seat.
		if (!hadHost) Emit(new RoomHostChanged(this, player.Record, player));
		return RoomJoinResult.Ok;
	}

	public bool Involves(Session connection, UserPrivileges privileges)
	{
		return State.Involves(connection.Record, privileges);
	}

	public bool CanBeViewedBy(Session actor)
	{
		return State.CanBeViewedBy(actor.Record, actor.EffectivePrivileges(Now));
	}

	/// <summary>Gets whether a connection may read the room's chat: the people in a normal room, everyone in a public tournament room, only the people in a private one.</summary>
	public bool CanBeViewedBy(Session connection, UserPrivileges privileges)
	{
		return State.CanBeViewedBy(connection.Record, privileges);
	}

	/// <summary>Gets whether a connection may write in the room's chat: the people in a normal room; in a tournament room its players, referees and creator, and tournament staff, from any client.</summary>
	public bool MayChat(Session connection, UserPrivileges privileges)
	{
		if (Kind is RoomKind.Normal) return State.Involves(connection.Record, privileges);

		var moderator = State.Members.Find(connection.Record)?.Has(RoomPrivileges.Moderators) is true &&
		                privileges.Allows(UserPrivileges.Player);
		return moderator || State.Slots.Find(connection.Record) is not null ||
		       privileges.Allows(UserPrivileges.Tournament);
	}

	private RoomActionResult LeaveSeat(StableSession actor)
	{
		if (Seated(actor) is not { } record) return RoomActionResult.NotInRoom;

		var wasHost = ReferenceEquals(Host, actor);
		var (outcome, slot, progress) = State.Slots.Leave(record, Now);
		if (outcome is not RoomActionResult.Ok) return outcome;

		Unseat(record);
		Emit(new RoomPlayerLeft(this, actor, slot, Host, progress));
		if (wasHost && Host is { } next) Emit(new RoomHostChanged(this, record, next));
		if (progress is { Completed: true }) SettleRound();
		ReportIfEmpty();
		return RoomActionResult.Ok;
	}

	internal void Vacate(StableSession player)
	{
		if (Seated(player) is not { } record) return;

		State.Slots.Leave(record, Now);
		Unseat(record);
	}

	internal Room? RoomOf(StableSession player)
	{
		return Context.Lobby.RoomOf(player);
	}

	internal void MarkOccupied()
	{
		Context.Lobby.Occupied(this);
	}

	internal void ReportIfEmpty()
	{
		if (!Slots.Any(slot => slot.Player is not null)) Context.Lobby.Emptied(this);
	}

	private RoomJoinResult ReplaceSeat(StableSession player, StableSession stale)
	{
		var (outcome, slot, progress) = State.Slots.Reseat(player.Record, Now);
		if (outcome is not RoomActionResult.Ok) return RoomJoinResults.Of(outcome);

		_seats[player.Record] = player;
		MarkOccupied();
		Emit(new RoomPlayerJoined(this, player, slot, stale, progress));
		if (progress is { Completed: true }) SettleRound();
		return RoomJoinResult.Ok;
	}
}