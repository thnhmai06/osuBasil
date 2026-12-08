# Multiplayer

Audience: Developers

This page explains how Basil models a multiplayer room: the two kinds of room, who may do what in each, how slots and
rounds work, how scores settle a round, how rooms close, and what is kept of a match afterwards. Read it before you touch
rooms, the lobby, `!mp` authorization or the match report. What an operator sees of the same rules is in
[Rooms and tournaments](rooms-and-tournaments.md); the privilege flags are in
[Privileges](../../reference/users/privileges.md).

## Why

Basil exists to run tournament matches, but players also open ordinary rooms from the osu! client and expect them to
behave as they do on bancho. The two uses want opposite things. A friendly room is public, listed, managed by whoever
holds the host seat and forgotten when the last player leaves. A tournament match is hidden, protected by a password,
managed by staff who may not even be playing, and recorded so that its result can be audited. One room model carries
both, with the difference decided once, when the room opens, and then fixed for its whole life.

## The two kinds of room

A room is `Normal` or `Tournament` (`RoomKind`) and never changes kind.

| | Normal room | Tournament room |
| --- | --- | --- |
| Opened by | Any `Player`, from the osu! client | An account with `Player` and `Tournament`, through `!mp make`, `!mp makeprivate`, the HTTP API or the console |
| Named by | A room number that is reused after it closes, seen only on the osu! wire | The id of its match, which never repeats |
| Listed in the osu! lobby | Yes | Never |
| Visible to | The people in it | Everyone when public; its participants and `Tournament` when private |
| Password | Optional | Always; an empty one is replaced by a random one |
| Creator and referees | None; the host manages | The creator, up to 8 referees and the host |
| Match record and report | None | Yes |
| Chat channel | `#mp_r<room number>`, internal, never joinable from IRC | `#mp_<match id>`, joinable from IRC by whoever may read it |
| When it empties | Closes at once | Closes after 15 minutes |

A normal room is never private, and asking to make one private is refused. The osu! client reaches either kind's
channel as `#multiplayer`.

Two numbers name a room and they are not interchangeable. The room number belongs to the osu! wire and is recycled. The
match id belongs to a tournament room, appears in every surface a person reads (chat, the HTTP API, replies) and stays
unique forever. A normal room has no match id.

Slots are numbered 1 to 16 everywhere except on the osu! wire, which numbers from 0.

## Roles and authority

A user holds some of five roles in a room, and may hold several at once (`RoomPrivileges`): `Viewer` takes part without a
slot, `Player` holds a slot, `Host` is the current host, `Referee` helps the creator, and `Creator` opened a tournament
room. The roles that manage a room are `Room.Managers`: the host in a normal room, the referees and the creator in a
tournament room. The role flags are per room and have nothing to do with the account's `UserPrivileges`; the two meet only
in the rules below.

Referee, host and creator have different lifetimes. The creator is remembered on the match and cannot be removed or
kicked, and is not in the referee list. A referee keeps the role while disconnected and until the creator removes them.
The host is a seat that moves to the next player in slot order when the host leaves; a room with no host
gives it to the next player who sits down.

The account's privileges feed in as follows:

- `Tournament` acts with the creator's authority in every tournament room, member or not. In a normal room it acts with the
  host's authority without being the host or a member.
- Any other account holds room roles only while it has `Player`: a creator or referee who lost `Player` cannot manage.
- The console holds every power in every room.

An operation is asked of `room.ScopeTo(actor)`. The view is a snapshot of the actor's roles taken when it is created, and it
checks authority only, never the transport the request came from. A refusal is the outcome `Denied`.

### Who may do what

The first table is a normal room; the second a tournament room. A cell names who holds the right, and the host controls are
the ones the osu! client offers its host.

| Action in a normal room | Seated player | Host | `Tournament` |
| --- | --- | --- | --- |
| Join (needs `Player`; password when one is set), leave | Yes | Yes | Yes |
| Change own slot, ready, team toggle, own mods in free mods | Yes | Yes | If seated |
| Invite someone | Yes | Yes | Yes |
| Change settings, beatmap, mods, password, slot locks; hand the host on; start a round | No | Yes | Yes |
| Kick, ban, unban, move a player, set a team, lock the slots, abort a round, set or clear the host, close the room | No | Yes | Yes |
| Add or remove referees; make private | Refused: a normal room has neither | Refused | Refused |

| Action in a tournament room | Seated player | Host | Referee | Creator | `Tournament` |
| --- | --- | --- | --- | --- | --- |
| Join with the password (needs `Player`) | Yes | Yes | Yes | Yes | Yes |
| Re-enter without the password | No | No | Yes | Yes | Yes |
| Change own slot, ready, team toggle, own mods in free mods | Yes | Yes | Yes | Yes | If seated |
| Change settings, beatmap, mods, slot locks; hand the host on; start a round | No | Yes | Yes | Yes | Yes |
| Change the password | No | No | Yes | Yes | Yes |
| Invite, kick, ban, unban, move a player, set a team, lock the slots, abort a round, set or clear the host, close the room | No | No | Yes | Yes | Yes |
| Add or remove referees | No | No | No | Yes | Yes |
| Read a private room | Members | Members | Yes | Yes | Yes |

A host who is not also a referee keeps only the osu! client's host controls in a tournament room. Nobody can kick or ban
the creator or a referee. An invitation is blocked by a user who blocks the inviter, unless the inviter is `Tournament` in
a tournament room.

### Chat and observers

Who reads and writes a room's channel follows the room: in a normal room only the people in it; in a tournament room
everyone may read a public room and only participants and `Tournament` a private one. Writing in a tournament room is for
its players, creator and referees (while they hold `Player`) and for `Tournament`, from any client. See [Chat](../chat/chat.md).

The osu! tournament client signs in as a `StableTourney` session, which needs `Tournament` (see
[Sessions](../sessions/sessions.md)). It never finds a normal room. In a tournament room it joins as an observer: it is
refused when its account already holds a slot, it is told the room's score frames. Spectating a player is a session concern described in the same page; a block never affects it.

## Rooms

### Opening

A normal room is opened from the osu! client by a `Player` who is not already in a room (`AlreadyInRoom`), with the
creator seated as host. A tournament room needs `Player` and `Tournament`. Both kinds are refused with `Locked` while the
`Rooms` lock is set and the opener lacks `Tournament`. An account may hold only a limited number of open tournament rooms
(`TooManyRooms`; the `rooms` setting `maxTournamentRoomsPerAccount`, 32 by default), and the server runs out of room
numbers at 65535 (`NoRoomId`). A tournament room's name is cut to 50 characters, and a blank name is refused.

A tournament room seats its creator as host when the creator's osu! client is online, may join, and is not already in
another room. A creator already in another room stays there and does not become host. A tournament room that opens empty
starts its empty clock immediately.

### Joining

A join needs `Player`, the right password, and no ban. A user in another room is refused (`InAnotherRoom`), and a user who
observes the room cannot also play in it. A second connection of the same account replaces the first only when the first
is no longer open. Two joins by one client cannot race: the lobby lets a client claim one room at a time.

### Slots

A room has 16 slots, and its size, from 2 to 16, counts usable ones: lowering the size locks empty slots, never evicts a
player. A player takes the first open slot, joins the red team in a team mode, and becomes host when the room has none.
Locking a slot evicts its occupant; nobody can lock their own slot. `!mp lock` is a different lock: it freezes players'
own slot and team changes while managers can still move them.

The settings follow rules that keep the room consistent. Changing the mode strips mods the new mode does not allow, from
the room and from every player. A tag team type exists only in osu!, so a mode change turns a tag type into the matching
team type and a tag type asked for in another mode is refused (`TagNotAvailable`). Changing the team type puts everyone on
red. Speed-changing mods belong to the room alone. In free mods each player holds their own other mods, which cannot change
while the player is ready. Changing the beatmap returns ready players to not ready. A change that touches what a round
plays with is refused while a round runs (`InProgress`). A settings change is one operation: it is validated whole and the
room is unchanged when it fails.

### Closing

A normal room closes when its last player leaves. A tournament room waits 15 minutes after its last player left; the
server announces the closing when 5 minutes remain, and anyone who sits down cancels the wait. A manager can close either
kind at any time, and a stopping server closes every room. Rooms never survive a restart: at startup every match left open
is closed and its running round aborted.

Closing aborts a running round, decides at once a finished round that still waits for scores, empties every slot, and answers
every later action with `RoomClosed`.

## Rounds

A manager or the host starts a round, which needs a beatmap (`NoBeatmap`) and no round in progress. Every seated player who
has the beatmap plays; a player marked as lacking it sits out. A round with nobody to play ends at once. Rounds are
numbered from 1 in the room, and an aborted round keeps its number.

While the round runs, players report that they loaded, skipped the intro, failed or finished. The first all-loaded and
all-skipped states are announced once. Players who have not loaded the beatmap 60 seconds after the first player did, or
after the round began when nobody has, stop being waited for and return to not ready. That deadline is not a timer: the
next operation that enters the room applies it. The round ends when no player is left playing, which a leave, a kick, a ban
or an evicted slot can cause as well as a finish, and a manager can abort it. An aborted round has no result.

### How scores settle a round

A round that ends because players finished is settled by their scores. Each player who finished or still plays owes one
score, and a player who left before finishing is struck off and owes none. A score submitted through the scores module
(see [Scores](../scores/scores.md)) counts when its beatmap is the round's and its player is still awaited, whether the
play passed or failed. The round is decided once, at the first of these moments: every awaited score has arrived; the wait
of `multiplayer.rounds.scoreWait` (10 seconds by default) runs out; the next round starts; the room closes. Players whose
scores never came are listed as missing, and a round decided with no participants has no result.

The win condition decides the winner (`GameWinCondition`). Score and ScoreV2 compare total score, accuracy compares
accuracy, combo compares max combo. In a head-to-head round passed plays rank ahead of failed ones, and the best play wins
unless it ties the runner-up. A tie in combo, or in accuracy at 100%, goes to the higher total score; any other tie is a
draw. In a team mode each team's value is the sum of its players who passed, the total of all its players only when nobody
passed on either side, and equal values are a draw. A team alone with scores wins. Performance points never take part (see
[Scores](../scores/scores.md)).

## Concurrency

A room is mutable shared state with one lock of its own. Every operation that reads and then changes a room is a
synchronous method of the Application `Room`: it enters the lock, calls the Domain rule, publishes its events and
returns, so a subscriber never sees an older state after a newer one. Nothing awaits while the lock is held; capabilities
resolve users and other objects before they call in. The countdown and score-wait timers take the same lock when they fire,
and the load deadline is applied by whoever enters next. The lobby has a separate short lock for room numbers, claims and
adding a room, and the rules never hold both for longer than one call. Do not add a second synchronization mechanism for
the same state.

## Match record and report

A tournament room is a recorded match; a normal room leaves nothing behind. The match record holds the name, creator, start
and end and privacy. As the match runs the server records events (the room created, a referee added or removed, a host
granted, a player joined, left or kicked, the room closed) and each round once it is decided, aborted or ended with its
scores. A match reads as ended only after its closing event is stored, so a finished match always has a complete report.

The report is derived from this history, in time order; there is no second mutable report to keep in step. A reader sees an
open match as the live room does and a finished one by stored data: a private finished match is visible to `Tournament`, to
its creator, to referees who were added and not removed, and to players who joined. The restriction covers the record, its
rounds, events and report; scores, beatmaps and users stay independent resources with their own rules. A caller without an
account sees only public matches.

Both the open room and the finished match can be followed live over HTTP; see [Server-Sent Events](../servers/sse.md).

## Invariants

- A room's kind never changes, and only a tournament room has a match, a creator, referees and a password.
- A slot is numbered 1 to 16, and no user holds two slots or two rooms.
- The creator is never removed, kicked or banned, and only the creator or `Tournament` changes the referee list.
- Every refusal is `Denied` or a reason of the object that owns the rule; a refusal never says which privilege is missing.
- A round is decided at most once, and its result is stored, never recomputed.
- A closed room answers `RoomClosed` to everything.
- Nothing awaits under a room's lock.
- pp never decides anything in a room.

## Related code

- [`Room.cs`](../../../src/Basil.Domain/Multiplayer/Room/Room.cs): kind, managers, who may view the room
- [`RoomPrivileges.cs`](../../../src/Basil.Domain/Multiplayer/Room/RoomPrivileges.cs): the room roles and their groups
- [`RoomMembers.cs`](../../../src/Basil.Domain/Multiplayer/Room/RoomMembers.cs): referees, host, kick and ban
- [`RoomSlots.cs`](../../../src/Basil.Domain/Multiplayer/Room/RoomSlots.cs): seating, slot rules
- [`RoomSettings.cs`](../../../src/Basil.Domain/Multiplayer/Room/RoomSettings.cs): the rules of a settings change
- [`RoomRounds.cs`](../../../src/Basil.Domain/Multiplayer/Room/RoomRounds.cs): starting, running and settling rounds
- [`RoundSettlement.cs`](../../../src/Basil.Domain/Multiplayer/Room/RoundSettlement.cs): which scores a round awaits
- [`RoundResult.cs`](../../../src/Basil.Domain/Multiplayer/Report/Rounds/RoundResult.cs): deciding a winner
- [`MatchReport.cs`](../../../src/Basil.Domain/Multiplayer/Report/MatchReport.cs): the report and its events
- [`Room.cs`](../../../src/Basil.Application.Multiplayer/Objects/Rooms/Room.cs): the live room and its lock
- [`ScopedRoom.cs`](../../../src/Basil.Application.Multiplayer/Capabilities/Rooms/ScopedRoom.cs): how an actor's room roles are derived
- [`ScopedRoomHostControls.cs`](../../../src/Basil.Application.Multiplayer/Capabilities/Rooms/ScopedRoomHostControls.cs): the host controls
- [`Lobby.cs`](../../../src/Basil.Application.Multiplayer/Registry/Lobby.cs): opening, claims, closing and the empty clock
- [`ScopedLobby.cs`](../../../src/Basil.Application.Multiplayer/Capabilities/ScopedLobby.cs): opening limits and match visibility
- [`EmptyRoomCloser.cs`](../../../src/Basil.Infrastructure.Multiplayer/Workers/EmptyRoomCloser.cs): the worker that closes empty rooms
- [`GetMatchReportHandler.cs`](../../../src/Basil.Infrastructure.Multiplayer/Handlers/GetMatchReportHandler.cs): who reads a report
