namespace Basil.Domain.Multiplayer.Room;

/// <summary>The kind of a room, fixed when it opens: what it is for decides who manages it and what is kept of it.</summary>
public enum RoomKind : byte
{
	/// <summary>A room opened from the osu! client to play together: listed, never private, no match report, closed when its last player leaves.</summary>
	Normal,

	/// <summary>A room opened by tournament staff to host a managed, recorded match: never listed, always has a password, has a creator and referees.</summary>
	Tournament
}
