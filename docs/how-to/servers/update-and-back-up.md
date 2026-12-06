# Update and back up

Audience: Operators

Use this page to update a running server to a newer version, to back up what a server needs to be restored, to restore it,
and to move it to another machine. The server never updates itself. At start it only checks whether a newer release
exists, and reports it in the log and on the About tab of the dashboard.

## What a server consists of

A deployment keeps its state in two places, and a backup needs both because the records and the files refer to each
other.

| What | Where | Back up? |
| --- | --- | --- |
| Records: accounts, rooms, matches, scores, beatmapset index, server policy settings | the PostgreSQL database, in the Docker volume `postgres` | Yes |
| `Data/`: `appsettings.json`, the wording of BasilBot and the IRC server, replays, avatars, beatmapsets, menu images, FAQ texts, screenshots | `docker-data/Data` | Yes |
| `.env`, your certificate files and any `docker-compose.override.yml` | the checkout | Yes |
| `Cache/`: covers, difficulty attributes, audio previews, rebuilt on demand | `docker-data/Cache` | No |
| `Logs/` | `docker-data/Logs` | No |

The layout of `Data/` is in [Configuration](../../reference/servers/configuration.md#the-data-folder).

## Back up

Stop Basil first so the database and the files are taken at the same moment. The stop is graceful and can take up to 75
seconds.

```bash
docker compose stop basil
docker compose exec -T postgres pg_dump -U basil basil > basil-$(date +%F).sql
tar -C docker-data -czf data-$(date +%F).tar.gz Data
docker compose start basil
```

Keep the two files together, and copy `.env` and your certificate files beside them. `-T` keeps `docker compose exec` from
adding terminal characters to the dump. Players cannot sign in while Basil is stopped, so schedule the backup for a quiet
hour.

## Update

1. Back up as above. The server migrates its database and `Data/` forward when the new version starts, and a migration
   cannot be undone, so the backup is the only way back.
2. Read the notes of the release on the [releases page](https://github.com/thnhmai06/osuBasil/releases). A release may
   change `docker-compose.yml` or `docker/nginx/`, and those files must come from the same release as the image.
3. Get the new version and start it.

   ```bash
   git fetch --tags
   git checkout <tag>
   docker compose up --build -d
   ```

   If you run the published image, check the tag of the `image:` line in `docker-compose.yml` (see
   [Deploy with Docker](deploy-with-docker.md#using-a-published-image)) and run:

   ```bash
   docker compose pull basil
   docker compose up -d
   ```

4. Watch the start in `docker-data/Logs/`, or in the dashboard with `docker compose attach basil`.

Never replace `docker-data/Data` or the `postgres` volume with an empty one during an update. They hold every stored file
and every record.

An older Basil refuses to start on the data of a newer one. It stops with one sentence that says the `Data` folder has a
newer layout, or it names the module and the migration the database has applied that this version does not know. Start the
newer version again, or restore the backup you took before the update.

## Restore

Restore both parts from the same backup, onto the version of Basil that made them or a newer one.

1. Stop Basil and start only the database.

   ```bash
   docker compose stop basil
   docker compose up -d postgres
   ```

2. Replace the database with the dump.

   ```bash
   docker compose exec -T postgres psql -U basil -d postgres -c "DROP DATABASE IF EXISTS basil" -c "CREATE DATABASE basil"
   docker compose exec -T postgres psql -U basil -d basil < basil-<date>.sql
   ```

3. Put the archived `Data` in place of the current one. Moving the old folder aside keeps it until you are sure.

   ```bash
   mv docker-data/Data docker-data/Data.old
   tar -C docker-data -xzf data-<date>.tar.gz
   sudo chown -R 1654:1654 docker-data/Data
   ```

4. Start the server. Basil rebuilds the contents of `Cache` as it needs them.

   ```bash
   docker compose up -d
   ```

## Move to another machine

Take a backup, install Docker and clone the repository on the new machine, check out the same tag, then copy `.env`, your
certificate files and the two backup files over. Create the three folders under `docker-data` as in
[Deploy with Docker](deploy-with-docker.md), start only `postgres`, restore as above, and start the stack. Point the DNS
records, or the players' hosts files, at the new machine. Do not leave out the database or `Data`: a server without them
is a new server.

## Check

`docker compose ps` shows `basil` healthy. `curl https://api.<domain>/health` answers `"data": "healthy"`. Sign in with a
known account, and open a beatmapset or a replay to see that the stored files are there. Log lines about a failed
migration or a missing `Data` layout are in `docker-data/Logs/`.
