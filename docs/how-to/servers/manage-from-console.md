# Manage from the console

Audience: Operators

Use this page to look at a running server and change it from the terminal: the dashboard with its command box, and the
same commands from a shell. The console is the one entry point that skips the privilege checks, because whoever sits at
it owns the machine. It is how the first administrator is made and how an operator repairs a server whose accounts cannot
sign in. Every command is listed in [Console commands](../../reference/servers/console-commands.md).

## Open the dashboard

The dashboard runs in the terminal where the server was started. With Docker, attach to it:

```bash
docker compose attach basil
```

The screen shows a row of tabs, the page of the tab in view and a line of key hints. Leave it with `Ctrl+P` then
`Ctrl+Q`, which keeps the server running. `Ctrl+C` is the way to stop the server: the first press, with nothing typed,
shows a warning and opens a three second window in which a second press starts the graceful shutdown.

The server starts without the dashboard, printing log lines instead, when its input or output is redirected (under
systemd, for instance), when `TERM` is `dumb`, or when it is started with `Basil --console 0`. `--nocolor` or the
`NO_COLOR` variable makes the dashboard monochrome, and `--ascii` draws it with ASCII characters only, which helps over
a poor SSH connection.

## Read the tabs

The dashboard has ten tabs. `F1` to `F10`, or `Alt+1` to `Alt+0`, jump to one, and `Ctrl+Left` and `Ctrl+Right` move
between them.

| Tab | What you use it for |
| --- | --- |
| Console | The log as it is written, and the command box |
| Monitor | The server's own CPU, memory and connection graphs, and the diagnostics counters |
| Users | Accounts, online and offline |
| Beatmaps | Beatmaps grouped by set |
| Lobby | Open rooms and ended ones, with the actions of a room's managers |
| Chat | Channels, their messages since the server started and their members; what you send goes out as BasilBot |
| Scores | Scores, newest first |
| Sessions | Open sessions of the osu! client, the tournament client, IRC and the HTTP API |
| Settings | The server's settings and the read-only configuration |
| About | The version, the licence and the update status |

The list tabs show their items in groups, search while you type (`/` or `Ctrl+F` focuses the search box, and `?` then
`Enter` shows the syntax of the tab), and reload with `Ctrl+R`. `Enter` or a click on an item opens its detail under the
list, with the actions that item allows as buttons: the ones that lead to another tab come first, the ones that end
something, such as kicking a player or closing a session, come last in red. `Esc` closes the detail. Every action of every
tab is also a console command, so anything you do with the mouse can be repeated in a script.

## Run a command

In the Console tab, type in the command box. A popup lists the matching commands and arguments as you type; `Tab` accepts
one, `Up` and `Down` walk the history, and `Enter` runs the line. `help` lists every command, and `help <command>` shows
the options of one.

The same command works from a shell, using the program's own executable:

```bash
Basil users 5 silence --duration 30m --reason "spam"
```

In Docker, run it inside the container:

```bash
docker compose exec basil ./Basil users 5 silence --duration 30m --reason "spam"
```

Both forms print the same text and return the same exit code. An account can be named instead of numbered, so
`users alice set --country vn` works. When the server is running, the shell command is handed to it through a local
socket. When it is not, only the commands marked as offline in the reference run, directly against the database, which
is how you create the first account on a server that is still stopped:

```bash
docker compose run --rm basil ./Basil users create --username admin --password <password> --admin
```

Never run an offline command while another server process uses the same database, because the running server's live
state would not know about the change.

## Common tasks

Create an administrator, or any account:

```bash
Basil users create --username admin --password <password> --admin
Basil users create --username alice --password <password> --country vn
```

Reset a password. Every session of the account is closed, so the player signs in again with the new one:

```bash
Basil users alice set --password <new password>
```

Give or change privileges, with names joined by commas:

```bash
Basil users alice set --privileges player,supporter,tournament
```

Silence and unsilence a player, and close their sessions:

```bash
Basil users alice silence --duration 2h --reason "spam"
Basil users alice unsilence
Basil users alice sessions delete
```

Lock new registrations, or open them again. The four locks are `accounts`, `rooms`, `beatmapsets` and `profiles`:

```bash
Basil settings locks set --accounts true
Basil settings locks set --accounts false
```

Change a policy setting. Nested fields are written with dots, durations as `30m`, `12h` or `7d`, and sizes in `MB`:

```bash
Basil settings                              # every category
Basil settings uploads                      # one category
Basil settings bot set --commandPrefix "?"
Basil settings multiplayer set --rounds.scoreWait 15s
```

Announce to everyone online, or to some accounts:

```bash
Basil announce create --text "The server restarts in ten minutes."
Basil announce create --text "Please join the lobby." --to 5,9
```

Recompute difficulty and pp. Both run in the background, one at a time, and log their progress:

```bash
Basil beatmapsets reload
Basil scores recalculate
Basil scores recalculate --all
```

Add a beatmapset from an archive, or drop the `.osz` into `Data/Beatmapsets/` while the server runs and wait a few
seconds:

```bash
Basil beatmapsets create --file /path/to/set.osz
```

Shut the server down. It asks for confirmation unless you add `--now`:

```bash
Basil shutdown
```

## The settings tab

The Settings tab groups the policy settings into Server (general, cors, uploads), Accounts (locks, sessions, rate limits),
Gameplay (beatmaps, multiplayer, rooms, bot), Dashboard (the colour theme) and Configuration. Each field saves when you
press `Enter` or toggle it, and applies at once without a restart. Configuration lists the effective deployment
configuration with the source of every value (file, environment variable or command line), and hides secrets. Changing a
deployment value happens in `Data/appsettings.json` or the environment, as
[Configuration](../../reference/servers/configuration.md) describes.

## Check

A command that worked prints a confirmation line and returns exit code `0`; in a script check `$?`. A refusal prints
`error: <message>` in plain words and returns `1`, an input that cannot be understood returns `2`, a command that needs a
running server when none runs returns `3`, and a declined confirmation returns `4`. A command that prints a confirmation
has already stored its change.
