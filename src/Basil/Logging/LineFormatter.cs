using System.Collections.Concurrent;
using System.Globalization;
using Basil.Host.Cli.Dashboard.Data;
using Basil.Host.Cli.Dashboard.Shell;
using Serilog.Core;
using Serilog.Events;
using Serilog.Formatting;
using Serilog.Parsing;

namespace Basil.Logging;

/// <summary>The one line format: fixed columns for the time, level and area, the message, then the correlation ids.</summary>
internal sealed class LineFormatter(bool color) : ITextFormatter
{
	private const string FileTime = "MM-dd HH:mm:ss.fff";
	private const int MessageWidth = 47;
	private const int AreaWidth = 8;

	private static readonly ConcurrentDictionary<string, string> Areas = new();

	public void Format(LogEvent logEvent, TextWriter output)
	{
		foreach (var span in Spans(logEvent, FileTime))
		{
			var code = color ? Ansi(span) : null;
			if (code is null) output.Write(span.Text);
			else output.Write($"\e[{code}m{span.Text}\e[0m");
		}

		output.WriteLine();
		if (logEvent.Exception is not { } exception) return;

		foreach (var line in ExceptionLines(exception))
		{
			var text = "    " + Clean(line);
			output.WriteLine(color ? $"\e[2m{text}\e[0m" : text);
		}
	}

	public static List<LogSpan> Spans(LogEvent logEvent, string timeFormat)
	{
		var (level, ink, bold) = logEvent.Level switch
		{
			LogEventLevel.Verbose => ("TRC", Ink.Muted, false),
			LogEventLevel.Debug => ("DBG", Ink.Muted, false),
			LogEventLevel.Information => ("INF", Ink.Info, false),
			LogEventLevel.Warning => ("WRN", Ink.Warning, false),
			LogEventLevel.Error => ("ERR", Ink.Error, false),
			_ => ("CRT", Ink.Error, true)
		};
		var category = logEvent.Properties.TryGetValue(Constants.SourceContextPropertyName, out var source) &&
		               source is ScalarValue { Value: string name }
			? name
			: string.Empty;
		List<LogSpan> spans =
		[
			new(Ink.Muted, logEvent.Timestamp.ToLocalTime().ToString(timeFormat, CultureInfo.InvariantCulture)),
			new(Ink.Text, " "), new(ink, level, bold), new(Ink.Text, " "),
			new(Ink.Accent, Areas.GetOrAdd(category, Area).PadRight(AreaWidth)), new(Ink.Text, " ")
		];

		var message = Message(logEvent);
		var head = Head(message);
		if (head > 0) spans.Add(new LogSpan(HeadInk(message[0]), message[..head]));
		spans.Add(new LogSpan(Ink.Text, message[head..]));

		var tail = Tail(logEvent);
		if (tail.Length > 0)
			spans.Add(new LogSpan(Ink.Muted, new string(' ', Math.Max(0, MessageWidth - message.Length)) + " |" + tail));
		return spans;
	}

	/// <summary>The type and message of an exception, then its stack and the exceptions inside it.</summary>
	public static IEnumerable<string> ExceptionLines(Exception exception)
	{
		var text = exception.ToString();
		var type = exception.GetType();
		if (type.FullName is { } full && text.StartsWith(full, StringComparison.Ordinal))
			text = type.Name + text[full.Length..];
		return text.Split('\n').Select(line => line.TrimEnd('\r'));
	}

	// Strings are written without quotes; line breaks and terminal control characters of any value are removed.
	private static string Message(LogEvent logEvent)
	{
		using var writer = new StringWriter(CultureInfo.InvariantCulture);
		foreach (var token in logEvent.MessageTemplate.Tokens)
			if (token is PropertyToken property &&
			    logEvent.Properties.TryGetValue(property.PropertyName, out var value) &&
			    value is ScalarValue { Value: string text })
				writer.Write(text);
			else
				token.Render(logEvent.Properties, writer, CultureInfo.InvariantCulture);

		return Clean(writer.ToString());
	}

	private static string Clean(string text)
	{
		foreach (var character in text)
			if (char.IsControl(character) && character != '\t')
				return string.Create(text.Length, text, (span, source) =>
				{
					for (var i = 0; i < source.Length; i++)
						span[i] = char.IsControl(source[i]) && source[i] != '\t' ? ' ' : source[i];
				});

		return text;
	}

	// The symbol and the keyword that open a message of Basil, such as "+ login"; zero when it has none.
	private static int Head(string message)
	{
		if (message.Length < 3 || message[1] != ' ' || !"+-▶■→←✗!~⊘".Contains(message[0])) return 0;

		var end = message.IndexOf(' ', 2);
		return end < 0 ? message.Length : end;
	}

	private static Ink HeadInk(char symbol)
	{
		return symbol switch
		{
			'+' => Ink.Success,
			'▶' or '~' => Ink.Info,
			'!' => Ink.Warning,
			'✗' or '⊘' => Ink.Error,
			_ => Ink.Muted
		};
	}

	// An id the message already shows is not repeated.
	private static string Tail(LogEvent logEvent)
	{
		var tail = string.Empty;
		if (logEvent.TraceId is { } trace) tail += " t:" + trace.ToHexString()[..8];
		return tail + Id("SessionId", " s:") + Id("UserId", " u:");

		string Id(string name, string prefix)
		{
			if (!logEvent.Properties.TryGetValue("Actor" + name, out var actor)) return string.Empty;

			foreach (var token in logEvent.MessageTemplate.Tokens)
				if (token is PropertyToken property && property.PropertyName == name &&
				    logEvent.Properties.TryGetValue(name, out var shown) && shown.Equals(actor))
					return string.Empty;

			return actor is ScalarValue { Value: { } id }
				? prefix + Convert.ToString(id, CultureInfo.InvariantCulture)
				: string.Empty;
		}
	}

	private static string Area(string category)
	{
		var parts = category.Split('.');
		var area = parts switch
		{
			["Basil", "Application" or "Infrastructure", var module, ..] => Module(module),
			["Basil", "Host", "Rest" or "Shared", ..] => "http",
			["Basil", "Host", var host, ..] => host,
			["Basil", "Lifetime" or "Configuration", ..] => "server",
			["Basil", "Gateway", ..] => "gateway",
			["Basil", "Logging", ..] when category == typeof(RequestLog).FullName => "http",
			["Basil", "Logging", ..] when category == typeof(LoginLog).FullName ||
			                              category == typeof(LogoutLog).FullName => "session",
			["Basil", "Logging", ..] when category == typeof(RoomOpenedLog).FullName ||
			                              category == typeof(RoomClosedLog).FullName ||
			                              category == typeof(RoundStartedLog).FullName ||
			                              category == typeof(RoundEndedLog).FullName => "mp",
			["Basil", "Logging", ..] when category == typeof(SilenceLog).FullName => "user",
			["Basil", "Logging", ..] => "server",
			["Microsoft", "AspNetCore", ..] => "aspnet",
			["Microsoft", "EntityFrameworkCore", ..] or ["Npgsql", ..] => "db",
			["Microsoft", "Hosting", ..] or ["Microsoft", "Extensions", "Hosting", ..] => "server",
			_ => parts[^1]
		};
		area = area.ToLowerInvariant();
		return area.Length > AreaWidth ? area[..AreaWidth] : area;
	}

	private static string Module(string module)
	{
		return module switch
		{
			"Sessions" => "session",
			"Multiplayer" => "mp",
			"Users" => "user",
			"Scores" => "score",
			"Beatmaps" => "beatmap",
			"Rulesets" => "ruleset",
			"Anticheat" => "cheat",
			"Diagnostics" => "diag",
			"Servers" => "server",
			"Persistence" => "db",
			_ => module
		};
	}

	private static string? Ansi(LogSpan span)
	{
		return span.Ink switch
		{
			Ink.Muted => "2",
			Ink.Accent => "36",
			Ink.Success => "32",
			Ink.Warning => "33",
			Ink.Error => span.Bold ? "1;31" : "31",
			Ink.Info => "34",
			_ => null
		};
	}
}
