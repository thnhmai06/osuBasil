using Basil.Application.Sessions.Objects;
using Basil.Domain.Multiplayer.Room;
using Mediator;
using Room = Basil.Application.Multiplayer.Objects.Rooms.Room;

namespace Basil.Application.Multiplayer.Messages;

/// <summary>Asks a room to start its round at once, as the host of the osu! client does; the room's managers may too.</summary>
/// <param name="Actor">The session asking.</param>
/// <param name="Room">The room to start.</param>
public sealed record HostStartRound(Session Actor, Room Room) : IRequest<RoomActionResult>;
