# Help players connect

Audience: Operators

Use this page when a player tells you they cannot sign in, or that they were thrown out. It lists what the player sees,
what it means, and what you do about it. If nobody can connect, the cause is the server and not one account; start with
[Troubleshoot](../servers/troubleshoot.md) instead. How sessions work is in [Sessions](../../explanation/sessions/sessions.md).

## Before anything else

A player who cannot reach the server at all, with no message from it, has a client or network problem. Ask them to check
these in order: the client is osu! stable and not lazer; it starts with `-devserver <domain>` and the domain is the
server's `Basil:Server:Domain`; the machine trusts the server's certificate; every host name of the server resolves; port
`443` is open. [Connect the osu! client](../../tutorials/servers/connect-osu-client.md) walks through each of them.

## "User already logged in."

An account holds one osu! session at a time, and the same holds for IRC. The message means a session of the account is
still in use. A client that crashed or lost its network stops talking to the server, and 10 seconds after its last
message a new sign-in replaces it. So the first thing to tell the player is to wait ten seconds and sign in again.

If the message keeps coming, the account is signed in somewhere that is still running: a second computer, a client that
hangs in the background, or an IRC bouncer. The player closes that client. If they cannot, you can end the session for
them: open the Users tab of the dashboard, select the account and choose Kick, or run:

```bash
docker compose exec basil ./Basil users 5 sessions delete
```

This closes every session of the account, API tokens included. The player signs in again with their password.

## Wrong password and lockout

After 5 failed sign-ins within 15 minutes from one address, the pair of that address and account is locked out for 15
minutes, and the osu! client shows "Too many failed login attempts. Try again later." An IRC client is answered `464`
and closed, and the API answers `429`. Only a wrong password or an unknown account counts. Another address is not
affected, and the lockout ends by itself. The numbers are the `rateLimits.login` settings, which you can change in
[Configuration](../../reference/servers/configuration.md).

A player who forgot their password has no recovery by email: the server stores no email. A Moderator sets a new one:

```bash
docker compose exec basil ./Basil users 5 set --password <new password>
```

The password is 8 to 128 characters. Setting it closes every session of the account, and the change is logged. Tell the
player the new password through a channel you trust.

## The tourney client

The osu! tournament client signs in as its own kind of session, and an account may run any number of them at once. The
account needs the `Tournament` privilege, or the client shows "This account may not use the osu!tourney client." Give it
the privilege as described in [Manage staff privileges](../users/manage-staff-privileges.md). If the account loses the
privilege later, its tourney clients are disconnected.

## The server restarted

After a restart the client finds its token unknown and is told to restart itself, then signs in again with the saved
password, so players do not have to do anything. A client that tries to sign in while the server is stopping shows "The
server is restarting. Please reconnect in a moment."; they sign in again once the server is up.

## Registration problems

A player cannot register from the game's login screen when the `accounts` lock is on, when the server has registered 100
accounts in the last hour, when too many accounts came from the player's address, or when the name breaks the rules: 3 to 15 letters, digits, spaces, `_`, `-`, `[` and `]`,
not all digits, no leading, trailing or doubled spaces. Create the account for them with `users create`, as in
[Run your first server](../../tutorials/servers/run-your-first-server.md).

## Check

The player is in when `status` at the console counts them among the users online, or when `users 5 sessions list`
shows an open session of the type they use:

```bash
docker compose exec basil ./Basil users 5 sessions list --state online
```
