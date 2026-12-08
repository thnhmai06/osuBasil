# Sessions

Audience: Developers

A session is one signed-in connection of one account. This page describes how an account signs in, what kinds of
session exist, how long a session lives, when a new sign-in replaces an old one and what closes a session. Who a session
acts as and what it may do is in [Identity and privileges](../users/identity-and-privileges.md).

## Why

Basil serves the same account over four transports at once: the osu! game client, the osu! tournament client, IRC and
the HTTP API. Each needs a token or a socket to recognize the account on later requests, a way to notice that the
other side is gone, and a rule for what to do when the same account signs in a second time. One concept covers all of
it, so the rules are written once and every transport behaves the same way.

## What a session is

A session joins the sign-in, its token and its connection. It records the account, the type, the start time, the
address and client the account signed in with, the last time it was heard from and, once over, how and when it ended.
The osu! game client's session also carries what the client reports about itself, its presence filter and its
spectators.

| Type | Client | Sessions per account |
| --- | --- | --- |
| `Stable` | The osu! game client | One |
| `StableTourney` | The osu! tournament client | Any number |
| `Irc` | An IRC connection | One |
| `Api` | An HTTP API sign-in | Any number |

The osu! host decides between `Stable` and `StableTourney` from the client version the login reports. A tourney session
needs the `Tournament` privilege; an account that loses it has its tourney sessions closed.

An API session is no chat presence: it joins no channel, and an account that holds only API sessions has no presence.

## Signing in

A sign-in names the account and the md5 of its password, which is what the osu! client sends. The server checks that
the account exists, is not deleted and is not BasilBot, then checks the password, and answers one of `UnknownUser`,
`WrongPassword`, `AccountDeleted`, `AlreadyOnline`, `NoTourneyPrivilege` or `InvalidToken`. Each transport turns the
failure into its own wording: the osu! client reads "User already logged in." for `AlreadyOnline`, IRC answers `464`
with an `ERROR`, and the HTTP API answers `409`.

Passwords are at least 8 and at most 128 characters. The server stores a bcrypt hash (cost 10) of the md5, remembers a
hash that checked out until the password changes, and checks an unknown account against a fixed hash so that it takes as
long as a wrong password. The Gateway counts failed attempts per address and account and locks the pair out after too
many; only an unknown account or a wrong password counts against the limit. The default is 5 failures in 15 minutes,
then 15 minutes of lockout, and one address may fail ten times as often across accounts.

Registration is open to anyone while the `Accounts` lock is off. It needs a valid name (see
[Identity and privileges](../users/identity-and-privileges.md)), a password within the length rules and a name no live
account holds, and it is limited per server. A successful registration creates an account with `Player` and
`Supporter`. A Moderator can also create an account with chosen privileges; a staff privilege at creation needs `Owner`
besides.

A successful sign-in returns a random token. The server stores only its SHA-256 hash, which it uses as the lookup key,
and shows clients the session `Id` instead of the hash. The `Id` opens nothing. Several clients that present one API
token are one session.

## Lifetime

A session ages from the last time it was heard from. Every osu! request or ping, every IRC command (including `PING` and
`PONG`), every API request and every open server-sent stream counts as hearing from it.

| Status | When | Meaning |
| --- | --- | --- |
| `Active` | Heard from less than 10 s ago | A new sign-in of the same type is refused |
| `Replaceable` | Silent for 10 s or more | A new sign-in of the same type takes its place |
| `Expired` | Silent for 300 s, or 8 h for `Api` | The session counts as gone |
| `Ended` | Closed | Finished; kept for the retention period |

Expiry is lazy. No timer closes a session: it is decided when something looks at the session. A heartbeat on an expired
session ends it as timed out instead of reviving it, a lookup of an online user or a token closes it on the spot, and a
new sign-in applies the rule below. A background pass every 30 seconds writes the recorded activity to the store and ends
stored sessions that went silent, so history stays correct.

A session ends for one of eight reasons: the user logged out, the connection was lost, it timed out, a new sign-in
replaced it, the account was deleted, the password changed, someone revoked it, or the server stopped. A logout that
arrives within one second of an osu! game client's sign-in is ignored. Ended sessions are deleted after the retention period,
90 days by default.

### Restart

Only an API session survives a restart: it resumes by its token while it is not expired, and the account is checked
again. A session that was closed or revoked never resumes. At startup the server ends every stored osu!, tourney and IRC
session as stopped. An osu! client with an unknown token is told to restart and signs in again with its saved password.

## One session per user and type

A second sign-in of the same kind is either a mistake (a client still running) or a takeover, and the silence of the old
session tells which. For the exclusive types, `Stable` and `Irc`, the server decides when the new sign-in arrives:

```text
new sign-in --> old session of this account and type?
                 |-- none ------------> open the new one
                 |-- Active ----------> refuse: AlreadyOnline
                 |-- Replaceable -----> end the old one (Replaced), open the new one
                 `-- Expired ---------> end the old one (TimedOut), open the new one
```

`StableTourney` and `Api` skip the check: every API sign-in is a new session that replaces nothing, and an account may
run many tourney clients at once.

## What closes sessions

| Event | Sessions closed |
| --- | --- |
| The user logs out | That session |
| The account is deleted | All of them |
| The account loses `Tournament` | Its tourney sessions |
| The password changes | Every session of the account, except the API session that made the change when the account changed its own password |
| A Moderator closes sessions | The ones chosen, with a log entry when they belong to someone else |

A client that stored its password can sign in again after any of these, so a changed password only forces a new login.

## Spectating

An osu! client spectates by joining the spectators of another osu! client's session. Spectating is one concept for the
game client and the API: a second spectate from the game client moves the spectator, an API stream stays on the player
it was opened on, and spectating an offline player is refused. A block never affects spectating. The frames of the
player's game client are relayed to its spectators. IRC clients cannot spectate. Spectating needs `Player`.

## Design

`SessionRegistry` owns the online sessions and runs under a per-account gate so two sign-ins of one account cannot
race. It keeps the token index, performs sign-in, resume and take-over, and publishes `SessionOpened` and
`SessionClosed`. The Domain `Session` owns the rules of one sign-in (heartbeat, status, end) and answers with a
`SessionActionResult`. `SessionRules` holds the thresholds; they are fixed in Domain, not settings. `UserSessions`
groups the sessions of one account. `BotSessions` opens BasilBot's sessions and the console's `OperatorSession`.
`SessionMaintenance` and its two workers write activity, end silent and stopped sessions and delete ended ones.
A session closed here is not resumable even before the store has recorded its end.

## Invariants

- One open session per account and type for `Stable` and `Irc`; none for `StableTourney` and `Api`.
- A session is judged by how long it has been silent, and only when something looks at it.
- A token is never stored or shown; only its hash is stored.
- A closed or revoked session never resumes.
- BasilBot's sessions are never indexed by token, never idle-closed and not counted as clients in diagnostics.
- Authority never depends on the session type.

## Related code

- [`SessionRules.cs`](../../../src/Basil.Domain/Sessions/SessionRules.cs): thresholds and the exclusive types
- [`Session.cs`](../../../src/Basil.Domain/Sessions/Session.cs): heartbeat, status, end and give-way rules
- [`SessionRegistry.cs`](../../../src/Basil.Application.Sessions/Registry/SessionRegistry.cs): sign-in, resume, take-over, revocation
- [`Session.cs`](../../../src/Basil.Application.Sessions/Objects/Session.cs): the session actors per type
- [`UserSessions.cs`](../../../src/Basil.Application.Sessions/Objects/UserSessions.cs): one account's sessions
- [`AccountRules.cs`](../../../src/Basil.Application.Sessions/Logic/AccountRules.cs): registration and sign-in checks
- [`BotSessions.cs`](../../../src/Basil.Application.Sessions/Registry/BotSessions.cs): BasilBot's and the console's sessions
- [`SessionMaintenance.cs`](../../../src/Basil.Application.Sessions/Registry/SessionMaintenance.cs): activity, silent, stopped and old sessions
- [`SessionSweeper.cs`](../../../src/Basil.Infrastructure.Sessions/Workers/SessionSweeper.cs): the 30-second pass
- [`LoginAttemptGuard.cs`](../../../src/Basil.Gateway/RateLimiting/LoginAttemptGuard.cs): failed sign-in counting
- [`StableLogin.cs`](../../../src/Basil.Host.Stable/Login/StableLogin.cs): the osu! client's sign-in
