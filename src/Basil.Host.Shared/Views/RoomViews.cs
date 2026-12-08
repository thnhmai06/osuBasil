using Basil.Domain.Chat;
using Basil.Domain.Game;
using Basil.Domain.Multiplayer.Report.Matches;
using Basil.Domain.Multiplayer.Room;
using System.Text.Json.Serialization;
using Room = Basil.Application.Multiplayer.Objects.Rooms.Room;

namespace Basil.Host.Shared.Views;

/// <summary>One slot of a room and the player in it.</summary>
/// <param name="Index">The number of the slot, from 1 to 16.</param>
/// <param name="Locked">Whether the slot is locked, so nobody can take it.</param>
/// <param name="Status">What the player in the slot is doing; null when no player holds it.</param>
/// <param name="Team">The team of the player; null when the room is not in a team mode or no player holds the slot.</param>
/// <param name="Mods">The mods the player chose when the room allows free mods; null otherwise.</param>
/// <param name="Player">The player in the slot; null when it is empty.</param>
/// <param name="IsHost">Whether the player in the slot is the host of the room.</param>
public sealed record SlotView(
	int Index,
	bool Locked,
	RoomSlotStatus? Status,
	GameTeam? Team,
	GameMods? Mods,
	UserRef? Player,
	bool IsHost);

/// <summary>A tournament room: its settings, the people who run it and its slots.</summary>
/// <param name="Id">The id of the room, which is the id of its match.</param>
/// <param name="Name">The name of the room.</param>
/// <param name="IsPrivate">Whether only those who take part in the room and staff can see it.</param>
/// <param name="HasPassword">Whether players need a password to join.</param>
/// <param name="Locked">Whether the room is locked, so nobody else can join.</param>
/// <param name="InProgress">Whether a round is being played.</param>
/// <param name="Creator">The account that opened the room.</param>
/// <param name="Host">The player who holds the host controls of the osu! client; null when there is none.</param>
/// <param name="Referees">The accounts that help run the room.</param>
/// <param name="Bans">The accounts banned from the room.</param>
/// <param name="BeatmapId">The id of the beatmap the room plays; null when none is set.</param>
/// <param name="Mode">The game mode the room plays.</param>
/// <param name="Mods">The mods every player plays with.</param>
/// <param name="Freemods">Whether players choose their own mods on top of the room's.</param>
/// <param name="TeamType">How the players are grouped.</param>
/// <param name="WinCondition">What decides the winner of a round.</param>
/// <param name="Slots">The slots of the room, in order.</param>
public sealed record RoomView(
	int Id,
	string Name,
	bool IsPrivate,
	bool HasPassword,
	bool Locked,
	bool InProgress,
	UserRef Creator,
	UserRef? Host,
	IReadOnlyList<UserRef> Referees,
	IReadOnlyList<UserRef> Bans,
	int? BeatmapId,
	GameMode Mode,
	GameMods Mods,
	bool Freemods,
	GameTeamType TeamType,
	GameWinCondition WinCondition,
	IReadOnlyList<SlotView> Slots)
{
	public static RoomView Of(Room room)
	{
		var host = room.State.Members.Host?.Record;
		var settings = room.Settings.MatchSettings;
		return new RoomView(room.MatchId!.Value, room.Settings.Name, room.Settings.IsPrivate,
			room.Settings.Password.Length > 0, room.Slots.Locked, room.Rounds.InProgress,
			UserRef.Of(room.Creator),
			host is null ? null : UserRef.Of(host), [.. room.Referees.Select(UserRef.Of)],
			[.. room.Members.Banned.Select(UserRef.Of)], room.Settings.Beatmap?.Id, settings.Mode,
			settings.Mods,
			settings.Freemods, settings.TeamType, settings.WinCondition,
			[
				.. room.Slots.Select(slot => new SlotView(slot.Index, slot.Locked, slot.Status, slot.Team,
					slot.Mods, slot.Player is null ? null : UserRef.Of(slot.Player),
					host is not null && host.Equals(slot.Player)))
			]);
	}
}

/// <summary>The answer to opening a tournament room: the room, the password it was given, the link that lets people in with it and the name of its chat channel.</summary>
/// <param name="Room">The room that was opened.</param>
/// <param name="Password">The password of the room; the one asked for, or the random one it was given.</param>
/// <param name="InviteLink">The link that opens the room in the osu! client with the password.</param>
/// <param name="Channel">The name of the chat channel of the room.</param>
public sealed record CreatedRoomView(RoomView Room, string Password, string InviteLink, string Channel)
{
	public static CreatedRoomView Of(Room room)
	{
		return new CreatedRoomView(RoomView.Of(room), room.Settings.Password,
			$"osump://{room.WireId}/{room.Settings.Password}", RoomChannelRules.NameFor(room.MatchId!.Value));
	}
}

/// <summary>The answer to changing a room's password: the room and the password it has now.</summary>
/// <param name="Room">The room as it is after the change.</param>
/// <param name="Password">The password of the room now.</param>
public sealed record RoomPasswordView(RoomView Room, string Password)
{
	public static RoomPasswordView Of(Room room)
	{
		return new RoomPasswordView(RoomView.Of(room), room.Settings.Password);
	}
}

/// <summary>A match played in a tournament room.</summary>
/// <param name="Id">The id of the match, which is the id of its room.</param>
/// <param name="Name">The name of the room.</param>
/// <param name="IsPrivate">Whether only those who take part in the match and staff can see it.</param>
/// <param name="StartedAt">When the match started.</param>
/// <param name="EndedAt">When the match ended; null while it is going on.</param>
/// <param name="Creator">The account that opened the room.</param>
public sealed record MatchView(
	int Id,
	string Name,
	bool IsPrivate,
	DateTimeOffset StartedAt,
	DateTimeOffset? EndedAt,
	UserRef Creator)
{
	public static MatchView Of(MatchRecord match)
	{
		return new MatchView(match.Id, match.Value.Name, match.Value.IsPrivate, match.Value.StartedAt,
			match.Value.EndedAt, UserRef.Of(match.Value.Creator));
	}
}

/// <summary>One change in the live stream of a room: the room as it is after the change, or the end of the stream when the room closes.</summary>
/// <param name="Type"><c>room</c> when the room changed, <c>closed</c> when the room closed and the stream ends.</param>
/// <param name="Room">The room as it is after the change; absent when the room closed.</param>
public sealed record RoomStreamItem(string Type, [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] RoomView? Room)
{
	public const string RoomChanged = "room";

	public const string RoomClosed = "closed";
}