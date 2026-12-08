<div align="center">

<img src="assets/icon.png" width="160" alt="Basil">

# Basil

<sub><i>If [Akatsuki](https://github.com/osuAkatsuki/bancho.py) means dawn, then Basil is the sunflower that always
faces the sun.</i></sub>

**Your own [osu!](https://osu.ppy.sh/) server, built for multiplayer and tournaments.**

[![CI](https://img.shields.io/github/actions/workflow/status/thnhmai06/osuBasil/development.yml?branch=main&label=CI&style=flat-square)](https://github.com/thnhmai06/osuBasil/actions)
[![CodeFactor](https://www.codefactor.io/repository/github/thnhmai06/osubasil/badge/main?style=flat-square)](https://www.codefactor.io/repository/github/thnhmai06/osubasil/overview/main)
[![License](https://img.shields.io/github/license/thnhmai06/osuBasil?style=flat-square)](LICENSE.md)
[![Last commit](https://img.shields.io/github/last-commit/thnhmai06/osuBasil?style=flat-square)](https://github.com/thnhmai06/osuBasil/commits/main)
[![GitHub Release](https://img.shields.io/github/v/release/thnhmai06/osuBasil?sort=semver&logo=github&logoColor=white&style=flat-square)](https://github.com/thnhmai06/osuBasil/releases/latest)

</div>

Basil is a server for the osu! stable client. You run it on your own machine, point your players' osu! at it, and they
play, chat and run multiplayer matches there instead of on the official servers. It is made for communities and
tournament organizers who want full control over their matches: which maps exist, who may referee, and what happens to
the results.

> [!IMPORTANT]
> This project is not affiliated with, endorsed by, or connected to [osu!](https://osu.ppy.sh/)
> ([ppy Pty Ltd](https://ppy.sh/)) or [bancho.py](https://github.com/osuAkatsuki/bancho.py)
> ([Akatsuki](https://github.com/osuAkatsuki)). The name **"Basil"** comes from the character Basil in
> [OMORI](https://www.omori-game.com/), and the mascot artwork depicts the same character. This project is not
> affiliated with, endorsed by, or connected to OMORI or its developer, [OMOCAT](https://omocat.com/). All character
> rights belong to their respective owners.

## What it does

- **Multiplayer first.** Rooms work the way osu! players expect, and tournament rooms add a creator, referees, a password
  and a recorded match report.
- **Tournament ready.** Supports the [osu!tourney](https://osu.ppy.sh/wiki/en/osu%21_tournament_client/osu%21tourney)
  client and BasilBot, a [BanchoBot](https://osu.ppy.sh/wiki/en/BanchoBot)-style bot with `!mp` commands.
- **Works offline.** Beatmaps come from the server's own storage, never from the osu! website, so a LAN event needs no
  internet.
- **Familiar clients.** Players chat from the game or from any [IRC](https://osu.ppy.sh/wiki/en/Community/Internet_Relay_Chat)
  client, and download maps through [osu!direct](https://osu.ppy.sh/wiki/en/osu%21supporter#osu!direct).
- **Built to be extended.** Overlays and tournament tools talk to an HTTP API with live updates, described by an
  interactive reference.

Basil is deliberately smaller than the official server: there are no clans, no global rankings decided by pp, and no
osu! lazer support. [What Basil is](docs/explanation/servers/what-basil-is.md) explains what is in and what is out.

## Getting started

> [!TIP]
> You need [Docker Engine](https://docs.docker.com/engine/install/) on Linux or [Docker Desktop](https://docs.docker.com/desktop/)
> on Windows, macOS or Linux, and a domain name you control.

1. Follow [Run your first server](docs/tutorials/servers/run-your-first-server.md) to start Basil with Docker and
   create the first admin account.
2. Follow [Connect the osu! client](docs/tutorials/servers/connect-osu-client.md) to join your server from osu!.
3. Browse the [documentation](docs/index.md) for everything else: HTTPS, backups, tournaments, the console.

The HTTP API, BasilBot and IRC references are served by every running server at `api.<your domain>/docs/` and published
on [GitHub Pages](https://thnhmai06.github.io/osuBasil/).

Want to change Basil itself? Start with [CONTRIBUTING.md](CONTRIBUTING.md).

## Built with

[.NET 11](https://dot.net/) and [ASP.NET Core](https://asp.net/), [PostgreSQL](https://www.postgresql.org/) through
[Entity Framework Core](https://learn.microsoft.com/ef/core/), the official difficulty and performance calculation of
[osu!lazer](https://github.com/ppy/osu), [Scalar](https://scalar.com/) for the API reference, and
[nginx](https://nginx.org/) in front. Images are published on the
[Docker Hub](https://hub.docker.com/r/thnhmai06/osubasil).

## Credits

**Basil** is built on top of [**bancho.py**](https://github.com/osuAkatsuki/bancho.py)
by [Akatsuki](https://github.com/osuAkatsuki). Many thanks to the Akatsuki team for creating and maintaining the project
that laid the foundation and inspiration for Basil.

### Contributors

| [<img src="https://github.com/thnhmai06.png" width="100"><br><sub>**thnhmai06**</sub>](https://github.com/thnhmai06) |
|:--------------------------------------------------------------------------------------------------------------------:|
|                      <span title="Project Manager">👑</span> <span title="Developer">💻</span>                       |

## Star history

[![Star History Chart](https://api.star-history.com/chart?repos=thnhmai06/osuBasil&type=date&legend=top-left&sealed_token=wPQ_eLQYxDpC8IxGbg3aO7Pj4XQ1Pxr5Y16JLxzXZkGFuytVDcgJBdCUlsx9wbZzySsHPkAAj3L9OO5nOCpSebEGkL8fFpPoUwZSSgEHqj1RSWZgLn_G2Vuqc0itECn1WFYXPG74tJN9U1OzQoMcvyLnW8NBycp-yaxWQmDu-rlmTRVhvMpW3LGys9r1)](https://www.star-history.com/?repos=thnhmai06%2FosuBasil&type=date&legend=top-left)
