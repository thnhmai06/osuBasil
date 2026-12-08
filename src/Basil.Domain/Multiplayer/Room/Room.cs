using Basil.Domain.Multiplayer.Report.Matches;
using Basil.Domain.Users;

namespace Basil.Domain.Multiplayer.Room;

/// <summary>A multiplayer room: its settings, slots, roles and rounds, with every rule that keeps them consistent.</summary>
public sealed class Room
{
	/// <summary>Creates an open room.</summary>
	/// <param name="kind">The kind of the room, which never changes.</param>
	/// <param name="data">The name, creator, time span and privacy of the room; its creator opened the room.</param>
	/// <param name="match">The recorded match of a tournament room, whose value is <paramref name="data"/>; <see langword="null"/> for a normal room.</param>
	/// <param name="settings">The settings the room starts with.</param>
	/// <param name="password">The password players must give to join; a tournament room needs one.</param>
	/// <exception cref="ArgumentException">A tournament room has no match, or a normal room has one.</exception>
	/// <exception cref="InvalidRoomSettingsException">A tournament room is given an empty password.</exception>
	public Room(RoomKind kind, MatchData data, MatchRecord? match, MatchSettings settings, string password = "")
	{
		if ((kind is RoomKind.Tournament) != (match is not null) ||
		    (match is not null && !ReferenceEquals(match.Value, data)))
			throw new ArgumentException("Only a tournament room has a match, and it holds the room's data.",
				nameof(match));

		Kind = kind;
		Data = data;
		Match = match;
		if (kind is RoomKind.Normal) data.IsPrivate = false;
		Settings = new RoomSettings(this, data, settings, password);
		Rounds = new RoomRounds(this);
		Slots = new RoomSlots(this);
		Members = new RoomMembers(this);
	}

	/// <summary>Gets the kind of the room.</summary>
	public RoomKind Kind { get; }

	/// <summary>Gets the name, creator, time span and privacy of the room, kept for both kinds.</summary>
	public MatchData Data { get; }

	/// <summary>Gets the recorded match of a tournament room, or <see langword="null"/> for a normal room, which keeps no report.</summary>
	public MatchRecord? Match { get; }

	/// <summary>Gets the roles that manage the room: the host of a normal room, the referees and the creator of a tournament room.</summary>
	public RoomPrivileges Managers => Kind is RoomKind.Tournament ? RoomPrivileges.Moderators : RoomPrivileges.Host;

	/// <summary>Gets the slots of the room.</summary>
	public RoomSlots Slots { get; }

	/// <summary>Gets everyone taking part in the room and the users banned from it.</summary>
	public RoomMembers Members { get; }

	/// <summary>Gets the settings of the room.</summary>
	public RoomSettings Settings { get; }

	/// <summary>Gets the rounds played in the room.</summary>
	public RoomRounds Rounds { get; }

	/// <summary>Gets whether the match has ended; a closed room refuses every action with <see cref="RoomActionResult.RoomClosed"/>.</summary>
	public bool IsClosed => Data.EndedAt is not null;

	/// <summary>Gets whether a user takes part in the room: holds a slot, observes it, or manages it with the player privilege; a user who may manage every tournament room takes part in each of them, and in no normal room.</summary>
	/// <param name="user">The user.</param>
	/// <param name="effective">The effective privileges of the user's account.</param>
	public bool Involves(UserRecord user, UserPrivileges effective)
	{
		if ((Kind is RoomKind.Tournament && effective.Allows(UserPrivileges.Tournament)) ||
		    Slots.Find(user) is not null)
			return true;

		return Members.Find(user) is { } member &&
		       (!member.Has(RoomPrivileges.Moderators) || effective.Allows(UserPrivileges.Player));
	}

	/// <summary>Gets whether a user may see the room, read its settings and target it: a normal room only by those who take part in it, a public tournament room by everyone, a private one only by those who take part in it and by users with the Tournament privilege.</summary>
	/// <param name="user">The user.</param>
	/// <param name="effective">The effective privileges of the user's account.</param>
	public bool CanBeViewedBy(UserRecord user, UserPrivileges effective)
	{
		return (Kind is RoomKind.Tournament && (!Settings.IsPrivate || effective.ReadsEveryTournamentMatch)) ||
		       Involves(user, effective);
	}

	/// <summary>Closes the room, ending the round in progress as aborted; refused when it is already closed.</summary>
	public RoomActionResult Close(DateTimeOffset now)
	{
		if (IsClosed) return RoomActionResult.RoomClosed;

		Rounds.EndCurrentRound(true, now);
		Data.EndedAt = now;
		return RoomActionResult.Ok;
	}
}
