# Silence a user

Audience: Operators

Use this page when a player abuses chat and you want them to stop talking for a while without touching anything else
about their account. A silence blocks chat only and ends by itself, so it is the mildest tool a Moderator has. How
silence fits the privileges is in [Accounts and staff](../../explanation/users/accounts-and-staff.md).

## Who may silence

Silencing needs the `Moderator` privilege. When the target is a staff account, you also need `Owner`, and an Owner can
silence another Owner. Nobody can silence or unsilence their own account, and BasilBot cannot be silenced. A command
refused for a missing privilege answers `Denied` and does not say which privilege is missing.

## Silence from chat

Type the command in any channel or in a private message to BasilBot. The duration is a number followed by `s`, `m`, `h`
or `d`, and everything after it is the reason:

```text
!silence alice 30m spamming the lobby
```

The bot confirms the silence. Chat commands run with your privileges, so the same refusals apply as anywhere else.
The command prefix is the `bot.commandPrefix` setting, `!` by default. [Use BasilBot](../bot/use-basilbot.md) covers where commands work.

## Silence from the console or the API

At the console, name the account by id or by name:

```bash
docker compose exec basil ./Basil users 5 silence --duration 30m --reason "spamming the lobby"
```

Through the HTTP API, call `PUT /v1/users/{id}/silence` with the time the silence ends and an optional reason. The end
must lie in the future.

```json
{ "endsAt": "2026-12-04T18:30:00Z", "reason": "spamming the lobby" }
```

In the dashboard, open the Users tab, select the account, press Enter and choose Silence.

## End a silence early

A silence is only an end time, and it is over when that time passes. To end it sooner, use `!unsilence alice`,
`users 5 unsilence` at the console, `DELETE /v1/users/{id}/silence`, or the Unsilence button of the account in the
dashboard. Ending a silence that is not running is refused as not found.

## What the player experiences

A silenced player cannot post in any channel or send a private message, and other players cannot send them private
messages. The osu! client is told, so its chat box greys out; an IRC client gets the numeric `404`. Their account is
otherwise untouched: they can still play, join rooms, submit scores and upload. A player who is silenced in the middle of
a tournament match can still play it, and whether they do is for the referees to decide.

The server records each silence with its reason, but has no screen that reads that record back. Keep your own note of why
you silenced someone.

## Check

Show the account:

```bash
docker compose exec basil ./Basil users 5
```

The output marks the account as silenced while the silence lasts. In the dashboard, the Users tab shows the same, and its
button reads Unsilence.
