# Run your first server

Audience: Operators

This tutorial takes you from a machine with nothing but Docker on it to a running Basil server and an administrator
account that can sign in. The server uses the local domain `basil.local` and the self-signed certificate that ships with
the repository, so it works on a trial machine or a private network. It is not ready for the Internet; to publish it,
follow [Configure HTTPS](../../how-to/servers/configure-https.md) after this tutorial.

## What you need

- Docker Engine with Docker Compose v2 on Linux, or Docker Desktop on Windows, macOS or Linux. The image is built for
  `amd64` and `arm64`.
- `git`, and `curl` to check the result.
- Ports `80`, `443` and `6697` free on the machine.
- Sudo rights, to give the container's user its folders.

You do not install .NET, PostgreSQL or nginx. They run inside the three containers of the stack.

## Steps

1. Check that Docker and Compose answer.

   ```bash
   docker --version
   docker compose version
   ```

   Each command prints a version. If `docker compose` is unknown, install the Compose v2 plugin first.

2. Get the repository. The Compose file and the nginx configuration are in it, and Compose pulls the image from
   Docker Hub.

   ```bash
   git clone https://github.com/thnhmai06/osuBasil.git
   cd osuBasil
   ```

   You are now in a folder that holds `docker-compose.yml`, `Dockerfile` and `docker/`.

3. Create the environment file and choose a database password.

   ```bash
   cp .env.example .env
   ```

   Open `.env` and replace `change-me` after `POSTGRES_PASSWORD=` with a password of your own. Leave `BASIL_DOMAIN` at
   `basil.local`. The file now has two lines. PostgreSQL takes the password the first time it starts, so choose it now.

4. Create the folders the stack stores its files in, and give them to the user the Basil container runs as (id `1654`).

   ```bash
   mkdir -p docker-data/{Data,Cache,Logs}
   sudo chown -R 1654:1654 docker-data/Data docker-data/Cache docker-data/Logs
   ```

   The commands print nothing. `docker-data/` now holds three empty folders. With Docker Desktop, only create the
   folders: `chown` is not needed, and in PowerShell the command is
   `mkdir docker-data/Data, docker-data/Cache, docker-data/Logs`.

5. Pull the images and start the stack.

   ```bash
   docker compose pull
   docker compose up -d --no-build
   ```

   Docker downloads the images from Docker Hub, then creates a `postgres`, a `basil` and an `nginx`
   container. Compose starts them in that order and waits for each to be healthy before it starts the next.

6. Wait until the server is healthy.

   ```bash
   docker compose ps
   ```

   The `postgres` and `basil` rows show `healthy`, and `nginx` shows `Up` with ports `80`, `443` and `6697` published.
   `basil` can read `starting` for up to a minute while it creates its tables.

7. Look at what Basil wrote on its first start.

   ```bash
   ls docker-data/Data docker-data/Logs
   ```

   `Data` now holds `appsettings.json`, `appsettings.schema.json`, `metadata.json`, a `Localizations` folder and a
   `Menu` folder with the default banner. `Logs` holds a file named `basil-` followed by today's date.

8. Create the first administrator. The server never makes an account by itself, so a new server has none.

   ```bash
   docker compose exec basil ./Basil users create --username admin --password change-me-too --admin
   ```

   The command prints a line saying it created `admin` and gives the account's id. `--admin` gives the account every
   privilege. Pick your own password.

9. Check that the server answers. nginx answers on the host names below `basil.local`, so on the server itself tell
   `curl` where those names point:

   ```bash
   curl -k --resolve api.basil.local:443:127.0.0.1 https://api.basil.local/health
   ```

   The answer is JSON with `"success": true` and `"data": "healthy"`. The `-k` flag accepts the self-signed certificate.

10. Sign the new account in through the HTTP API.

    ```bash
    curl -k --resolve api.basil.local:443:127.0.0.1 https://api.basil.local/v1/auth/login \
      -H "Content-Type: application/json" \
      -d '{"username":"admin","password":"change-me-too"}'
    ```

    The answer has `"success": true` and a `token` under `data`. The administrator exists and the server accepts its
    password.

11. Look at the server from the inside. The `basil` container has a terminal for the console dashboard:

    ```bash
    docker compose attach basil
    ```

    The screen fills with the dashboard: a row of ten tabs, the log on the first one, and a line of key hints. Press
    `Ctrl+P` then `Ctrl+Q` to leave it and keep the server running. Do not press `Ctrl+C` twice: that shuts the server
    down.

## What you have now

A server with PostgreSQL behind it and nginx in front, on the domain `basil.local`, with an administrator account. Its
settings and stored files are in `docker-data/Data`, and its log is in `docker-data/Logs`. The database lives in the
Docker volume `postgres`.

## Next

- [Connect the osu! client](connect-osu-client.md), which also covers making `basil.local` resolve on the players'
  machines and trusting the certificate.
- [Deploy with Docker](../../how-to/servers/deploy-with-docker.md) for what the stack consists of and how to run it day
  to day.
- [Configure HTTPS](../../how-to/servers/configure-https.md) to use your own domain and certificate.
- [Manage from the console](../../how-to/servers/manage-from-console.md) for the dashboard and the commands.
- [Update and back up](../../how-to/servers/update-and-back-up.md) before you put real data on the server.
