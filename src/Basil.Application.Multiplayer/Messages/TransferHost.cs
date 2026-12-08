using Basil.Application.Sessions.Objects;
using Basil.Domain.Multiplayer.Room;
using Mediator;
using Room = Basil.Application.Multiplayer.Objects.Rooms.Room;

namespace Basil.Application.Multiplayer.Messages;

/// <summary>Asks a room to hand the host to a player, as the host of the osu! client does; the room's managers may too.</summary>
/// <param name="Actor">The session asking.</param>
/// <param name="Room">The room.</param>
/// <param name="HostId">The id of the new host.</param>
public sealed record TransferHost(Session Actor, Room Room, int HostId) : IRequest<RoomActionResult>;
