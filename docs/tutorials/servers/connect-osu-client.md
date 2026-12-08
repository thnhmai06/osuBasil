# Connect the osu! client

Audience: Operators

This tutorial takes you from a running Basil server to an osu! stable client that is signed in to it. You will point
the client at your server, register an account from the login screen, and see that account online from the server's
side. It assumes the server of [Run your first server](run-your-first-server.md), on the domain `basil.local` with its
self-signed certificate. For another domain, replace `basil.local` everywhere.

## What you need

- A running Basil server and the address of the machine it runs on.
- osu! stable on the machine you play from. osu! lazer cannot connect to Basil.
- Administrator rights on that machine, to edit its hosts file and to trust a certificate.
- `curl`, to check the connection before you start the game.

## Steps

1. Make the server's names resolve. The osu! client talks to several host names that all end in your domain, and Basil
   does not announce them, so a machine without DNS for them needs a hosts file entry for each. Add these lines to
   `C:\Windows\System32\drivers\etc\hosts` on Windows, or to `/etc/hosts` on macOS and Linux, with the server's address
   in place of `<server-ip>`:

   ```text
   <server-ip> basil.local
   <server-ip> c.basil.local
   <server-ip> ce.basil.local
   <server-ip> c4.basil.local
   <server-ip> c5.basil.local
   <server-ip> c6.basil.local
   <server-ip> osu.basil.local
   <server-ip> b.basil.local
   <server-ip> a.basil.local
   <server-ip> api.basil.local
   <server-ip> assets.basil.local
   <server-ip> irc.basil.local
   ```

   The osu! client does not use `irc.basil.local`; it is there for IRC clients. When the client and the server run on one
   machine, `<server-ip>` is `127.0.0.1`. With a real domain you add DNS records instead, and a wildcard record covers
   every name. All entries must point to the same server.

2. Trust the server's certificate. The shipped certificate is self-signed, so the client refuses it until the machine
   trusts it. Copy `docker/nginx/certs/basil.local.crt` from the repository to the player's machine, then import it:

   - On Windows, run `certmgr.msc` and import the file into Trusted Root Certification Authorities.
   - On macOS, import the file into Keychain Access and set it to Always Trust.
   - On Linux, add it to the system's store of trusted certificates.

   A server with a certificate from a public authority needs none of this. The certificate must cover the domain and
   every name above; [Configure HTTPS](../../how-to/servers/configure-https.md) lists them.

3. Check the connection from that machine before you start the game.

   ```bash
   curl https://osu.basil.local/web/bancho_connect.php -i
   ```

   The answer starts with `HTTP/2 200` or `HTTP/1.1 200`. Add `-k` if you skipped step 2 and only want to test the
   names. If `curl` cannot connect, fix this first: the client fails in the same way and shows nothing useful.

4. Start the client with the server's domain. The value after `-devserver` must be the domain the server runs on,
   which is `Basil:Server:Domain`.

   ```text
   osu!.exe -devserver basil.local
   ```

   The login screen appears as usual. From now on this shortcut talks to your server and not to the official one. Make
   a separate shortcut for it if the player also uses the official servers.

5. Register an account. Click Register on the login screen, choose a username and a password of at least 8 characters,
   and finish. The email field is not used. The new account holds the default privileges, `Player` and `Supporter`, and
   the client signs in with it.

   If registration is refused, the server's `accounts` lock may be on, or the server or your address reached its
   registration limit. Create the account at the console instead and sign in with it:

   ```bash
   docker compose exec basil ./Basil users create --username alice --password change-me-too
   ```

6. See the account online from the server. In a terminal on the server, ask for its status:

   ```bash
   docker compose exec basil ./Basil status
   ```

   The users online include your account. The Users tab of the dashboard lists it too, and `#osu` and `#announce` are
   in the client's chat, where BasilBot answers `!help`.

## What you have now

An osu! stable client that signs in to your server with its own account. The client keeps the password, so the next
launch with the same `-devserver` option signs in by itself.

## Next

- [Help players connect](../../how-to/sessions/help-players-connect.md) for what to tell a player whose sign-in fails.
- [Use BasilBot](../../how-to/bot/use-basilbot.md) for the commands players and staff type in chat.
- [Manage staff privileges](../../how-to/users/manage-staff-privileges.md) to give an account the privileges it needs.
- [Run a tournament room](../../how-to/multiplayer/run-a-tournament-room.md) once you have referees and players.
