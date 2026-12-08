using Basil.Host.Cli.Dashboard.Data;
using Basil.Host.Cli.Dashboard.Shell;
using Serilog.Core;
using Serilog.Events;

namespace Basil.Logging;

/// <summary>Writes each event into the log panel of the dashboard.</summary>
internal sealed class LogBufferSink(LogBuffer buffer) : ILogEventSink
{
	public void Emit(LogEvent logEvent)
	{
		buffer.Add(new LogLine(LineFormatter.Spans(logEvent, "HH:mm:ss")));
		// The panel shows what failed; the stack is in the file.
		if (logEvent.Exception is { } exception)
			buffer.Add(new LogLine([new LogSpan(Ink.Muted, "    " + exception.GetType().Name + ": " +
			                                              exception.Message.ReplaceLineEndings(" "))]));
	}
}
