# Troubleshoot

Audience: Operators

Use this page when something about a server does not work. Each problem below starts with what you see, then the usual
cause and the fix. Check the log first: the file in `docker-data/Logs/` has the reason for most problems, and
[Logs](../../reference/servers/logs.md) says how to read it and how to raise the detail for one part of the server. For
nginx and PostgreSQL, `docker compose logs nginx postgres` is the log.

Start every investigation with the state of the stack and the health of the server:

```bash
docker compose ps
curl -k https://api.<domain>/health
```

All three services should be up, `basil` should be `healthy`, and the call should answer with `"data": "healthy"`. Add
`--resolve api.<domain>:443:127.0.0.1` to `curl` when you run it on the server and the name does not resolve there. A
`shedding` answer means the server is overloaded and refuses the least valuable work until the load drops.

## The server does not start

If `docker compose ps` shows `basil` restarting or exited, a start that is refused prints its reason and exits with an
error. Read it with `docker compose logs basil` and in the newest file of `docker-data/Logs/`. The usual reasons:

| What you see | Cause | Fix |
| --- | --- | --- |
| The database is not configured, and names `ConnectionStrings__Write` | The variable is missing. | Set it, or use the Compose file, which builds it from `POSTGRES_PASSWORD`. |
| `password authentication failed` or a refused role | `POSTGRES_PASSWORD` differs from the password the database was created with. PostgreSQL takes it only the first time it starts. | Put the original password back in `.env`, or change the role's password inside PostgreSQL. |
| The database cannot be reached | `postgres` is not healthy yet, or the host in the connection string is wrong. | Wait for `postgres` to become healthy; check `docker compose logs postgres`. |
| The `Data` folder has layout N, but this Basil only knows layout M | An older version was started on the data of a newer one. | Start the newer version again, or restore the backup taken before the update. |
| The database of a module has the migration X, which this Basil does not know | The same, for the database. | The same. |
| An error naming `metadata.json` | That file is damaged. | Fix it, or restore it from a backup. |
| `Unknown option` or `Unknown command` | A start argument is mistyped. | Fix the argument; `Basil --help` lists them. |
| Permission denied on `Data`, `Cache` or `Logs` | The container's user, id `1654`, cannot write the folders. | `chown -R 1654:1654 docker-data/Data docker-data/Cache docker-data/Logs`. |
| An address already in use | Another program holds the port. | Free it, or change `Kestrel:Endpoints:Http:Url`. |
| Another server answers on `Temp/basil.sock` | A second Basil is running on the same folder. | Stop the other one. |

An invalid `appsettings.json` also stops the start: the file is strict JSON, with no comments and no trailing commas.
`docker-data/Data/appsettings.schema.json` describes every key.

## `basil` stays `starting`, or never turns healthy

The check allows 60 seconds for the start and then asks `/health` every 30 seconds. A long start is normal on a first run
or after an update, while the database is migrated. If it never turns healthy, the log shows why.

## nginx does not start, or the client reports a certificate error

nginx fails to start when the two mounted certificate files are missing or unreadable, when the key does not match the
certificate, or when the key has a passphrase; `docker compose logs nginx` names it. A client reports a certificate error
when the certificate does not contain the exact host name it connects to, when the name does not resolve to this server,
when the client does not trust the certificate, or when it has expired. A certificate for `localhost` or the main domain
alone is not enough. [Configure HTTPS](configure-https.md) lists the names and the fixes.

## The osu! client cannot connect

Work through these in order.

1. The client is launched with `-devserver <domain>` and the domain is the one in `Basil:Server:Domain`.
2. Every name of the server resolves to this machine from the client's machine: the domain, `c`, `ce`, `c4`, `c5`, `c6`,
   `osu`, `b`, `a`, `api`, `assets` and `irc`. One missing name is enough to break the client. On a LAN, check the hosts
   file.
3. The certificate covers all of those names and the client trusts it.
4. Port `443` is open in the firewalls between them, and `docker compose ps` shows nginx with `0.0.0.0:443->443`.
5. The server answers: `curl -k https://api.<domain>/health` returns `healthy`.

[Connect the osu! client](../../tutorials/servers/connect-osu-client.md) and
[Help players connect](../sessions/help-players-connect.md) cover the player side.

## The client keeps showing "Unknown token, reconnecting"

After a server restart, the osu! client and IRC clients are told their session is gone and sign in again with the saved
password, and that is expected. Sessions of the HTTP API survive a restart for up to eight hours of silence. If clients
reconnect again and again without a restart, look at the log, at any proxy or firewall that cuts long requests, and at the
network.

## Players are refused with "too many requests" or "busy"

A `429` that carries no JSON body comes from nginx: a player's address went over a per-address limit, which is most likely
at a venue where many players share one address. Raise the limits in `docker/nginx/nginx.conf`
([Edge and nginx](../../explanation/servers/edge-and-nginx.md) lists them) and recreate nginx. A `429` or `503` in the API's
JSON envelope comes from Basil: `429` means the account went over its allowance, `503` that the server is loaded or the kind
of work is full, with a `Retry-After` header. The allowances are in `rateLimits`
([Configuration](../../reference/servers/configuration.md#policy-settings)).

## Nobody can sign in, or no account can manage the server

The server never creates an account by itself, so a new server has no administrator. Create one:

```bash
docker compose exec basil ./Basil users create --username admin --password <password> --admin
```

If an administrator forgot the password, set a new one with `users <name> set --password <new>`, which closes the account's
sessions. A player who cannot sign in after several wrong tries is locked out of that account from that address for 15
minutes by default.

## Registration in the osu! client is refused

The name is not valid or is already taken, or the `accounts` lock is on, or the server's registration limit is reached
(100 per hour by default), or nginx refused the address for registering too often. Create the account with the console if
it must exist now:

```bash
docker compose exec basil ./Basil users create --username <name> --password <password>
```

Turn registration on or off with `settings locks set --accounts false` or `true`.

## IRC does not connect

IRC is TLS only, on port `6697`, and a tool that only speaks plain IRC cannot connect. Check that the client connects to
`irc.<domain>` on `6697` with TLS on, that the name resolves (behind Cloudflare that record must be DNS only), that the
port is open, that the client trusts the certificate, and that nginx and Basil are running. If nginx accepts the connection
and Basil closes it at once, Basil did not get a PROXY header from a trusted address: check
`Basil:Server:TrustedProxies`. The Compose file sets it to the Compose network, and it must hold the address nginx connects
from.

A client that cannot join a match channel such as `#mp_17` should use `/join` and not a command that opens a private chat.
A `473` reply names the reason, for instance that the account may not read the channel, and a `403` means the channel does
not exist. The number in a tournament room's channel is the match id.

## A beatmap download or an audio preview fails

Basil serves beatmaps only from `Data/Beatmapsets/`, so a set the server does not hold answers `404`. Check that the `.osz`
was added there, that the server had a few seconds to import it, and that it appears after a restart if you added it while
the server was stopped; a full check runs at every start. An audio preview that cannot be built answers `404` for that
preview, logs a warning "Audio preview build failed" that names the set and the file, and everything else keeps working.
Uploads of beatmapsets by players are refused while the `beatmapsets` lock is on, which is the default.

## Settings, data or beatmaps seem to be missing

A change to `Data/appsettings.json` has no effect until the restart, except `Logging:LogLevel` and `Basil:Updates`;
environment variables and command-line arguments win over the file, so edit those if one of them sets the key. Policy
settings (locks, limits, the bot prefix) are not in the file: they live in the database and change through the console or
the API at once.

If data or beatmaps look gone, check that the `basil` container mounts the host folder you expect at `/app/Data`
(`docker-data/Data`), and that nginx mounts the same one. Do not drop the database or point Basil at an empty one: that is a
new server. [Update and back up](update-and-back-up.md) covers restoring.

## The log is missing, too big or too thin

The log files are in `docker-data/Logs/`, not in `docker compose logs basil`. If they are absent, the folder is not
writable by user `1654`. If they take too much space, lower `Logging:File:Retention` (14 days, 30 files, 1 GB by default).
If you need more detail, add an entry under `Logging:LogLevel` for one part of the server, reproduce the problem, and
remove it; the change applies at once. [Logs](../../reference/servers/logs.md) lists the entries.

## Check

After the fix, `docker compose ps` shows the stack healthy, `/health` answers `healthy`, and a sign-in from the client or
the API succeeds. If the problem remains, raise the log detail, reproduce it once, and read the lines of the session or
request involved.
