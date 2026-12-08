using System.Collections.Concurrent;
using Basil.Application.Multiplayer.Capabilities;
using Basil.Application.Multiplayer.Objects;
using Basil.Application.Multiplayer.Objects.Events;
using Basil.Application.Multiplayer.Objects.Rooms;
using Basil.Application.Multiplayer.Persistence;
using Basil.Application.Scores.Objects;
using Basil.Application.Shared.Paging;
using Basil.Application.Shared.Settings;
using Basil.Application.Sessions.Objects;
using Basil.Domain.Multiplayer.Report.Matches;
using Basil.Domain.Multiplayer.Room;
using Basil.Domain.Scores;
using Basil.Domain.Users;
using Basil.Shared.Structures.Cryptography;
using Basil.Shared.Structures.Data;
using Room = Basil.Application.Multiplayer.Objects.Rooms.Room;

namespace Basil.Application.Multiplayer.Registry;

public sealed class Lobby : IRoomLobbyPort, IScoreBeatmapAcceptance
{
	private const int MaxRoomId = ushort.MaxValue;

	public static readonly TimeSpan EmptyRoomTimeout = TimeSpan.FromMinutes(15);

	public static readonly TimeSpan EmptyRoomWarningBefore = TimeSpan.FromMinutes(5);

	private readonly Dictionary<StableSession, Room> _claims = [];

	private readonly HashSet<int> _reserved = [];
	private readonly ConcurrentDictionary<int, Room> _rooms = new();
	private readonly Lock _sync = new();
	private readonly ConcurrentSet<StableSession> _watchers = [];

	internal Lobby(LobbyContext context)
	{
		Context = context;
	}

	internal LobbyContext Context { get; }

	public IReadOnlyDictionary<int, Room> Rooms => _rooms;

	public IReadOnlySet<StableSession> Watchers => _watchers;

	internal ConcurrentSet<StableSession> MutableWatchers => _watchers;

	/// <summary>Gets the rooms the lobby shows to its watchers: the open normal rooms; a tournament room is never listed.</summary>
	public IEnumerable<Room> ListedRooms => _rooms.Values.Where(room => room is { IsClosed: false, Kind: RoomKind.Normal });

	/// <summary>Gets the lobby watchers who are told about changes of a room: none when the room is a tournament room.</summary>
	/// <param name="room">The room.</param>
	public IReadOnlyCollection<StableSession> WatchersOf(Room room)
	{
		return room.Kind is RoomKind.Tournament ? [] : _watchers;
	}

	Room? IRoomLobbyPort.RoomOf(StableSession player)
	{
		return RoomOf(player);
	}

	void IRoomLobbyPort.Occupied(Room room)
	{
		Occupied(room);
	}

	void IRoomLobbyPort.Emptied(Room room)
	{
		Emptied(room);
	}

	void IRoomLobbyPort.Close(Room room, UserRecord? actor, bool serverStopped)
	{
		Close(room, actor, serverStopped);
	}

	bool IRoomLobbyPort.TryClaim(StableSession player, Room room)
	{
		return TryClaim(player, room);
	}

	void IRoomLobbyPort.Release(StableSession player, Room room)
	{
		Release(player, room);
	}

	bool IScoreBeatmapAcceptance.AcceptsUnknown(UserRecord player, Md5Hash beatmap)
	{
		return _rooms.Any(pair => pair.Value.AwaitsScore(player, beatmap));
	}

	/// <summary>Finds an open tournament room by the id of its match; a normal room has none.</summary>
	/// <param name="matchId">The id of the match.</param>
	public Room? Find(int matchId)
	{
		// ponytail: scans every room; add a match index if room counts grow large.
		return _rooms.Values.FirstOrDefault(room => room.MatchId == matchId && !room.IsClosed);
	}

	/// <summary>Finds an open room by the number the osu! client sees on its wire.</summary>
	/// <param name="wireId">The room number of the osu! client.</param>
	public Room? FindByWireId(int wireId)
	{
		return _rooms.TryGetValue(wireId, out var room) && !room.IsClosed ? room : null;
	}

	public Room? RoomOf(StableSession player)
	{
		// ponytail: scans every room; add a player index if room counts grow large.
		return _rooms.Select(pair => pair.Value).FirstOrDefault(room => room.SlotOf(player) is not null);
	}

	/// <summary>Hands a submitted score to the room the player is playing in; rooms the player is not in ignore it.</summary>
	internal void ReceiveScore(ScoreRecord score, UserRecord player)
	{
		foreach (var room in _rooms.Values)
			room.ReceiveScore(score, player);
	}

	internal int? Reserve()
	{
		using var scope = _sync.EnterScope();
		if (_rooms.Count + _reserved.Count >= MaxRoomId) return null;

		for (var id = 1; id <= MaxRoomId; id++)
		{
			if (_rooms.Values.Any(room => room.WireId == id) || !_reserved.Add(id)) continue;
			return id;
		}

		return null;
	}

	internal bool TryClaim(StableSession player, Room room)
	{
		using var scope = _sync.EnterScope();
		return _claims.TryAdd(player, room) || ReferenceEquals(_claims[player], room);
	}

	internal void Release(StableSession player, Room room)
	{
		using var scope = _sync.EnterScope();
		if (_claims.TryGetValue(player, out var claimed) && ReferenceEquals(claimed, room)) _claims.Remove(player);
	}

	internal void Release(int id)
	{
		using var scope = _sync.EnterScope();
		_reserved.Remove(id);
	}

	internal void Add(Room room)
	{
		using var scope = _sync.EnterScope();
		_rooms[room.WireId] = room;
		_reserved.Remove(room.WireId);
	}

	internal bool Remove(Room room)
	{
		return _rooms.TryRemove(new KeyValuePair<int, Room>(room.WireId, room));
	}

	internal Lock.Scope Enter()
	{
		return _sync.EnterScope();
	}

	public ScopedLobby ScopeTo(Session actor)
	{
		return new ScopedLobby(this, actor);
	}

	public void Unwatch(StableSession connection)
	{
		if (MutableWatchers.Remove(connection)) Context.Events.Publish(new LobbyWatcherLeft(connection));
	}

	internal static void Occupied(Room room)
	{
		RoomOccupied(room);
	}

	internal void Emptied(Room room)
	{
		// A normal room is freed at once when its last player leaves; a tournament room waits out the empty clock.
		if (room.Kind is RoomKind.Normal)
		{
			Close(room, null);
			return;
		}

		Context.Events.Publish(new LobbyRoomClosingAnnounced(room, StartEmptyClock(room)));
	}

	internal void Close(Room room, UserRecord? actor, bool serverStopped = false)
	{
		RoomOccupied(room);
		if (room.IsClosed) return;

		var aborted = room.AbortCurrentRound();
		room.DecideForClosing();

		var evicted = room.Players.ToList();
		foreach (var player in evicted) room.Vacate(player);

		room.Members.MutableObservers.Clear();
		room.MarkClosed();
		Remove(room);
		Context.Events.Publish(new LobbyRoomClosed(room, actor, evicted, aborted, serverStopped));
	}

	private static void RoomOccupied(Room room)
	{
		room.EmptySince = null;
		room.ClosingWarned = false;
	}

	internal DateTimeOffset StartEmptyClock(Room room)
	{
		var now = Context.Clock.GetUtcNow();
		room.EmptySince = now;
		room.ClosingWarned = false;
		return now + EmptyRoomTimeout;
	}

	public int CloseEmptyRooms()
	{
		var closed = 0;
		foreach (var room in _rooms.Select(pair => pair.Value).ToArray())
		{
			using var scope = room.Enter();
			if (room.IsClosed || room.Slots.Any(slot => slot.Player is not null)) continue;

			if (room.Kind is RoomKind.Normal)
			{
				Close(room, null);
				closed++;
				continue;
			}

			if (room.EmptySince is not { } since) continue;

			var closesAt = since + EmptyRoomTimeout;
			var now = Context.Clock.GetUtcNow();
			if (now >= closesAt)
			{
				Close(room, null);
				closed++;
			}
			else if (!room.ClosingWarned && now >= closesAt - EmptyRoomWarningBefore)
			{
				room.ClosingWarned = true;
				Context.Events.Publish(new LobbyRoomClosingAnnounced(room, closesAt));
			}
		}

		return closed;
	}

	internal async Task<bool> TooManyTournamentRoomsAsync(UserRecord creator, CancellationToken ct = default)
	{
		var max = (await Context.Settings.GetAsync(ct)).Rooms.MaxTournamentRoomsPerAccount;
		return _rooms.Values.Count(room => room is { IsClosed: false, Kind: RoomKind.Tournament } &&
		                                   creator.Equals(room.Creator)) >= max;
	}

	internal async Task<bool> IsRoomCreationLockedAsync(UserPrivileges actor, CancellationToken ct = default)
	{
		return (await Context.Settings.GetAsync(ct)).Locks.LocksOut(Locks.Rooms, actor);
	}

	internal async Task<(Room? Room, LobbyResult Outcome)> OpenRoomAsync(UserRecord creator, StableSession? seat,
		RoomKind kind, string name, string password, bool isPrivate, MatchSettings? settings)
	{
		var now = Context.Clock.GetUtcNow();
		if (kind is RoomKind.Normal && RoomOf(seat!) is not null) return (null, LobbyResult.AlreadyInRoom);

		if (!MatchData.IsValidName(name)) throw new InvalidRoomSettingsException();

		// ponytail: two concurrent opens by one creator can both pass the room limit; count reservations per creator if that matters.
		if (Reserve() is not { } wireId) return (null, LobbyResult.NoRoomId);

		var data = new MatchData
		{
			Name = name,
			StartedAt = now,
			EndedAt = null,
			Creator = creator,
			IsPrivate = isPrivate && kind is RoomKind.Tournament
		};
		var match = kind is RoomKind.Tournament ? await CreateMatchAsync(wireId, data) : null;
		data = match?.Value ?? data;
		if (kind is RoomKind.Tournament && string.IsNullOrEmpty(password)) password = RoomPasswords.Generate();
		var room = Establish(wireId, kind, data, match, settings, password, seat);

		var closesAt = kind is RoomKind.Tournament && !room.Slots.Any(slot => slot.Player is not null)
			? StartEmptyClock(room)
			: (DateTimeOffset?)null;
		Context.Events.Publish(new LobbyRoomOpened(room, room.Host, closesAt));
		return (room, LobbyResult.Ok);
	}

	private async Task<MatchRecord> CreateMatchAsync(int wireId, MatchData data)
	{
		try
		{
			return await Context.Matches.CreateAsync(data);
		}
		catch
		{
			Release(wireId);
			throw;
		}
	}

	private Room Establish(int wireId, RoomKind kind, MatchData data, MatchRecord? match, MatchSettings? settings,
		string password, StableSession? seat)
	{
		Room room;
		using (Enter())
		{
			var context = new RoomContext(Context.Clock, Context.RoomEvents, this, Context.Users, Context.Settings);
			room = new Room(wireId, kind, data, match, settings ?? new MatchSettings(), context, password);
			if (seat is not null && RoomOf(seat) is null && TryClaim(seat, room))
				try
				{
					SeatCreator(room, seat);
				}
				finally
				{
					Release(seat, room);
				}

			Add(room);
		}

		return room;
	}

	internal Room? OpenRoomOf(MatchRecord match)
	{
		return Rooms.Values.FirstOrDefault(room => !room.IsClosed && room.MatchId == match.Id);
	}

	internal void Watch(StableSession connection)
	{
		if (MutableWatchers.Add(connection)) Context.Events.Publish(new LobbyWatcherJoined(connection));
	}

	internal static void SeatCreator(Room room, StableSession creator)
	{
		if (room.Seat(creator).Slot is null) return;
		room.State.Members.SetHost(room.State.Members.Of(creator.Record));
	}

	public Task ReleaseAsync(Session connection)
	{
		switch (connection)
		{
			case StableSession player:
			{
				RoomOf(player)?.Leave(player);
				break;
			}
			case TourneySession observer:
			{
				foreach (var room in Rooms.Values.Where(room => room.Members.Observers.Contains(observer)).ToArray())
					room.ObserverLeave(observer);

				break;
			}
		}

		Context.Events.Publish(new LobbyConnectionReleased(connection));
		return Task.CompletedTask;
	}

	public int CloseAll()
	{
		var closed = 0;
		foreach (var room in Rooms.Values.ToArray())
		{
			if (room.IsClosed) continue;

			room.Close(null, serverStopped: true);
			closed++;
		}

		return closed;
	}

	public async Task<int> CloseUnfinishedAsync()
	{
		var allMatches = await Paging.ListAllAsync(page => Context.Matches.ListAsync(new MatchQuery(false), page));

		var now = Context.Clock.GetUtcNow();

		foreach (var match in allMatches)
		{
			var aborted = (await Context.Rounds.ListAsync(match)).Where(r => r.EndedAt is null)
				.ToList();
			foreach (var round in aborted)
			{
				round.EndedAt = now;
				round.Aborted = true;
			}

			match.Value.EndedAt = now;
			Context.Events.Publish(new LobbyMatchRecovered(match, aborted));
		}

		return allMatches.Count;
	}
}