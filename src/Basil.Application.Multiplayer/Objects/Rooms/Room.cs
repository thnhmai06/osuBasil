using System.Collections.Concurrent;
using Basil.Application.Multiplayer.Capabilities.Rooms;
using Basil.Application.Multiplayer.Objects.Events;
using Basil.Application.Sessions.Objects;
using Basil.Domain.Multiplayer.Room;
using Basil.Domain.Users;
using DomainRoom = Basil.Domain.Multiplayer.Room.Room;
using MatchData = Basil.Domain.Multiplayer.Report.Matches.MatchData;
using MatchRecord = Basil.Domain.Multiplayer.Report.Matches.MatchRecord;
using MatchSettings = Basil.Domain.Multiplayer.Report.Matches.MatchSettings;

namespace Basil.Application.Multiplayer.Objects.Rooms;

public sealed partial class Room : IEquatable<Room>
{
	private readonly Lock _lock = new();
	private readonly ConcurrentDictionary<UserRecord, StableSession> _seats = new();

	private ITimer? _timer;
	private RoundSettlement? _timerSettlement;

	internal Room(int wireId, RoomKind kind, MatchData data, MatchRecord? match, MatchSettings settings,
		RoomContext context, string password = "")
	{
		WireId = wireId;
		State = new DomainRoom(kind, data, match, settings, password);
		Members = new RoomMembers(State.Members.Banned);
		Context = context;
	}

	internal RoomContext Context { get; }

	public DomainRoom State { get; }

	public RoomKind Kind => State.Kind;

	/// <summary>Gets the recorded match of a tournament room, or <see langword="null"/> for a normal room.</summary>
	public MatchRecord? Match => State.Match;

	/// <summary>Gets the number that names a tournament room on every surface a user sees: the id of its match; <see langword="null"/> for a normal room, which has none.</summary>
	public int? MatchId => Match?.Id;

	/// <summary>Gets the number the osu! client sees on its wire; it is reused after the room closes, so only the osu! host and the operator surfaces use it.</summary>
	public int WireId { get; }

	public RoomSlots Slots => State.Slots;

	public RoomSettings Settings => State.Settings;

	public UserRecord Creator => State.Members.Creator.Record;

	public IReadOnlyCollection<UserRecord> Referees => [.. State.Members.Referees.Select(referee => referee.Record)];

	public RoomMembers Members { get; }

	public RoomRounds Rounds => State.Rounds;

	public bool IsClosed => State.IsClosed;

	public StableSession? Host => State.Members.Host is { } host ? SessionOf(host.Record) : null;

	public IEnumerable<StableSession> Players => Slots.Select(PlayerAt).OfType<StableSession>();

	internal DateTimeOffset? EmptySince { get; set; }

	internal bool ClosingWarned { get; set; }

	private DateTimeOffset Now => Context.Clock.GetUtcNow();

	public bool Equals(Room? other)
	{
		// A wire id is unique among open rooms, so one room object per wire id is alive at a time.
		return ReferenceEquals(this, other);
	}

	public bool IsManagedBy(UserRecord user)
	{
		return State.Members.Find(user)?.Has(RoomPrivileges.Moderators) is true;
	}

	public StableSession? SessionOf(UserRecord user)
	{
		return _seats.GetValueOrDefault(user);
	}

	public StableSession? PlayerAt(RoomSlot slot)
	{
		return slot.Player is { } player ? SessionOf(player) : null;
	}

	public RoomSlot? SlotOf(StableSession player)
	{
		return Seated(player) is { } record ? Slots.Find(record) : null;
	}

	public ScopedRoom ScopeTo(Session actor)
	{
		return new ScopedRoom(this, actor);
	}

	internal Lock.Scope Enter()
	{
		var scope = _lock.EnterScope();
		DropUnloadedPlayers();
		return scope;
	}

	internal void MarkClosed()
	{
		State.Close(Now);
	}

	private UserRecord? Seated(StableSession player)
	{
		return _seats.TryGetValue(player.Record, out var current) && ReferenceEquals(current, player)
			? player.Record
			: null;
	}

	private UserRecord? PlayerOf(Session actor)
	{
		return actor is StableSession stable ? Seated(stable) : null;
	}

	private StableSession? Unseat(UserRecord user)
	{
		return _seats.TryRemove(user, out var session) ? session : null;
	}

	private void Emit(RoomEvent @event)
	{
		Context.Events.Publish(@event);
	}

	public override bool Equals(object? obj)
	{
		return obj is Room other && Equals(other);
	}

	public override int GetHashCode()
	{
		return WireId;
	}
}