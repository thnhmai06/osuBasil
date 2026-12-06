# Console commands

Audience: Operators

This page lists every console command with its arguments, whether it runs while the server is stopped, the exit codes,
and the tabs and keys of the dashboard. The commands come from the command catalog of the console, and each one mirrors an
HTTP route of the API, named in the table. For tasks and examples see
[Manage from the console](../../how-to/servers/manage-from-console.md). What a route accepts and returns is in the
[generated references](generated-references.md), not here.

## Running a command

A command is typed in the command box of the dashboard or given on the command line of the executable (`Basil users create
...`, or `docker compose exec basil ./Basil users create ...` in Docker). `Basil --help` prints the command list.

| Form | Meaning |
| --- | --- |
| `<word>` in a pattern | a literal word |
| `<name>` or `<name:int>` | a value you give; `int` and `long` are checked as numbers |
| `--option value` | an option; `--option=value` is the same |
| `--flag` | a boolean option; `--flag true` and `--flag false` are accepted |
| `-u`, `-p` | short forms of `--username` and `--password` on `users create` |

Option names are the camelCase names of the API fields. A set of flags, such as privileges, is written as names joined by
commas (`player,supporter`) and shown the same way, or as `none`. A duration is `30m`, `12h`, `7d` or `45s`. A size is a
number with `KB`, `MB` or `GB`, and a bare number is megabytes. Every list command takes `--offset` (default 0) and
`--limit` (1 to 100, default 25). An account can be named in place of its number in any `users` command. A `--password`
or `--new` value never appears in the log, the history or the suggestions.

When the server is running, a command given from a shell is handed to it through the local socket `Temp/basil.sock`, which
only the account that runs the server can read and write, and the output streams back. When the server is not running,
only the commands marked offline in the tables below run, directly against the database and the stored files; any other
command prints that the server could not be reached and exits with `3`.

## Exit codes

| Code | Meaning |
| --- | --- |
| `0` | The command worked. |
| `1` | The operation was refused: not found, conflict, gone, a system account, or a rule of the server. |
| `2` | The input is not valid or the command line cannot be understood. A mistyped command or option is refused before anything starts. |
| `3` | The server is not running and the command needs it. |
| `4` | The confirmation of `shutdown` was declined. |

A failure prints `error: <message>`. The console skips privilege checks, so a refusal for lack of privileges never happens.

The process itself exits with `0` after a normal shutdown. A start that is refused (an unknown option, a `Data/` folder
of a newer layout, a missing `ConnectionStrings__Write`) prints `error: <message>` and exits with `2`.

## Commands

The Offline column says whether the command runs with the server stopped.

### Server

| Command | Options | Offline | Does |
| --- | --- | --- | --- |
| `help` | | yes | Lists the commands. |
| `help <topic>`, `help <topic> <command>` | | yes | Shows the syntax, options and API route of the commands that start with these words. |
| `status` | | no | Shows the version, uptime, users online, connections of each type, rooms and rounds in progress. |
| `shutdown` | `--now` | no | Shuts the server down gracefully. Without `--now` it asks for confirmation. |
| `theme`, `theme <scheme>` | | no | Lists the colour themes, or changes the dashboard theme and saves it. Only in the dashboard. |
| `version` | | yes | Shows the application version and the osu! ruleset version. API: `GET /v1/version`. |
| `settings` | | yes | Shows every settings category. API: `GET /v1/settings`. |
| `settings <category>` | | yes | Shows one settings category. API: `GET /v1/settings/{category}`. |
| `settings <category> set` | `--<field> <value>` for any field of the category | yes | Changes fields of a category. A nested field uses dots (`--rounds.scoreWait 15s`). API: `PATCH /v1/settings/{category}`. |
| `announce create` | `--text` (required), `--to` (ids separated by commas) | no | Sends a notice to the listed users, or to everyone online. API: `POST /v1/announce`. |
| `diagnostics gc collect` | | no | Collects garbage now. |
| `diagnostics caches clear` | | yes | Empties the cache of derived files and prints how many files it deleted. |
| `diagnostics exceptions reset` | | no | Forgets the counted exceptions. |

The settings categories are `general`, `locks`, `sessions`, `rateLimits`, `uploads`, `beatmaps`, `multiplayer`, `rooms`,
`bot` and `cors`; their fields and defaults are in [Configuration](configuration.md#policy-settings).

### Users

All `users` commands run offline.

| Command | Options | API route |
| --- | --- | --- |
| `users list` | `--query`, `--offset`, `--limit` | `GET /v1/users` |
| `users create` | `--username` (`-u`, required), `--password` (`-p`, required), `--country`, `--privileges`, `--admin` | `POST /v1/users` |
| `users <id:int>` | | `GET /v1/users/{id}` |
| `users <id:int> set` | `--username`, `--country`, `--away`, `--pmPrivate`, `--privileges`, `--rank`, `--mode`, `--password` | `PATCH /v1/users/{id}`, `PUT /v1/users/{id}/password` |
| `users <id:int> avatar` | `--file` (required) | `PUT /v1/users/{id}/avatar` |
| `users <id:int> avatar delete` | | `DELETE /v1/users/{id}/avatar` |
| `users <id:int> friends list` | | `GET /v1/users/{id}/friends` |
| `users <id:int> blocks list` | | `GET /v1/users/{id}/blocks` |
| `users <id:int> silence` | `--duration` (required), `--reason` | `PUT /v1/users/{id}/silence` |
| `users <id:int> unsilence` | | `DELETE /v1/users/{id}/silence` |
| `users <id:int> sessions list` | `--state` (`all`, `online`, `offline`), `--types`, `--offset`, `--limit` | `GET /v1/users/{id}/sessions` |
| `users <id:int> sessions <sid:long>` | | `GET /v1/users/{id}/sessions/{sid}` |
| `users <id:int> sessions <sid:long> delete` | | `DELETE /v1/users/{id}/sessions/{sid}` |
| `users <id:int> sessions delete` | | `DELETE /v1/users/{id}/sessions` |
| `users <id:int> delete` | | `DELETE /v1/users/{id}` |

`--admin` on `users create` gives the account every privilege; without it the account has `--privileges`, or the default
privileges when that is left out. `--rank` sets the rank in the mode named by `--mode` (default `standard`), and `0` shows
no rank. Setting `--password` closes every session of the account. `--types` takes session kinds by name, such as
`stable,irc`.

### Channels, rooms and matches

| Command | Options | Offline | API route |
| --- | --- | --- | --- |
| `channels list` | | yes | `GET /v1/channels` |
| `channels create` | `--name` (required, starts with `#`), `--topic`, `--readPrivileges`, `--writePrivileges`, `--autoJoin`, `--visible` | yes | `POST /v1/channels` |
| `channels <name> set` | the same fields without `--name` | yes | `PATCH /v1/channels/{name}` |
| `channels <name> delete` | | yes | `DELETE /v1/channels/{name}` |
| `rooms list` | `--query`, `--offset`, `--limit` | no | `GET /v1/rooms` |
| `rooms create` | `--name` (required), `--password`, `--private` | no | `POST /v1/rooms` |
| `rooms <id:int>` | | no | `GET /v1/rooms/{id}` |
| `rooms <id:int> <command>` | the fields of the room command | no | `POST /v1/rooms/{id}/<command>` |
| `matches list` | `--query` (`ended:` and `private:`), `--offset`, `--limit` | yes | `GET /v1/matches` |
| `matches <id:int>` | | yes | `GET /v1/matches/{id}` |

The room commands are `close`, `lock`, `unlock`, `size`, `set`, `name`, `password`, `private`, `map`, `mods`, `move`,
`team`, `host`, `clearhost`, `kick`, `ban`, `unban`, `invite`, `addref`, `removeref`, `start`, `timer`, `aborttimer` and
`abort`. `help rooms <id> <command>` shows the options of each. They run as the operator, who passes every privilege check.

### Beatmaps, scores and content

| Command | Options | Offline | API route |
| --- | --- | --- | --- |
| `beatmapsets list` | `--query`, `--offset`, `--limit` | yes | `GET /v1/beatmapsets` |
| `beatmapsets <id:int>` | | yes | `GET /v1/beatmapsets/{id}` |
| `beatmapsets create` | `--file` (required, an `.osz`) | yes | `POST /v1/beatmapsets` |
| `beatmapsets <id:int> set` | `--status` (`ranked`, `approved`, `qualified`, `loved`, `pending`, `wip`, `graveyard`), `--visible`, `--locked` | yes | `PATCH /v1/beatmapsets/{id}` |
| `beatmapsets <id:int> delete` | | yes | `DELETE /v1/beatmapsets/{id}` |
| `beatmapsets reload` | | no | `POST /v1/beatmapsets/reload` |
| `beatmaps <id:int>` | | yes | `GET /v1/beatmaps/{id}` |
| `scores list` | `--beatmap`, `--user`, `--offset`, `--limit` | yes | `GET /v1/scores` |
| `scores <id:int>` | | yes | `GET /v1/scores/{id}` |
| `scores recalculate` | `--all` | no | `POST /v1/scores/performance/recalculate` |
| `menu banners list` | | yes | `GET /v1/menu/banners` |
| `menu banners create` | `--image` (required), `--url` (required), `--begins`, `--expires` (ISO 8601) | yes | `POST /v1/menu/banners` |
| `menu banners <image> delete` | | yes | `DELETE /v1/menu/banners/{image}` |
| `menu seasonals list` | | yes | `GET /v1/menu/seasonals` |
| `menu seasonals create` | `--image` (required) | yes | `POST /v1/menu/seasonals` |
| `menu seasonals <image> delete` | | yes | `DELETE /v1/menu/seasonals/{image}` |
| `menu icon` | | yes | `GET /v1/menu/icon` |
| `menu icon set` | `--image`, `--url` | yes | `PUT /v1/menu/icon` |
| `menu icon delete` | | yes | `DELETE /v1/menu/icon` |
| `faqs list` | | yes | `GET /v1/faqs` |
| `faqs <entry>` | | yes | `GET /v1/faqs/{entry}` |
| `faqs <entry> set` | `--file` (required, a text file) | yes | `PUT /v1/faqs/{entry}` |
| `faqs <entry> delete` | | yes | `DELETE /v1/faqs/{entry}` |
| `screenshots list` | `--offset`, `--limit` | yes | `GET /v1/screenshots` |
| `screenshots <id> delete` | | yes | `DELETE /v1/screenshots/{id}` |

`beatmapsets reload` recomputes the metadata of every beatmap, star rating included, and `scores recalculate` calculates
the pp of stored scores that have none, or of every passed score with `--all`. Both run in the background, one at a time,
and log their progress.

## The dashboard

The dashboard shows ten tabs in this order. Every action of a tab is one of the commands above.

| Tab | Shows |
| --- | --- |
| Console | The log as it is written and the command box |
| Monitor | CPU, memory and connection graphs of the server process, then one cell per diagnostics category; the history is the last 15 minutes |
| Users | Accounts online and offline |
| Beatmaps | Beatmaps grouped by set; actions apply to the whole set |
| Lobby | Open rooms and ended ones |
| Chat | Channels, their messages since the server started and their members; messages are sent as BasilBot |
| Scores | Scores, newest first |
| Sessions | Open sessions, one group per kind: osu! stable, tournament client, IRC and the HTTP API |
| Settings | Server (`general`, `cors`, `uploads`), Accounts (`locks`, `sessions`, `rateLimits`), Gameplay (`beatmaps`, `multiplayer`, `rooms`, `bot`), Dashboard (the colour theme, kept in `Data/tuisettings.json`) and Configuration (the effective deployment configuration with the source of each value, secrets hidden) |
| About | Version, licence and the update status, with a button to check now |

### Keys

Every mouse action has a keyboard equivalent. `Alt+Left` does what `Esc` does, for terminals that delay `Esc`. A dialog
takes the keys first.

| Key | Does |
| --- | --- |
| `F1` to `F10`, `Alt+1` to `Alt+0` | Switch to a tab |
| `Ctrl+Left`, `Ctrl+Right` | Previous or next tab |
| `Tab`, `Shift+Tab` | Next or previous pane |
| `Ctrl+R` | Reload the tab in view |
| `Ctrl+End` | Follow the newest line (Console, Chat) |
| `Esc` or `Alt+Left` | Close the top thing: dialog, detail, search text |
| `Ctrl+C` | First press with nothing typed warns and opens a 3 second window; a second press starts the graceful shutdown. With `--console 0` the first press shuts down. During the shutdown, after 30 seconds, one more press forces the exit and may lose data. |
| `Ctrl+P`, `Ctrl+Q` | In an attached container, detach and leave the server running |

In the list tabs (Users, Beatmaps, Lobby, Scores, Chat):

| Key | Does |
| --- | --- |
| `Up`, `Down`, `PageUp`, `PageDown`, `Home`, `End` | Move the selection |
| `Enter` | Open the detail; on a group title, fold or open the group |
| `/` or `Ctrl+F` | Focus the search |
| `?` then `Enter` in the search | Show the search syntax of the tab |
| `Esc` or `x` with a detail open | Go back one step, or close the detail |

In the Console tab, typing opens a popup of up to 8 matching commands or arguments; `Tab` or `Enter` accepts one, `Up` and
`Down` move in the popup, and with the popup closed they walk the history. `Enter` runs the line and `Esc` closes the
popup or clears the line. In Chat, `Tab` moves between the channels, the message box and the members, `Enter` sends,
`Ctrl+B` shows or hides the members, and `Ctrl+D` shows the channel detail. In Settings, `Left` and `Right` change
category, `Enter` saves a text field and `Space` or `Enter` toggles a switch.

### Start options

| Option | Does |
| --- | --- |
| `--console 1` | Dashboard and command box. The default. |
| `--console 0` | Log lines on standard output, no dashboard. |
| `--nocolor` | Monochrome dashboard with a fixed theme; the `theme` command is refused. `NO_COLOR` does the same. |
| `--ascii` | The dashboard in ASCII characters only. |

The server falls back to `--console 0` by itself when standard input or output is redirected or `TERM` is `dumb`.
`--nogui` and `--noconsole` are refused. Any other argument that is not a known option or a setting such as
`--Basil:Server:Domain=example.org` is refused with exit code `2`.
