# Identity and privileges

Audience: Developers

This page explains who acts in Basil and what lets them act. Read it before you touch users, sessions, privileges,
silences, rooms or chat. The flags and the actions each one allows are listed in
[Privileges](../../reference/users/privileges.md).

## Why

A tournament server has to answer one question for every request: may this account do this? If the answer depends on
how the request arrived (an osu! client, an IRC line, an HTTP call, a chat command), the same person gets different
rights in different places, and every new entry point repeats the question. Basil gives every request a real actor
and decides by that actor's privileges only, in one place, whatever the transport.

## Accounts and privileges

An account is a stored user with a unique name, a country, a set of privileges, a rank per game mode, an optional
silence and an optional deletion time. Privileges are the flags of `UserPrivileges`: `Player`, `Moderator`, `Supporter`,
`Owner`, `Developer` and `Tournament`. Their values are the privilege bits the osu! client knows, so the same value is
sent to the client as it is.

Privileges are the only authority. No finer privilege exists beneath them, nothing is derived from anything else, and
the bits are independent: each action belongs to exactly one privilege and no privilege implies another. Granting
`Tournament` does not add `Supporter`, and `Owner` adds nothing but its own powers. An account that must do everything
holds every privilege. A check asks for the privilege that owns the action and requires every bit it names; an empty
requirement is always met.

A new account holds `Player` and `Supporter`. That default is fixed, not a setting. `Player` can never be removed: the
account data refuses a set of privileges without it, and a change that would drop it is answered `PlayerRequired`.
Nobody receives a privilege for being first. The first administrator is made by the operator at the console, and every
later account gets the default and more only by being granted.

Four privileges are staff privileges: `Moderator`, `Developer`, `Tournament` and `Owner`. They split the work by
subject: `Moderator` manages people and content, `Developer` manages the system, `Tournament` manages multiplayer and
`Owner` manages the staff. `Supporter` and `Player` manage nothing.

### Authority over other accounts

An action aimed at another account needs the privilege of the action. When the target is a staff account, the actor also
needs `Owner`, and an Owner acts on other Owners too (`UserAuthority.Covers`). A target that holds no staff privilege is
covered by everyone. Acting on oneself is exempt from this rule, except that nobody silences or unsilences themselves.

Granting and removing privileges follows the same split. A Moderator grants or removes `Supporter`; only an Owner grants
or removes `Moderator`, `Developer`, `Tournament` and `Owner`, on any account. Creating an account needs `Moderator`,
and a staff privilege at creation needs `Owner` besides. Deleting an account is permanent: the name becomes free again,
the id is never reused, and the account is left holding only `Player`. Ranks are one integer from 0 per game mode, set
by hand by a Moderator; 0 shows no rank and two accounts may share a rank.

If the last Owner loses `Owner`, no account can grant it again. The console can, which is one reason the console is exempt
(see below).

### Locks

Four server locks freeze an area for the users who act on themselves: `Accounts` (registration), `Rooms` (opening a
room of either kind), `Beatmapsets` (uploading) and `Profiles` (changing one's own name, country, avatar
or password). A set lock holds every actor except one that holds the privilege that manages the area: `Tournament` for
`Rooms`, `Moderator` for the other three. `Owner` passes no lock by itself. Registration has no actor, so the
`Accounts` lock holds everyone who signs up. A lock is checked inside Application, never in a transport, and refuses
with the outcome `Locked`.

### Silence

A silence is a stored end time on the account, not a restriction and not a timer: it is over when the clock reaches it.
While it lasts, the account cannot post to a channel or send a private message, and others cannot send it private
messages. Its privileges, rooms, scores and uploads are unaffected. A Moderator imposes and lifts it, each is logged,
the end must lie in the future, and lifting a silence that is not running is refused as not found. BasilBot cannot be
silenced.

### Limits that yield to privileges

A limit one user sets on others does not bind someone who holds the matching privilege. A `Moderator` can message anyone
whatever the recipient's blocks and friends-only setting. A block on room invitations is passed by a `Tournament` account
inviting to a tournament room. A block never applies to spectating.

## Actors

Every action has a real actor, never `null`. The actor is an `IActor`: it exposes the account (`Record`) and
`EffectivePrivileges(now)`, and the rule of who outranks whom. In practice the actor is a `Session`: the sign-in of one
client, described in [Sessions](../sessions/sessions.md). A room opened through the HTTP API has the caller as its
creator, and a server announcement has BasilBot as its actor. There is no delegation: no account acts for another, and
an outside tool signs in with its own account and privileges.

Authority is never decided by the kind of session. Code does not ask `SessionType` or `is StableSession` to grant a
right. The kind decides what a client can technically do (an osu! client takes a slot, a tourney client gets no
private-message channel) and nothing more.

### The console

The console is the one entry point that skips privilege checks, because whoever sits at it owns the machine. It acts
through an `OperatorSession`: a session on BasilBot's account that holds every privilege and outranks every account. It
is never registered, so no client can present it. The bot runs a chat command with the privileges of the person who typed it.

### BasilBot

BasilBot is the server's voice, a fixed user with id 1. At startup the server makes sure id 1 is the bot. It restores a
deleted account under the default name with every privilege, or keeps a live one's name, country and privileges, and in
both cases it removes the account's password and silence and closes its sessions. If the id does not exist, it creates
the account with every privilege and the Vietnam country. This is the one account and the one id the server chooses.

Nobody can sign in as BasilBot or act for it. Its record cannot be deleted, silenced, given a password or ranked, and
its sessions cannot be closed. Its name, country, avatar and privileges can be edited like any account's, and while it
holds a staff privilege it is a staff account, so changing it needs `Owner`. Its privileges only decide how a client
displays it: its own sessions act with no privileges. It holds one `Stable` and one `Irc` session that the server
opens, which no client presents.

## Calling a capability

Application code never exposes a mutable object to its caller. It hands out a capability: `object.ScopeTo(actor)`
returns a `Scoped*` view that carries the actor's effective privileges, read once, and offers only what that actor may
do to that object. The view checks authority and then runs the operation, so the rule lives next to the data it
protects. Hosts and the Gateway never call `ScopeTo` for authority: a host translates the wire into a message that
carries its session as actor, and Application does the rest.

A refusal is an outcome, not an exception. Each object has an outcome enum with `Denied = 0` (the caller lacks the
privileges; the answer does not say which) and `Ok = 1`, and the other members start at 2. A valid request the rules do
not allow is an outcome. Data that breaks a rule of the domain is an exception defined in Domain or Application, and a
broken precondition stays a framework exception.

## Invariants

- A server action is allowed by privileges and by nothing else.
- A check requires every privilege it asks for.
- An action on another account needs the privilege of the action, plus `Owner` when the target is a staff account.
- `Owner` passes no lock and owns no action but the granting of staff privileges.
- Every account holds `Player`.
- A silence stops chat only and ends by itself.
- Names are unique among live accounts, compared case-insensitively with a space equal to an underscore.
- Only the console is exempt from privilege checks; BasilBot's own sessions act with none.

## Related code

- [`UserPrivileges.cs`](../../../src/Basil.Domain/Users/UserPrivileges.cs): the flags, `Allows`, the default and the staff set
- [`UserAuthority.cs`](../../../src/Basil.Domain/Users/UserAuthority.cs): the staff-target rule
- [`UserRecord.cs`](../../../src/Basil.Domain/Users/UserRecord.cs): account data, name rules, silence and deletion
- [`UserActionResult.cs`](../../../src/Basil.Domain/Users/UserActionResult.cs): the outcomes of account actions
- [`IActor.cs`](../../../src/Basil.Application.Shared/Actors/IActor.cs): the actor contract
- [`ScopedPrivileges.cs`](../../../src/Basil.Application.Shared/Privileges/Scoped.cs): the privilege check used by every capability
- [`Locks.cs`](../../../src/Basil.Application.Shared/Settings/Locks.cs): which privilege passes which lock
- [`ScopedUser.cs`](../../../src/Basil.Application.Users/Capabilities/ScopedUser.cs): authority over accounts
- [`UserSilence.cs`](../../../src/Basil.Application.Users/Objects/UserSilence.cs): imposing and lifting a silence
- [`Session.cs`](../../../src/Basil.Application.Sessions/Objects/Session.cs): the session actors and `OperatorSession`
- [`BotSessions.cs`](../../../src/Basil.Application.Sessions/Registry/BotSessions.cs): BasilBot's account and sessions
- [`BasilBot.cs`](../../../src/Basil.Domain/Users/BasilBot.cs): the reserved id
