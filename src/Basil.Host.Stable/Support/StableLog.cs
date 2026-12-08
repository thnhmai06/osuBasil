using Basil.Protocol.Game.Stable.Wire.Packets;

namespace Basil.Host.Stable.Support;

internal static partial class StableLog
{
	[LoggerMessage(LogLevel.Trace, "→ packet {PacketType} {Length}B")]
	public static partial void Packet(ILogger logger, ClientPacketType packetType, int length);

	[LoggerMessage(LogLevel.Trace, "← reply {Count} packets {Length}B")]
	private static partial void Reply(ILogger logger, int count, int length);

	public static void Reply(ILogger logger, ReadOnlySpan<byte> packets)
	{
		// The packets are counted only when the line is written.
		if (!logger.IsEnabled(LogLevel.Trace)) return;

		// Every packet starts with a 7-byte header whose last four bytes are the length of what follows.
		var count = 0;
		for (var offset = 0; offset + 7 <= packets.Length; offset += 7 + BitConverter.ToInt32(packets[(offset + 3)..]))
			count++;
		Reply(logger, count, packets.Length);
	}

	[LoggerMessage(LogLevel.Debug, "! refuse request")]
	public static partial void MalformedRequest(ILogger logger, Exception exception);

	[LoggerMessage(LogLevel.Debug, "! refuse packet {PacketType}")]
	public static partial void RefusedPacket(ILogger logger, Exception exception, ClientPacketType packetType);

	[LoggerMessage(LogLevel.Error, "✗ fail packet {PacketType}")]
	public static partial void FailedPacket(ILogger logger, Exception exception, ClientPacketType packetType);
}
