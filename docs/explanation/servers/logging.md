# Logging

Audience: Developers

At its default level the Basil log records the lifecycle of the server (start and stop, sign-ins and sign-outs, rooms and
rounds, silences, console commands), so its volume follows the number of users and not the traffic. The same log can show
every request, packet and IRC line, switched on for one part of the server while it runs. This page explains the format
the code has to write, how a line is correlated with the request behind it, and how the log is built. Where the files
live and how long they are kept is in [Logs](../../reference/servers/logs.md).

## Levels

| Level | Column | Content |
| --- | --- | --- |
| Critical | `CRT` | the server cannot go on |
| Error | `ERR` | an operation failed |
| Warning | `WRN` | abnormal but continuing: a slow request, a `5xx` answer, a dropped item |
| Information (default) | `INF` | the lifecycle events above |
| Debug | `DBG` | why one operation was refused |
| Trace | `TRC` | every HTTP request, osu! packet and IRC line |

The levels are the standard `Logging:LogLevel` settings. `Default` is the lowest level, and any other key raises or
lowers it for a source prefix, the longest matching prefix winning. A change applies at once.

## The line

```text
MM-dd HH:mm:ss.fff LVL area     message                                        | t:xxxxxxxx s:N u:N
```

The time, the level and the area have fixed widths, so the message always starts in the same column, and a short message
is padded so that the `|` part lines up. `LineFormatter` is the only formatter: the file, the console and the dashboard
panel (which shows the time without the date) all use it. The area comes from the source category: the module for
`Basil.Application.<Module>` and `Basil.Infrastructure.<Module>` (`session`, `mp`, `user`, `chat`, `bot`, `score`,
`beatmap`, `ruleset`, `content`, `cheat`, `diag`, `server`, `db`), the host for `Basil.Host.*` (`stable`, `irc`, `cli`,
and `http` for Rest and the shared host code), and `server`, `gateway`, `aspnet` or `db` for the rest.

A message is not a sentence. It is `<symbol> <keyword> <subject> [key=value]`, such as `+ login stable name#7 s:12`. The
symbol gives the kind of event, and the keyword has one meaning everywhere:

| Symbol | Meaning | Examples |
| --- | --- | --- |
| `+` | open, join, create | `login`, `open`, `listen` |
| `-` | close, leave, delete | `logout`, `close`, `delete` |
| `▶` | start | `start`, `round` |
| `■` | end | `stop`, `end` |
| `→` | in | `request`, `packet`, `line`, `command` |
| `←` | out | `reply` |
| `✗` | failure (Error, Critical) | `fail` |
| `!` | refused or unusual (Debug, Warning) | `slow`, `error`, `refuse`, `drop` |
| `~` | change | `reload`, `change` |
| `⊘` | sanction | `silence` |

Users are written `name#id`, sessions `s:345`, rooms `r17` and rounds `r17.1`, and durations and sizes carry their unit
(`2140ms`, `412B`). Messages of the framework keep their own wording. Colour follows the part of the line and never the
call site: level and symbol as above, the area cyan, and the time, the ids and exception stacks dim. The console is
coloured only on a terminal without `NO_COLOR`, the dashboard maps the same roles to its theme, and the file has no
colour codes.

## Correlation

`t:` is the first eight characters of the trace id of the HTTP request being served, and telemetry receives the whole id.
`s:` and `u:` are who acted, taken from the log scope that a transport opens around the work of a session
(`BeginSessionScope`): an osu! poll, one IRC line. The scope names its values `ActorSessionId` and `ActorUserId`, because
a scope value replaces a message value of the same name, and an id that the message already shows is not repeated.

A request line is written outside that scope, so it has `t:` only, and the lines of one request share it. Event
handlers run on their own queue but in the execution context of whoever published the event, so their lines carry the
`t:`, `s:` and `u:` of the request or IRC line that caused it. An event published by a background worker (BasilBot runs
commands on one) or by the console has no such ids, which is why a lifecycle message names the ids of what it is about.

## How the log is built

`ServerLogging` configures Serilog as the only provider, with these sinks:

- one rolling file, `Logs/basil-*.log`, in UTF-8, rolled by interval and size and limited by age, count and total size;
  the retention is swept at start-up and every six hours, and the file opens at the first event, so a command run from the
  shell leaves no empty log behind;
- a console sink only with `--console 0`, which is what runs when standard input or output is redirected;
- the dashboard log panel, a fixed ring buffer, in the full mode (`--console 1`);
- optional OpenTelemetry log export when `OpenTelemetry:Logs` is on and an endpoint is set.

Every sink is written by one background thread behind a bounded queue (`Logging:QueueCapacity`, 10 000 by default). When
the queue is full the newest event is dropped and counted, and the count shows in [Diagnostics](../diagnostics/diagnostics.md).
Logging therefore never blocks the thread that produced the event and never grows without bound.

A message written per request, packet or line is declared with `[LoggerMessage]`, so it costs only a level check while it
is off, and anything it would compute sits behind `IsEnabled`. `RequestLog` measures every HTTP request: one slower than
`Logging:SlowRequest` or answered `5xx` is a warning, every other one is `Trace`, and a live stream is never slow.

A business event is logged once, where the state changes, by a handler in `LifecycleLog.cs`: connections, rooms, rounds
and silences are there, and a new lifecycle event gets a handler there and not a copy in each transport. A transport may
log a failure that is its own, but not the business event again.

An exception in a connection is isolated: it is logged, counted in diagnostics, and the connection is closed if its state
is unknown, while the server keeps running. Thrown from a REST route, it becomes a `500` envelope without a stack. A
background service logs the failure and continues its loop.

## Invariants

- At the default level the log carries lifecycle events and incidents, not routine traffic.
- Every sink is behind the bounded asynchronous queue; a full queue drops and counts, and never blocks or grows.
- No message contains a password or a token. An HTTP request is logged without its query string and headers, and the IRC
  trace masks the arguments of `PASS`, `AUTHENTICATE`, `OPER`, `NS`, `NICKSERV`, channel keys, and what follows
  `identify` or an `mp password` command.
- A value from outside cannot break a line: control characters are replaced by spaces.
- A lifecycle event is logged once, by its handler, and not by every entry point.

## Related code

- [`ServerLogging.cs`](../../../src/Basil/Logging/ServerLogging.cs): sinks, queue and level policy
- [`LineFormatter.cs`](../../../src/Basil/Logging/LineFormatter.cs): the line, the areas and the colours
- [`RequestLog.cs`](../../../src/Basil/Logging/RequestLog.cs): HTTP requests
- [`LifecycleLog.cs`](../../../src/Basil/Logging/LifecycleLog.cs): the lifecycle event handlers
- [`LogRetention.cs`](../../../src/Basil/Logging/LogRetention.cs): the retention sweep
- [`TelemetrySetup.cs`](../../../src/Basil/Logging/TelemetrySetup.cs): optional OpenTelemetry
- [`SessionScope.cs`](../../../src/Basil.Host.Shared/Logging/SessionScope.cs): the session scope
- [`StableLog.cs`](../../../src/Basil.Host.Stable/Support/StableLog.cs), [`IrcLog.cs`](../../../src/Basil.Host.Irc/Support/IrcLog.cs): transport traces
- [`src/Basil.Host.Cli/Dashboard/Data/LogBuffer.cs`](../../../src/Basil.Host.Cli/Dashboard/Data/LogBuffer.cs): the dashboard log panel
