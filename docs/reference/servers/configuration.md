# Configuration

Audience: Operators

This page lists every setting an operator can change, the environment variables of the Docker stack, the folders beside the
executable, and the reply files. The deployment keys come from the shipped `appsettings.json` and the options the server
reads at start. The policy settings come from the server's settings categories and carry their built-in defaults. How to
deploy and update is in [Deploy with Docker](../../how-to/servers/deploy-with-docker.md) and
[Update and back up](../../how-to/servers/update-and-back-up.md).

## Two kinds of settings

Deployment settings describe the machine: the domain, the ports, the trusted proxies, the database and the log files. They
live in `Data/appsettings.json`, in environment variables and on the command line, and most apply at the next start.
Policy settings describe how the running server treats its users: locks, rate limits, upload sizes, session retention and
the bot prefix. They are stored in the database, change through the API or the console and apply at once.

## Deployment settings

### Where they come from

Later sources win over earlier ones:

1. `Data/appsettings.json`
2. `Data/appsettings.<Environment>.json`, where the environment is the value of `ASPNETCORE_ENVIRONMENT` (the Compose file sets
   `Production`); optional
3. environment variables, with a double underscore standing for the colon (`Basil__Server__Domain` is `Basil:Server:Domain`)
4. command-line arguments (`--Basil:Server:Domain=example.org`)

The file is strict JSON, with no comments and no trailing commas, and `Data/appsettings.schema.json` describes every key.
Relative paths, such as `Logging:File:Location`, are relative to the executable. Secrets such as the connection strings
come from the environment only; the shipped file holds none.

### Keys

| Key | Default | Meaning |
| --- | --- | --- |
| `Kestrel:Endpoints:<name>:Url` | `http://0.0.0.0:8080` (name `Http`) | Where the web server listens, in plain HTTP behind nginx. Port `0` picks a free port. |
| `AllowedHosts` | `*` | The host names the web server accepts. |
| `ConnectionStrings:Write` | none, required | Npgsql connection string for changes and migrations. Basil stops at start, naming this variable, when it is empty. |
| `ConnectionStrings:Read` | empty | Npgsql connection string for reads, which may point at a replica. Empty uses `Write`. |
| `Basil:Database:Write:PoolSize` | `8` | Simultaneous writing connections. |
| `Basil:Database:Read:PoolSize` | `0` | Cap of the reading pool; `0` keeps the driver's default. |
| `Basil:Server:Name` | `Basil` | The name the server calls itself, used as the OpenTelemetry service name. |
| `Basil:Server:Domain` | `basil.local` | The public domain. Every host name of the server is a label in front of it. |
| `Basil:Server:TrustedProxies` | `["127.0.0.1", "::1"]` | Addresses and CIDR ranges of the reverse proxy. Only they may tell Basil the client address, country and scheme, and open IRC connections. The Compose file sets `Basil__Server__TrustedProxies__0` to `172.28.0.0/24`, the Compose network. |
| `Basil:Server:Irc:Port` | `6667` | The internal plain TCP port of IRC, reached only through nginx on `6697`. `0` picks a free port. |
| `Basil:Server:Files:AccelPrefix` | empty | The nginx location that serves the `Data` and `Cache` folders, each below it under its own name. The Compose file sets `/_files/`. When empty, Basil sends stored files itself. |
| `Basil:Assets:CacheDirectory` | `Cache/Previews` | The folder for the temporary files made while audio previews are built. |
| `Basil:Updates:CheckOnStartup` | `true` | Check at start whether a newer release exists. The check only reports it. |
| `Basil:Updates:Source` | `https://github.com/thnhmai06/osuBasil` | The GitHub repository whose latest release is compared with the running version. |
| `Logging:LogLevel` | see [Logs](logs.md#levels) | The lowest level written, for `Default` and for each source prefix. |
| `Logging:SlowRequest` | `00:00:01` | An HTTP request slower than this is logged as a warning. |
| `Logging:QueueCapacity` | `10000` | Log events waiting for the writer before the newest are dropped. |
| `Logging:File:Enabled` | `true` | Write log files. |
| `Logging:File:Location` | `Logs` | The log folder. |
| `Logging:File:Rolling:Interval` | `Day` | A new file starts after this interval. |
| `Logging:File:Rolling:MaxSize` | `100MB` | A new file starts at this size. |
| `Logging:File:Retention:MaxAge` | `14.00:00:00` | Delete files older than this. |
| `Logging:File:Retention:MaxFiles` | `30` | Keep at most this many files. |
| `Logging:File:Retention:MaxSize` | `1GB` | Keep at most this much in total. |
| `OpenTelemetry:OtlpEndpoint` | none | The OTLP endpoint to export to. |
| `OpenTelemetry:Metrics`, `Traces`, `Logs` | `false` | Which signals to export. |

Pool size and timeouts of the database driver belong in the connection string, for example
`Host=postgres;Database=basil;Username=basil;Password=...;Maximum Pool Size=40;Timeout=15;Command Timeout=30`. Basil has no
setting of its own for them beyond the two pool sizes above.

### The Docker stack

The Compose file reads two variables from `.env` and passes these to the `basil` container.

| Variable | Set from | Meaning |
| --- | --- | --- |
| `POSTGRES_PASSWORD` | `.env`, required | The database password. Compose builds both connection strings from it. PostgreSQL takes it the first time it starts, so changing it later does not change an existing database. |
| `BASIL_DOMAIN` | `.env`, default `basil.local` | Becomes `Basil__Server__Domain`. |
| `ASPNETCORE_ENVIRONMENT` | Compose file | `Production`. |
| `ConnectionStrings__Write`, `ConnectionStrings__Read` | Compose file | `Host=postgres;Port=5432;Database=basil;Username=basil;Password=<POSTGRES_PASSWORD>`. |
| `Basil__Server__TrustedProxies__0` | Compose file | `172.28.0.0/24`. |
| `Basil__Server__Files__AccelPrefix` | Compose file | `/_files/`. |

The container's time zone, which sets the time shown in the log, follows the `TZ` variable when you add one.

### When changes apply

The server watches the configuration files. `Logging:LogLevel` and `Basil:Updates` apply while the server runs. `Kestrel`,
`ConnectionStrings`, `OpenTelemetry`, `Logging:File`, `Logging:SlowRequest`, `Logging:QueueCapacity`, `Basil:Server`,
`Basil:Database` and `Basil:Assets` are read once at start; a change to one is logged as a warning that names the section and says it needs a
restart, and takes effect at the next start. Environment variables and command-line arguments are read at start only.

## The Data folder

Basil keeps its files in `Data/`, `Cache/`, `Logs/` and `Temp/`, beside the executable. In the container these are under
`/app`, and the Compose file mounts the first three from `docker-data/`. The folders have fixed names and places.

| Path | Holds | Safe to delete? |
| --- | --- | --- |
| `Data/appsettings.json`, `appsettings.schema.json` | The deployment settings and their schema | A deleted file returns with its default content at the next start |
| `Data/metadata.json` | The layout version of `Data/`, currently `1` | No |
| `Data/tuisettings.json` | The dashboard's colour theme, written when you change the theme | Yes |
| `Data/Localizations/` | `bot.json` and `irc.json`, the wording of BasilBot and the IRC server | Yes, the default wording returns |
| `Data/Replays/` | Submitted replays | Only if you mean to lose them |
| `Data/Avatars/` | User avatars | Only if you mean to lose them |
| `Data/Beatmapsets/` | One folder per beatmapset with its archive and files | Only if you mean to remove beatmaps |
| `Data/Menu/Banners/`, `Menu/Seasonals/`, `Menu/Icon/` | The main-menu banners, seasonal backgrounds and icon | Optional |
| `Data/Faqs/` | The FAQ texts that `!faq` answers with | Optional |
| `Data/Screenshots/` | Uploaded screenshots | Optional |
| `Cache/` | Covers, difficulty attributes and audio previews, all rebuilt on demand | Yes, while the server is stopped |
| `Logs/` | The log, see [Logs](logs.md) | Yes |
| `Temp/` | The control socket `basil.sock` used by the shell commands | Not by hand |

A fresh install ships one menu banner and one seasonal background in `Data/Menu`. At every start Basil copies each shipped
file that is missing from `Data/` and never overwrites one, so your edits survive an update.

`Data/metadata.json` holds `{ "layout": 1 }`. At start Basil brings an older layout forward and writes the version when
every step succeeded. It refuses to start, with one sentence saying why, when `Data/` has a newer layout than it knows, or
when the database has applied a migration it does not know. Both mean an older version was started on the data of a newer
one; start the newer version again, or restore a backup.

### Beatmapsets

Drop an `.osz` archive, or a folder of loose set files, into `Data/Beatmapsets/` while the server runs, and it is imported
within a few seconds. A full check of the folder also runs at every start. Deleting a set's `archive.osz` removes the set,
and a standalone `.osu` file is not imported. Uploads through the API or `beatmapsets create` end up in the same folder.

### Reply files

`Data/Localizations/bot.json` and `irc.json` are JSON objects that map a reply name to its text, written as ICU
MessageFormat with named placeholders such as `{room}`. The server writes a file with the default wording when it is
missing and reloads it while running. A missing key keeps its default, an unreadable file leaves the last good wording in
use, and one invalid text falls back to its default. [Reword replies](../../how-to/bot/reword-replies.md) shows how.

## Policy settings

Policy settings are read with `GET /v1/settings` and changed with `PATCH /v1/settings/<category>`, or from the console
with `settings <category>` and `settings <category> set --field value`. They apply at once. Field names are camelCase. A
duration is written `30m`, `12h` or `7d` in the console, and a size in `KB`, `MB` or `GB` (a bare number is megabytes).
There are ten categories.

| Category | Field | Default | Meaning |
| --- | --- | --- | --- |
| `general` | `motd` | empty | The message of the day shown to players when they sign in. |
| `locks` | `accounts` | off | New accounts cannot be registered. |
| `locks` | `rooms` | off | New rooms cannot be opened. |
| `locks` | `beatmapsets` | on | Beatmapsets cannot be uploaded. |
| `locks` | `profiles` | off | Players cannot change their profile, avatar or password. |
| `sessions` | `retentionPeriod` | `90d` | How long an ended session is kept. |
| `uploads` | `oszMaxSize` | `100 MB` | Largest beatmapset archive. |
| `uploads` | `screenshotMaxSize` | `10 MB` | Largest screenshot. |
| `uploads` | `screenshotMaxSide` | `8192` | Largest screenshot width or height, in pixels. |
| `uploads` | `menuImageMaxSize` | `10 MB` | Largest menu banner, seasonal background or icon. |
| `uploads` | `avatarMaxSize` | `5 MB` | Largest avatar. |
| `uploads` | `avatarMaxSide` | `4096` | Largest avatar width or height, in pixels. |
| `beatmaps` | `scoreWait` | `5s` | How long a score submission waits for its pp before the score is stored without them. |
| `beatmaps` | `performanceTimeout` | `30s` | How long one difficulty or pp calculation may take before it gives up and leaves the values empty. |
| `beatmaps` | `beatmapWait` | `10s` | How long a request waits for the difficulty of a beatmap that is not calculated yet. |
| `multiplayer` | `rounds.scoreWait` | `10s` | How long a room waits for the scores of a finished round before it decides without the missing ones. |
| `rooms` | `maxTournamentRoomsPerAccount` | `32` | Most open tournament rooms one account may have created, from 1 to 1000. |
| `bot` | `commandPrefix` | `!` | The text that starts a BasilBot command in a channel. A private message to BasilBot is a command with or without it. |
| `cors` | `allowedOrigins` | empty | Web origins, such as `https://example.org`, whose pages may call the API from a browser. Empty allows none. |

A lock holds back the users who act on themselves. Whoever holds the privilege that manages the area passes it: a
Moderator for `accounts`, `beatmapsets` and `profiles`, and `Tournament` for `rooms`. With the shipped `beatmapsets` lock on,
only a Moderator can upload a beatmapset.

The `rateLimits` category holds the allowances and the load limits. How they are applied is explained in
[Gateway](../../explanation/servers/gateway.md).

| Field | Default | Meaning |
| --- | --- | --- |
| `login.maxAttempts` | `5` | Failed sign-ins of one account from one address within the window before it is locked out. |
| `login.window` | `15m` | The period failed attempts are counted over. |
| `login.lockout` | `15m` | How long the lockout lasts. |
| `registration.perServer.count`, `window` | `100` per `1h` | Accounts that may be registered on the whole server per window. |
| `poll.count`, `window` | `1200` per `1m` | Requests of one open osu! client's own poll, counted per session. |
| `windows.actions` | `1m` | Window of the actions allowance. |
| `windows.reads` | `1m` | Window of the reads allowance. |
| `windows.chat` | `5s` | Window of the chat allowance. |
| `windows.uploads` | `1m` | Window of the uploads allowance. |
| `windows.streams` | `1m` | Window of the streams allowance. |
| `allowances.<privilege>.<count>` | below | The counts of one privilege. |
| `admission.interactiveConcurrency` | `256` | Gameplay, chat, room and account requests handled at once. |
| `admission.listingConcurrency` | `32` | Listing, search and leaderboard requests handled at once. |
| `admission.scoresConcurrency` | `32` | Score list requests of the osu! client handled at once. |
| `admission.uploadConcurrency` | `8` | Uploads handled at once. |
| `admission.liveConcurrency` | `1024` | Live streams open at once across the server. |
| `admission.assetConcurrency` | `64` | Picture requests handled at once. |
| `admission.hardShedAbove` | `0.9` | The server load, above 0 and at most 1, from which work is refused and `/health` reports `shedding`. |
| `admission.busyRetryAfter` | `5s` | How long a refused client is told to wait. |

`allowances.<privilege>` takes `Player`, `Supporter`, `Moderator`, `Developer`, `Tournament` or `Owner`, each with the counts
`actions`, `reads`, `chat`, `uploadRequests`, `uploadBytesPerHour`, `streamsOpened` and `streamsOpen`. An empty count is the
Player's, a count of `0` or less is unlimited, and an account gets the highest count among its privileges.

| Count | Player | Moderator, Developer, Owner | Tournament |
| --- | --- | --- | --- |
| `actions` | 120 | 240 | 480 |
| `reads` | 300 | 600 | 1200 |
| `chat` | 10 | Player's | 40 |
| `uploadRequests` | 30 | Player's | 120 |
| `uploadBytesPerHour` | 1 GiB | Player's | 4 GiB |
| `streamsOpened` | 60 | Player's | 240 |
| `streamsOpen` | 20 | Player's | 80 |

`Supporter` has no counts of its own and takes the Player's.

## Command line

The executable takes `--console 0|1`, `--nocolor`, `--ascii`, and any setting as `--<Key>=<value>`. The console commands are
in [Console commands](console-commands.md#start-options).
