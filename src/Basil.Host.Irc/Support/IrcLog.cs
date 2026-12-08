using Basil.Protocol.Irc.Models;

namespace Basil.Host.Irc.Support;

internal static partial class IrcLog
{
	private const string Mask = "***";

	[LoggerMessage(LogLevel.Information, "+ listen irc :{Port}")]
	public static partial void Listening(ILogger logger, int port);

	[LoggerMessage(LogLevel.Trace, "→ line {Line}")]
	private static partial void Line(ILogger logger, string line);

	public static void Line(ILogger logger, IrcMessage message)
	{
		// The line is put together only when it is written.
		if (logger.IsEnabled(LogLevel.Trace)) Line(logger, Redacted(message));
	}

	[LoggerMessage(LogLevel.Debug, "! refuse line {Command}")]
	public static partial void RefusedLine(ILogger logger, Exception exception, string command);

	[LoggerMessage(LogLevel.Error, "✗ fail line {Command}")]
	public static partial void FailedLine(ILogger logger, Exception exception, string command);

	// Passwords never reach the log: sign-in commands, room keys and the room password command.
	private static string Redacted(IrcMessage message)
	{
		var command = message.Command.ToUpperInvariant();
		var parameters = message.Parameters;
		if (command is "PASS" or "AUTHENTICATE" or "OPER" or "NS" or "NICKSERV") return $"{command} {Mask}";
		if (command == "JOIN" && parameters.Count > 1) return $"{command} {parameters[0]} {Mask}";

		var text = string.Join(' ', parameters);
		var words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
		for (var i = 1; i < words.Length; i++)
			// A client may send its password to a NickServ of its own habit, which this server does not have.
			if (words[i].Equals("identify", StringComparison.OrdinalIgnoreCase) ||
			    (words[i - 1].EndsWith("mp", StringComparison.OrdinalIgnoreCase) &&
			     words[i].Equals("password", StringComparison.OrdinalIgnoreCase)))
				return $"{command} {string.Join(' ', words[..(i + 1)])} {Mask}";

		return parameters.Count == 0 ? command : $"{command} {text}";
	}
}
