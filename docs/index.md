# Basil documentation

Basil is an osu! (stable) server built for multiplayer. This documentation is organized by the kind of page first
(tutorials, how-to guides, reference, explanation) and by the module of the system second. Every page says on its
second line whether it is written for operators, who run a server and support the people who connect to it, or for
developers, who change Basil itself. [Write documentation](how-to/development/write-documentation.md) explains the
layout and the rules.

## Run a server

If you run Basil for your community or your tournament, start with
[Run your first server](tutorials/servers/run-your-first-server.md), then
[Connect the osu! client](tutorials/servers/connect-osu-client.md). After that, the how-to guides cover each task,
[Configuration](reference/servers/configuration.md) lists every setting, and
[What Basil is](explanation/servers/what-basil-is.md) tells you what the server does and does not do.

## Develop Basil

If you change Basil, start with [Make your first change](tutorials/development/make-your-first-change.md), then read
[Architecture](explanation/development/architecture.md) and the explanation page of the module you touch. The rules
for code, tests and documentation are the how-to guides under `development`. Coding agents follow the same pages;
[`AGENTS.md`](../AGENTS.md) tells them which page to read before touching each area.

## Generated references

A running server describes its own surfaces on its `api.` host, and the same pages are published on
[GitHub Pages](https://thnhmai06.github.io/osuBasil/). These pages are not repeated in Markdown.

| Reference | Address |
| --- | --- |
| HTTP API | `/docs/api/` |
| BasilBot commands | `/docs/bot/` |
| IRC server | `/docs/irc/` |

## Tutorials

| Module | Page | Audience |
| --- | --- | --- |
| servers | [Run your first server](tutorials/servers/run-your-first-server.md) | Operators |
| servers | [Connect the osu! client](tutorials/servers/connect-osu-client.md) | Operators |
| development | [Make your first change](tutorials/development/make-your-first-change.md) | Developers |

## How-to guides

| Module | Page | Audience |
| --- | --- | --- |
| servers | [Deploy with Docker](how-to/servers/deploy-with-docker.md) | Operators |
| servers | [Configure HTTPS](how-to/servers/configure-https.md) | Operators |
| servers | [Update and back up](how-to/servers/update-and-back-up.md) | Operators |
| servers | [Manage from the console](how-to/servers/manage-from-console.md) | Operators |
| servers | [Troubleshoot](how-to/servers/troubleshoot.md) | Operators |
| servers | [Build an API client](how-to/servers/build-an-api-client.md) | Operators |
| users | [Manage staff privileges](how-to/users/manage-staff-privileges.md) | Operators |
| users | [Silence a user](how-to/users/silence-a-user.md) | Operators |
| sessions | [Help players connect](how-to/sessions/help-players-connect.md) | Operators |
| multiplayer | [Run a tournament room](how-to/multiplayer/run-a-tournament-room.md) | Operators |
| chat | [Connect an IRC client](how-to/chat/connect-irc-client.md) | Operators |
| bot | [Use BasilBot](how-to/bot/use-basilbot.md) | Operators |
| bot | [Reword replies](how-to/bot/reword-replies.md) | Operators |
| bot | [Add a bot command](how-to/bot/add-a-bot-command.md) | Developers |
| development | [Write C#](how-to/development/write-csharp.md) | Developers |
| development | [Design application code](how-to/development/design-application-code.md) | Developers |
| development | [Add persistence](how-to/development/add-persistence.md) | Developers |
| development | [Write tests](how-to/development/write-tests.md) | Developers |
| development | [Write documentation](how-to/development/write-documentation.md) | Developers |
| development | [Add an endpoint](how-to/development/add-an-endpoint.md) | Developers |
| development | [Work with issues](how-to/development/work-with-issues.md) | Developers |

## Reference

| Module | Page | Audience |
| --- | --- | --- |
| servers | [Configuration](reference/servers/configuration.md) | Operators |
| servers | [Console commands](reference/servers/console-commands.md) | Operators |
| servers | [Logs](reference/servers/logs.md) | Operators |
| servers | [Generated references](reference/servers/generated-references.md) | Operators |
| servers | [osu! stable wire](reference/servers/osu-stable-wire.md) | Developers |
| servers | [IRC wire](reference/servers/irc-wire.md) | Developers |
| servers | [Response envelope](reference/servers/response-envelope.md) | Developers |
| users | [Privileges](reference/users/privileges.md) | Operators, Developers |
| development | [Terminology](reference/development/terminology.md) | Developers |
| development | [Project graph](reference/development/project-graph.md) | Developers |
| development | [Design patterns](reference/development/design-patterns.md) | Developers |

## Explanation

| Module | Page | Audience |
| --- | --- | --- |
| servers | [What Basil is](explanation/servers/what-basil-is.md) | Operators, Developers |
| servers | [Edge and nginx](explanation/servers/edge-and-nginx.md) | Operators |
| servers | [Edge](explanation/servers/edge.md) | Developers |
| servers | [Gateway](explanation/servers/gateway.md) | Developers |
| servers | [Hosts](explanation/servers/hosts.md) | Developers |
| servers | [Server-Sent Events](explanation/servers/sse.md) | Developers |
| servers | [Assets](explanation/servers/assets.md) | Developers |
| servers | [Logging](explanation/servers/logging.md) | Developers |
| users | [Identity and privileges](explanation/users/identity-and-privileges.md) | Developers |
| users | [Accounts and staff](explanation/users/accounts-and-staff.md) | Operators |
| sessions | [Sessions](explanation/sessions/sessions.md) | Developers |
| anticheat | [Anticheat](explanation/anticheat/anticheat.md) | Developers |
| beatmaps | [Beatmap ingestion](explanation/beatmaps/beatmap-ingestion.md) | Developers |
| scores | [Scores](explanation/scores/scores.md) | Developers |
| multiplayer | [Multiplayer](explanation/multiplayer/multiplayer.md) | Developers |
| multiplayer | [Rooms and tournaments](explanation/multiplayer/rooms-and-tournaments.md) | Operators |
| chat | [Chat](explanation/chat/chat.md) | Developers |
| diagnostics | [Diagnostics](explanation/diagnostics/diagnostics.md) | Developers |
| bot | [BasilBot](explanation/bot/basilbot.md) | Developers |
| development | [Architecture](explanation/development/architecture.md) | Developers |
| development | [Persistence](explanation/development/persistence.md) | Developers |
