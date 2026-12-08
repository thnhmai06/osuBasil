using Basil.Domain;
using Basil.Application.Sessions.Objects;
using Basil.Host.Stable.Support;
using Basil.Protocol.Game.Stable.Wire.Packets;

namespace Basil.Host.Stable.Packets;

internal sealed class PacketDispatcher(PacketHandlers handlers, ILogger<PacketDispatcher> logger)
{
	public async Task DispatchAsync(Session actor, byte[] body, CancellationToken ct)
	{
		IReadOnlyList<ClientPacket> packets;
		try
		{
			packets = PacketReader.Split(body);
		}
		catch (Exception ex) when (ex is EndOfStreamException or InvalidDataException)
		{
			StableLog.MalformedRequest(logger, ex);
			return;
		}

		foreach (var packet in packets)
			try
			{
				StableLog.Packet(logger, packet.Type, packet.Payload.Length);
				await handlers.HandleAsync(actor, packet, ct);
			}
			catch (BasilException ex)
			{
				StableLog.RefusedPacket(logger, ex, packet.Type);
			}
			catch (Exception ex) when (ex is not OperationCanceledException)
			{
				StableLog.FailedPacket(logger, ex, packet.Type);
			}
	}
}