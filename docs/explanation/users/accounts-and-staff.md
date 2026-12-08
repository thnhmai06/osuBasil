# Accounts and staff

Audience: Operators

This page explains how accounts and staff work on a Basil server from the operator's side: who can make an account, what
the privileges mean, who may act on whom, what the locks and a silence do, and what the server deliberately does not
offer. The flags and the action each one owns are listed in [Privileges](../../reference/users/privileges.md); the design
behind them is in [Identity and privileges](identity-and-privileges.md). To act, see
[Manage staff privileges](../../how-to/users/manage-staff-privileges.md) and [Silence a user](../../how-to/users/silence-a-user.md).

## Why

A tournament server needs a clear answer to "may this person do this?", and the same answer wherever they ask. A referee
who types a chat command, a tool that calls the API and an operator at the console all meet the same rules. Basil gives every
account a set of privileges and decides by those and nothing else. The rules do not depend on how the request arrived,
so you learn them once and they hold in the osu! client, in IRC and in the API.

## Accounts

An account is a name, a password, a country, a set of privileges and, per game mode, a rank. Players get one in three ways:
they register from the osu! client's login screen, a Moderator creates it, or you create it at the console. Registration is
open while the `accounts` lock is off, and it is limited for the whole server. There is no email, no verification step, no
password recovery and no API key: a player who forgets the password is helped by a Moderator, who sets a new one.

A name is 3 to 15 characters long, made of letters, digits, spaces and `_ - [ ]`. It does not begin or end with a space,
has no two spaces in a row, and is not only digits. Names are unique among live accounts, and two names are the same when
they differ only in case or in a space against an underscore. A password is 8 to 128 characters. A country is stored on the
account, and it is not read from the player's address; registration takes it from the country header of the proxy.

Deleting an account is permanent. The name becomes free again, the id is never used for another account, and the account is
left holding only `Player`. BasilBot is account 1; the server keeps it there, nobody can sign in as it, and it cannot be
deleted, silenced or ranked.

A rank is a number you set by hand for one game mode: 0 shows no rank, and two accounts may share one. Basil does not derive
ranks from scores. Friends, blocks, the away message and the setting that accepts private messages from friends only belong to the player.

## Privileges

Every account holds `Player`, and `Player` is never removed. A new account also holds `Supporter`, a perk the osu! client
shows and that no server action needs. Four privileges are staff privileges, and each owns one area:

- `Moderator` manages people and content: accounts, silences, channels, announcements, beatmapsets and the menu.
- `Developer` manages the system: the settings and locks, diagnostics, beatmap reloads and pp recalculation.
- `Tournament` manages multiplayer: tournament rooms, the tourney client and every tournament match.
- `Owner` manages the staff: only an Owner grants or removes `Moderator`, `Developer`, `Tournament` and `Owner`.

The privileges are independent. Holding one never implies another, and an `Owner` has no other power than granting the staff
privileges, so an account that must do everything holds all of them. That is also what `--admin` does at the console. Nobody gets
a privilege for being first: the first Owner is made at the console.

### Who may act on whom

An action aimed at another account needs the privilege of the action. When the target is a staff account, the actor also
needs `Owner`, and an Owner may act on other Owners. An account that holds no staff privilege is open to everyone who
holds the privilege of the action. Acting on yourself is exempt from this rule, except that nobody silences or unsilences
themselves. A Moderator grants and removes `Supporter`; an Owner does the rest.

The console is outside this system. It skips every check, because whoever sits at the machine owns it. If the last Owner
loses `Owner`, the console is the only way to give it back. BasilBot runs a chat command with the privileges of the person who typed it.

### Locks

Four locks, which a Developer sets in the `locks` settings, freeze an area for the users who act on themselves:
`accounts` for registration, `rooms` for opening a room, `beatmapsets` for uploading and `profiles` for changing one's own name,
country, avatar or password. A Moderator passes the first, third and fourth, and `Tournament` passes `rooms`. `Owner` passes none
by itself. A locked area refuses with `Locked`. On a shipped server the `beatmapsets` lock is on, so only a Moderator uploads.

### Silence

A silence blocks chat and nothing else, and it ends by itself at the time you set. A Moderator imposes and lifts it, and
the action is logged. While it lasts, the account cannot post in a channel or send a private message, and others cannot
send it private messages. It can still play, join rooms and upload. See [Chat](../chat/chat.md) for what each client sees.

## What keeps accounts safe

The server counts failed sign-ins per address and account and locks the pair out after five in 15 minutes, for 15 minutes.
Nginx in front of Basil holds every limit per address. A password is stored only as a hash. Nobody can read a password, and
a changed password closes the account's sessions. Reading another account's sessions and closing them are both logged.

## Invariants

- A privilege is the only thing that allows an action, and each action needs exactly one privilege.
- Every account holds `Player`, and a deleted account holds only that.
- An action on a staff account needs `Owner` as well as the privilege of the action.
- Only the console is exempt from the checks.
- A silence stops chat only.
- Nobody, whatever they hold, signs in as BasilBot.

## Related code

- [`UserPrivileges.cs`](../../../src/Basil.Domain/Users/UserPrivileges.cs): the flags and the default set
- [`UserAuthority.cs`](../../../src/Basil.Domain/Users/UserAuthority.cs): the rule for acting on a staff account
- [`UserRecord.cs`](../../../src/Basil.Domain/Users/UserRecord.cs): account data, name rules and deletion
- [`Locks.cs`](../../../src/Basil.Application.Shared/Settings/Locks.cs): which privilege passes which lock
- [`BasilBot.cs`](../../../src/Basil.Domain/Users/BasilBot.cs): the reserved id
