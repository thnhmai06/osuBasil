using Basil.Application.Sessions.Objects;
using Basil.Domain.Game;
using Basil.Domain.Multiplayer.Room;
using Mediator;
using Room = Basil.Application.Multiplayer.Objects.Rooms.Room;

namespace Basil.Application.Multiplayer.Messages;

/// <summary>Carries a mod change of the osu! client: the host changes the room's mods, any other player their own.</summary>
/// <param name="Actor">The session asking.</param>
/// <param name="Room">The room.</param>
/// <param name="Mods">The mods wanted.</param>
public sealed record SetMods(Session Actor, Room Room, GameMods Mods) : IRequest<RoomActionResult>;