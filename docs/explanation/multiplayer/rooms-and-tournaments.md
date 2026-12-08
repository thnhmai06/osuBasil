# Rooms and tournaments

Audience: Operators

This page explains the two kinds of multiplayer room on a Basil server, who runs each, who can see each, and what the
server keeps of a match. It is the operator's view; the full rules, with the permission tables and the way scores settle a
round, are in [Multiplayer](multiplayer.md). To open and run a room, see [Run a tournament room](../../how-to/multiplayer/run-a-tournament-room.md).

## Why

Basil exists to run tournament matches, but players also open ordinary rooms from the osu! client and expect them to behave
as they do on the official servers. The two uses want opposite things. A friendly room is public, listed in the lobby, run by
whoever holds the host seat and forgotten when the last player leaves. A tournament match is hidden, protected by a password,
run by staff who may not be playing, and recorded so that its result can be audited later. One room model serves both, and
the kind is chosen when the room opens and never changes.

## The two kinds

| | Normal room | Tournament room |
| --- | --- | --- |
| Opened by | Any `Player`, from the osu! client | An account with `Player` and `Tournament`: `!mp make`, `!mp makeprivate`, the API or the console |
| Listed in the osu! lobby | Yes | Never |
| Seen by | The people in it | Everyone when public; its participants and `Tournament` accounts when private |
| Password | Optional | Always set; a random one when none is given |
| Who manages it | The host | The creator and the referees; the host keeps the osu! client's host controls |
| Can be private | No | Yes |
| Chat channel | Internal, `#multiplayer` in the osu! client | `#mp_<match id>`, which IRC can join |
| When it empties | Closes at once | Closes after 15 minutes |
| Match record and report | None | Yes |

Two numbers name a room, and they are not the same. A normal room has a room number that the osu! client uses and that is
reused after the room closes. A tournament room is named by its match id, which never repeats and appears everywhere a
person reads: in chat, in the API and in the bot's replies. When you tell a referee which room to open, give the match id.

## Who does what in a tournament room

A user can hold several roles in a room at once. The creator opened the room and keeps authority over it for its whole
life: the creator cannot be removed, kicked or banned, and ranks above the referees. Referees, up to eight, manage the
room like the creator except for the referee list, which only the creator and `Tournament` accounts change. The host is
the seat that moves to the next player when the host leaves; in a tournament room the host keeps only the controls the osu!
client gives a host. Players hold slots, and viewers take part without one.

A `Tournament` account acts with the creator's authority in every tournament room, whether it is a member or not. In a
normal room it acts with the host's authority. A creator or referee who has lost the `Player` privilege cannot manage the room.
The console holds every power in every room. Referee, host and creator are separate on purpose: a referee keeps the role while
disconnected, but the host seat moves with the people sitting in the room.

## Privacy

A public tournament room appears in the room lists of everyone, and anyone with the password may join. A private one is
listed and readable only to the people who take part in it, to `Tournament` accounts, and to its creator and referees. A manager
can switch a room to private or public while it is open, and private cuts the people who may no longer read it off at
once. Anyone refused sees "not found", as if the room did not exist.

## Limits you set

An account may have 32 open tournament rooms by default (`rooms.maxTournamentRoomsPerAccount`). The `rooms` lock stops every
account without `Tournament` from opening a room, of either kind; rooms already open are not touched. The wait for a
round's scores is the `multiplayer.rounds.scoreWait` setting. [Configuration](../../reference/servers/configuration.md)
lists all of them.

## The match record

A tournament room leaves a record and a normal room leaves nothing. The record holds the name, creator, start and end, and
privacy. As the match runs it keeps the events of the room (created, referees added or removed, host granted, players
joining, leaving or kicked, closed) and each round once it is decided, aborted or ended, with its scores.

The report is derived from that history, in time order, so there is nothing to keep in step by hand. A match counts as ended
only once its closing event is stored, so a finished match always has a complete report. A room closed because the server
stopped is recorded with the reason "Server stopped". A private finished match is visible to `Tournament` accounts, to its
creator, to referees who were added and not removed, and to the players who joined. Scores, beatmaps and users stay separate
resources with their own rules.

## What the server does not do

It has no mappools, no scrim engine and no `!mp force`. It does not use performance points to decide a winner or to rank
anyone. A cheat sign reported by the osu! client is announced to the room's creator and referees and nothing more, so the
people running the match decide what it means. Tools such as overlays and bracket managers sit on top of the API: they sign
in as ordinary users and follow the room or match over its live stream ([Build an API client](../../how-to/servers/build-an-api-client.md)).

## Invariants

- A room's kind never changes, and only a tournament room has a match, a creator, referees and a password.
- The creator of a tournament room is never removed, kicked or banned.
- A user holds one slot in one room at a time.
- A match id is never reused.
- A finished match always has a complete report.

## Related code

- [`Room.cs`](../../../src/Basil.Domain/Multiplayer/Room/Room.cs): kind, managers and who may view the room
- [`RoomPrivileges.cs`](../../../src/Basil.Domain/Multiplayer/Room/RoomPrivileges.cs): the room roles
- [`MatchReport.cs`](../../../src/Basil.Domain/Multiplayer/Report/MatchReport.cs): the report and its events
- [`ScopedLobby.cs`](../../../src/Basil.Application.Multiplayer/Capabilities/ScopedLobby.cs): opening limits and match visibility
