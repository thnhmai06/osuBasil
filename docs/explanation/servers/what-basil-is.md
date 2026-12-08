# What Basil is

Audience: Operators, Developers

Basil is a lightweight [osu!](https://osu.ppy.sh/) (stable) backend platform built for multiplayer. This page says what
problem it solves, what it does and what it leaves out on purpose, and the ideas the rest of the documentation rests on. It
is the page to read before you decide whether Basil fits the server you want to run.

## Why Basil exists

A tournament played on a LAN still depends on the official server when it uses osu! stable as it ships. When the line to
the Internet fails or is busy with other traffic, play and operations suffer with it. The official server also offers no
live feed of the players' input, the current score or the state of a room, so production staff read the game's memory to
feed the broadcast, and a small compatibility change breaks that chain.

Basil answers these problems with three goals:

1. Run on its own, with no online infrastructure or third-party service, so that the event can be cut off from the
   Internet.
2. Give players, at home on that network, an environment and infrastructure as close to the official server as possible.
3. Feed match data in real time to management tools and overlays, which the official server does not do.

Staff also need control: a way to open and manage rooms, to see a match as it happens, to collect its result, and to
build tools around it. A general private server carries a lot besides that, such as ranking ladders, clans, a web front
end and a public API. Each of those costs upkeep, storage and testing, and none helps a match.

Basil keeps only what multiplayer needs. It is built on [bancho.py](https://github.com/osuAkatsuki/bancho.py) and follows
the way that project talks to the osu! client, but it is not a port of it. A bancho.py feature belongs in Basil only when a match or a tournament needs it.

## What Basil does

The server provides the core capabilities of a multiplayer backend: accounts and sessions, privileges, rooms and matches,
chat, scores, beatmaps, and the events that other programs can follow. Players use it with the osu! stable client and, for
chat, with ordinary IRC clients. Tournament tools, overlays and bots are separate programs that sign in as ordinary users
through the HTTP API and see what their account's privileges allow. The server runs the same with or without them.

- Players sign in from the osu! stable client, play, spectate, chat, open normal rooms and submit scores. The
  tournament client signs in with an account that holds the `Tournament` privilege.
- Referees and creators run tournament rooms from the game, from chat commands, or from a tool that uses the API.
- BasilBot is part of the server: a built-in chat user that answers commands such as `!mp` and announces round and room
  events. A command runs with the privileges of the person who typed it, never with the bot's own.
- Moderators silence players and manage accounts and content, developers change the server's settings, and owners grant
  the staff privileges. The roles are in [Accounts and staff](../users/accounts-and-staff.md).
- The operator manages the machine with the console, a terminal dashboard and a set of commands that skip the privilege
  checks. [Manage from the console](../../how-to/servers/manage-from-console.md) covers it.

Basil keeps its live objects in memory and its records in PostgreSQL. Stored files, such as beatmapsets, replays and
avatars, live in a local `Data/` folder. It needs no other service, and it runs offline: beatmaps are served only from
`Data/`, with no mirror and no call to the osu! API, and a beatmap the server does not hold answers `404`. The server
calculates difficulty and performance points with ppy's osu!lazer rulesets and stores the pp with each score, but pp is
only displayed: it never ranks a player, orders a leaderboard or decides who wins a match.

## What Basil leaves out

The following are out of scope. The reasons are given so that you do not wait for them.

| Not provided | Reason |
| --- | --- |
| osu! lazer | Basil serves the stable client only and does not support lazer. |
| osu-web API v1 and v2, OAuth, API keys | Basil has its own HTTP API in which a client signs in as a user and acts with that user's privileges. Reproducing osu-web has no use in a tournament. |
| Clans, a public profile site, teams, contests | There is no use for them in a match, and each needs storage and upkeep. |
| Mappool commands, scrim engines and automatic referees (`!pool`, `!mp scrim`, `autoref`) | They need persistence and rules that Basil does not have; tournament tools built on the API fill this role. |
| Personal account chat commands (`!reconnect`, `!changename`, `!apikey`) | They are outside multiplayer. |
| Multi-account detection, hardware bans and verification grants | The server does not judge who owns which account. |
| Blocking old clients, geolocating a player from the address | The server does not choose which client versions may sign in, and a player's stored country is the source. |
| Messages to a player who is offline | A private message is delivered to someone who is online and is not kept. |
| Seating or hosting a room through the API | Taking a slot needs an osu! client. The API manages rooms with the caller's own privileges but does not play. |
| TLS, certificates and per-address limits inside the server | nginx in front of Basil holds them. |
| Self-updating and restarting | Basil ships as a container image. It reports a newer release and the operator updates the image. |

A few endpoints that the osu! client may call, such as favourites and ratings, answer with an empty or fixed reply so that
the client does not fail. They are not features.

## Relation to bancho.py and the osu! project

The names of the client's endpoints and the shape of their answers follow bancho.py, because the osu! client expects
them. What happens inside is Basil's own. Basil is not affiliated with, endorsed by or connected to osu! (ppy Pty Ltd) or
to bancho.py (Akatsuki). The project name comes from the character Basil of the game OMORI, and the mascot artwork depicts
the same character; Basil is not affiliated with, endorsed by or connected to OMORI or its developer, OMOCAT. All
character rights belong to their owners.

## Design

Basil is built in layers that depend only downward: a domain with the rules of each object, application modules that
coordinate objects, infrastructure that provides the database and files, and four transport hosts for the osu! client, IRC,
the HTTP API and the console. A host only translates its wire into messages of the system and sends the answer back; the
rules live in the domain and are the same whichever door a request comes through. A guard in front of the hosts limits
each user and protects the server's capacity. [Architecture](../development/architecture.md) is the page for the full
picture, and [Hosts](hosts.md) and [Gateway](gateway.md) describe the two parts an operator meets most.

In front of all of it stands nginx. It ends TLS, holds the per-address limits and serves stored files, and Basil speaks
plain HTTP and plain IRC to it on a private network. [Edge and nginx](edge-and-nginx.md) is the operator's view of that
arrangement.

## Invariants

- Basil serves osu! stable only, and a feature is added because multiplayer or a tournament needs it.
- Every action is done by an account and checked against that account's privileges. The console is the one exception,
  because whoever sits at it owns the machine.
- The server needs only PostgreSQL and its own `Data/` folder, and works offline.
- pp is shown and never decides a ranking, a leaderboard order or a match result.
- No tool acts for another account: a tournament overlay, a bot and a chat command each use the privileges of the account
  that signed in.

## Related code

- [`src/Basil/`](../../../src/Basil/): the entry point that assembles and runs the server
- [`src/Basil.Host.Stable/`](../../../src/Basil.Host.Stable/), [`src/Basil.Host.Irc/`](../../../src/Basil.Host.Irc/), [`src/Basil.Host.Rest/`](../../../src/Basil.Host.Rest/), [`src/Basil.Host.Cli/`](../../../src/Basil.Host.Cli/): the four transport hosts
- [`docker-compose.yml`](../../../docker-compose.yml): the stack an operator runs
