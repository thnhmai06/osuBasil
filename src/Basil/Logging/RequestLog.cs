using System.Diagnostics;
using Basil.Configuration;
using Microsoft.Extensions.Options;

namespace Basil.Logging;

/// <summary>
///     Logs HTTP requests: a slow or failed one as a warning, every other one at trace level. The query string and
///     the headers are never logged.
/// </summary>
internal sealed partial class RequestLog(
	RequestDelegate next,
	IOptions<LoggingOptions> options,
	ILogger<RequestLog> logger)
{
	private readonly TimeSpan _slow = options.Value.SlowRequest;

	public async Task InvokeAsync(HttpContext context)
	{
		var started = Stopwatch.GetTimestamp();
		var completed = false;
		try
		{
			await next(context);
			completed = true;
		}
		finally
		{
			var elapsed = Stopwatch.GetElapsedTime(started);
			// An exception that leaves the pipeline is answered with 500, unless the client has gone away.
			var status = completed || context.RequestAborted.IsCancellationRequested
				? context.Response.StatusCode
				: StatusCodes.Status500InternalServerError;
			var method = context.Request.Method;
			var path = context.Request.Path.Value ?? string.Empty;
			var milliseconds = (long)elapsed.TotalMilliseconds;
			if (status >= StatusCodes.Status500InternalServerError)
				Failed(logger, method, path, status, milliseconds);
			// A live stream stays open on purpose.
			else if (elapsed > _slow && context.Response.ContentType?.StartsWith("text/event-stream",
				         StringComparison.OrdinalIgnoreCase) != true)
				Slow(logger, method, path, status, milliseconds);
			else
				Handled(logger, method, path, status, milliseconds);
		}
	}

	[LoggerMessage(LogLevel.Trace, "→ request {Method} {Path} {Status} {Elapsed}ms")]
	private static partial void Handled(ILogger logger, string method, string path, int status, long elapsed);

	[LoggerMessage(LogLevel.Warning, "! slow {Method} {Path} {Status} {Elapsed}ms")]
	private static partial void Slow(ILogger logger, string method, string path, int status, long elapsed);

	[LoggerMessage(LogLevel.Warning, "! error {Method} {Path} {Status} {Elapsed}ms")]
	private static partial void Failed(ILogger logger, string method, string path, int status, long elapsed);
}
