# Deploy with Docker

Audience: Operators

Use this page to run Basil for real: on your own domain, with a certificate you provide, and with the settings and data
kept where you can back them up. Docker Compose is the only supported way to run a server. If you have not run Basil
before, do [Run your first server](../../tutorials/servers/run-your-first-server.md) first. Why nginx sits in front of
Basil is in [Edge and nginx](../../explanation/servers/edge-and-nginx.md).

## What you need

Install [Docker Engine](https://docs.docker.com/engine/install/) with the
[Compose plugin](https://docs.docker.com/compose/install/linux/) on Linux, or
[Docker Desktop](https://docs.docker.com/desktop/), which includes Compose, on Windows, macOS or Linux. The server runs
in Linux containers, so the same stack runs on each of these.

## The stack

The repository's `docker-compose.yml` runs three services. `nginx` is the only one that publishes ports: `80`
(redirects to HTTPS), `443` (every HTTP host name of the server) and `6697` (IRC over TLS). `basil` speaks plain HTTP on
`8080` and plain IRC on `6667`, reachable only inside the Compose network. `postgres` holds the records.

```text
client --TLS--> nginx (80, 443, 6697) --HTTP :8080 / IRC :6667 + PROXY header--> basil --> postgres
                  |                                                              |
                  +-- reads Data/ and Cache/ read-only, serves stored files <----+
```

The `basil` service names the image published on [Docker Hub](https://hub.docker.com/r/thnhmai06/osubasil),
`thnhmai06/osubasil:latest`. The image holds the self-contained Basil program on a small
Alpine base, with `libsndfile` for audio previews and the globalization and time zone data the server needs. It holds no
database and no web front end. The container runs as the non-root user `app` (id `1654`).

## Steps

1. Get the Compose file and the nginx configuration, which are in the repository, at the version you want to run.

   ```bash
   git clone https://github.com/thnhmai06/osuBasil.git
   cd osuBasil
   git checkout <tag>
   ```

   The releases are listed on the [releases page](https://github.com/thnhmai06/osuBasil/releases). Basil is pre-release
   software, so read the notes of a release before you update to it.

2. Create `.env` from `.env.example` and set both values.

   ```bash
   cp .env.example .env
   ```

   `POSTGRES_PASSWORD` is the database password; Compose builds both connection strings from it. `BASIL_DOMAIN` is the
   domain players use, for example `basil.example.org`. Every host name of the server is a label in front of it. Set
   `BASIL_DOMAIN` before the first start. `.env` holds a secret, so keep it out of version control.

3. Create the folders the stack stores its files in and give them to the container's user.

   ```bash
   mkdir -p docker-data/{Data,Cache,Logs}
   chown -R 1654:1654 docker-data/Data docker-data/Cache docker-data/Logs
   ```

   `chown` is needed with Docker Engine on Linux only. With Docker Desktop, create the three folders and skip it; in
   PowerShell, use `mkdir docker-data/Data, docker-data/Cache, docker-data/Logs`.

4. Provide the certificate for your domain. The shipped certificate covers `basil.local` only and its private key is in
   the repository, so it must never face the Internet. [Configure HTTPS](configure-https.md) lists the names it must
   cover and shows how to mount your own.

5. Make the names resolve. Every machine that connects, and the server itself, must resolve the domain and each host
   name below it:

   ```text
   <domain>   c.<domain>   ce.<domain>   c4.<domain>   c5.<domain>   c6.<domain>
   osu.<domain>   b.<domain>   a.<domain>   api.<domain>   assets.<domain>   irc.<domain>
   ```

   On the Internet, one wildcard DNS record for `*.<domain>` plus one for `<domain>` covers them all. On a LAN, put the
   names in each machine's hosts file or in your own DNS server, because Basil does not advertise them. `irc.<domain>` is
   only for IRC clients.

6. Open ports `80`, `443` and `6697` in the firewall. Leave `6697` closed if nobody uses IRC.

7. Pull the images from Docker Hub and start the stack.

   ```bash
   docker compose pull
   docker compose up -d --no-build
   ```

   Basil creates its tables and fills `docker-data/Data` with its default files on the first start.

8. Create the first administrator.

   ```bash
   docker compose exec basil ./Basil users create --username admin --password <password> --admin
   ```

   Accounts for players come from the osu! client's own registration form or from the same command without `--admin`.
   See [Manage staff privileges](../users/manage-staff-privileges.md) to give staff their privileges.

## Day to day

`docker compose down` stops and removes the containers and keeps `docker-data/` and the `postgres` volume.
`docker compose stop basil` stops only the server, and `docker compose restart basil` restarts it; a setting that needs
a restart is applied then. The server shuts down gracefully when the container receives `SIGTERM`, which can take up to
75 seconds while it finishes queued writes, and the Compose file allows 90. Basil has no restart command of its own:
`restart: on-failure` brings back a container that exited with an error.

The `basil` container runs with a terminal, so `docker compose logs basil` shows the dashboard and not the log. The
server's log is in `docker-data/Logs/`, and the logs of the other two services are read with
`docker compose logs -f nginx postgres`. To see the dashboard, run `docker compose attach basil`, and leave it with
`Ctrl+P` then `Ctrl+Q`, which keeps the server running. Pressing `Ctrl+C` twice within three seconds stops it.
[Manage from the console](manage-from-console.md) covers the dashboard and the commands.

## Image tags

Each release is published to Docker Hub as `thnhmai06/osubasil`, for `amd64` and `arm64`, under its release tag and, for
a release that is not a pre-release, under `latest`. The `basil` service already names `latest`; to pin a release,
change the tag of its `image:` line to the release tag. [Update and back up](update-and-back-up.md) describes the
update. To run a server built from source instead, see
[Make your first change](../../tutorials/development/make-your-first-change.md).

## Running the image without the Compose file

The image alone is not a server. It needs a PostgreSQL database, and an nginx in front of it that sends HTTP to
`basil:8080` and IRC to `basil:6667` behind a PROXY protocol header, as in `docker/nginx/nginx.conf`. Pass these
environment variables to the container:

| Variable | Value |
| --- | --- |
| `ConnectionStrings__Write` | the Npgsql connection string of the database; required |
| `ConnectionStrings__Read` | a connection string for reads, for example a replica; optional |
| `Basil__Server__Domain` | the domain players use |
| `Basil__Server__TrustedProxies__0` | the address or range nginx connects from |
| `Basil__Server__Files__AccelPrefix` | `/_files/`, when nginx serves the stored files |

Mount `Data`, `Cache` and `Logs` under `/app`, and mount `Data` and `Cache` read-only into nginx at the paths that
`/_files/Data/` and `/_files/Cache/` name. Treat `docker-compose.yml` as the reference for all of this.

## Check

`docker compose ps` shows `postgres` and `basil` as `healthy` and `nginx` as `Up`. From a machine that resolves the
names, this answers with `"data": "healthy"`:

```bash
curl https://api.<domain>/health
```

If it does not, work through [Troubleshoot](troubleshoot.md).
