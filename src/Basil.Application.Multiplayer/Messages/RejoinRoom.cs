using Basil.Application.Multiplayer.Objects;
using Basil.Application.Sessions.Objects;
using Mediator;
using Room = Basil.Application.Multiplayer.Objects.Rooms.Room;

namespace Basil.Application.Multiplayer.Messages;

/// <summary>Asks to be taken back into a tournament room without its password; only its creator and referees, and tournament staff, may.</summary>
/// <param name="Actor">The session asking.</param>
/// <param name="Room">The room.</param>
public sealed record RejoinRoom(Session Actor, Room Room) : IRequest<RoomJoinResult>;
