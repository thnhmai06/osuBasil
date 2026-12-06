using Basil.Application.Sessions.Objects;
using Basil.Domain.Multiplayer.Room;
using Mediator;
using Room = Basil.Application.Multiplayer.Objects.Rooms.Room;

namespace Basil.Application.Multiplayer.Messages;

/// <summary>Asks a room to change its password, as the host of the osu! client does; the room's managers may too.</summary>
/// <param name="Actor">The session asking.</param>
/// <param name="Room">The room.</param>
/// <param name="Password">The new password; empty removes it from a normal room and asks a tournament room for a new random one.</param>
public sealed record ChangeRoomPassword(Session Actor, Room Room, string Password) : IRequest<RoomActionResult>;
