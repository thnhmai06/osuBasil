# Logs

Audience: Operators

This page says where Basil writes its log, which levels it uses, how long files are kept and how to read a line. The keys
are the `Logging` section of `Data/appsettings.json`, listed with their defaults in
[Configuration](configuration.md#keys). How the log is built is in [Logging](../../explanation/servers/logging.md).

## Where the log goes

The log goes to three places at once: files in `Logs/` beside `Data/`, the Console tab of the dashboard, and, when the
server runs with `--console 0`, standard output. With Docker, `Logs/` is `docker-data/Logs/` on the host. The `basil`
container owns a terminal for the dashboard, so `docker compose logs basil` shows the dashboard and not the log; read the
files instead. The logs of nginx and PostgreSQL are in `docker compose logs nginx postgres`.

| Path | Contents |
| --- | --- |
| `Logs/basil-YYYYMMDD.log` | The log written on that day, or the next file of that day after a size roll |

There are no per-session files, no separate error file and no `latest.log`. Every line about a session carries its id, so
filter by it. A file starts when the first event is written, so a command run from a shell leaves no empty file behind.

A file rolls at the next day or at 100 MB (`Logging:File:Rolling`), whichever comes first. Files are deleted when they are
older than `Logging:File:Retention:MaxAge` (14 days), beyond the newest `MaxFiles` (30) or beyond `MaxSize` (1 GB) in
total. The newest file is always kept. The check runs at start and every six hours. `Logging:File:Enabled` set to `false`
writes no files.

The files are UTF-8 and never hold colour codes. The console is coloured only on a terminal, and not when `NO_COLOR` is
set.

## Levels

`Logging:LogLevel:Default` is the lowest level written. Any other key under `Logging:LogLevel` is a source prefix, and the
longest matching prefix wins. The values are `Trace`, `Debug`, `Information`, `Warning`, `Error`, `Critical` and `None`.

| Level | Column | Carries |
| --- | --- | --- |
| Critical | `CRT` | The server cannot go on. |
| Error | `ERR` | An operation failed. |
| Warning | `WRN` | Something abnormal, with the server going on: a slow request, a `5xx` answer, a dropped item. |
| Information | `INF` | The lifecycle of the server: start and stop, sign-ins and sign-outs, rooms and rounds, silences, console commands. The default. |
| Debug | `DBG` | Why one operation was refused. |
| Trace | `TRC` | Every HTTP request, osu! packet and IRC line. |

The shipped levels are `Default: Information`, `Microsoft: Warning`, `Microsoft.Hosting.Lifetime: Information`,
`Microsoft.EntityFrameworkCore: Warning` and `System: Warning`. A change to `Logging:LogLevel` applies while the server
runs, on the files, the console and the dashboard alike. `Logging:SlowRequest` and the other `Logging` keys apply after a
restart.

To investigate, raise the detail of one part and remove the entry afterwards. `Trace` or `Debug` under `Default` costs a
lot of CPU on a busy server.

| Entry under `Logging:LogLevel` | Shows |
| --- | --- |
| `"Basil.Logging.RequestLog": "Trace"` | Every HTTP request with its status and duration. |
| `"Basil.Host.Stable": "Trace"` | Every osu! packet received and the size of every answer. |
| `"Basil.Host.Irc": "Trace"` | Every IRC line received, chat messages included. The arguments of `PASS`, `AUTHENTICATE`, `OPER`, `NS`, `NICKSERV`, channel keys, and what follows `identify` or an `mp password` command are masked. |
| `"Basil": "Debug"` | Refusals: requests, packets, lines and commands that were not taken in. |

## Reading a line

```text
12-01 14:03:22.130 INF session  + login stable peppy#2 s:345
12-01 14:06:03.214 WRN http     ! slow POST /web/osu-submit-modular-selector.php 200 2140ms | t:9c1e2d3f
12-01 14:06:05.009 ERR stable   ✗ fail packet MatchChangeSettings             | t:1f2e3d4c s:345 u:2
    InvalidOperationException: Sequence contains no elements
       at Basil.Application.Multiplayer.Objects.Rooms.Room.ChangeSettings(...)
```

From left to right a line has the month and day, the time to the millisecond in the server's local time, the level column,
the area, the message, and after `|` the ids that tie lines together. An exception follows on indented lines.

The area names the part of the server: `session`, `mp`, `user`, `chat`, `bot`, `score`, `beatmap`, `ruleset`, `content`,
`cheat`, `diag`, `server`, `db`, the transports `stable`, `irc` and `cli`, `http` for the HTTP API, and `gateway` and
`aspnet`.

The ids after `|` say who caused the line: `t:` is the HTTP request, `s:` the session and `u:` the user that acted. A line
caused by the server itself, by the console or by a BasilBot command has none of them, which is why such a message names
the ids of what it is about. Users are written `name#id`, rooms `r17` and rounds `r17.1`.

A message starts with a symbol and a keyword. The symbol gives the kind of event.

| Symbol | Meaning |
| --- | --- |
| `+` | opened, joined, created |
| `-` | closed, left, deleted |
| `▶` | started |
| `■` | ended |
| `→` | came in (a request, packet, line or command) |
| `←` | went out (a reply) |
| `✗` | failed |
| `!` | refused or unusual |
| `~` | changed |
| `⊘` | a sanction, such as a silence |

Durations and sizes carry their unit (`2140ms`, `412B`). An HTTP request is logged without its query string and headers.
An endpoint that answers `500` appears with its exception, and the answer itself carries no stack. Counts of packets, IRC
lines and requests are metrics, in the dashboard and in the diagnostics routes of the API. A control character in a value
is replaced by a space, and no line holds a password or a token.

Useful searches:

```bash
grep -w 's:345' Logs/basil-*.log                      # one session
grep -E 'u:2\b|#2\b' Logs/basil-*.log                  # one user
grep 't:1f2e3d4c' Logs/basil-*.log                     # one HTTP request
grep -E '^\S+ \S+ (WRN|ERR|CRT) ' Logs/basil-*.log     # only what went wrong
grep -E '^\S+ \S+ \w{3} mp ' Logs/basil-*.log          # one part of the server
```

## Dropped events

Every sink is written behind a queue of `Logging:QueueCapacity` events (10000). When the disk cannot keep up, the newest
events are dropped instead of slowing the server down. The dashboard and the diagnostics show how many were lost; a
non-zero count means the log is incomplete for that period.
