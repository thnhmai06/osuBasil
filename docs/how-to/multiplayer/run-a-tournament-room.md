# Run a tournament room

Audience: Operators

Use this page to open a tournament room, bring in referees and players, play the rounds of a match and read the result
afterwards. The commands you type in chat are listed with their syntax in the generated BasilBot reference at
`/docs/bot/` on your server ([Generated references](../../reference/servers/generated-references.md)); this page says
which ones to use and in what order. What a tournament room is, and how it differs from an ordinary room, is in
[Rooms and tournaments](../../explanation/multiplayer/rooms-and-tournaments.md).

## Before you start

The account that opens the room needs the `Player` and `Tournament` privileges ([Manage staff privileges](../users/manage-staff-privileges.md)).
The `rooms` lock must be off, unless the account holds `Tournament`, which passes it. An account may have 32 tournament
rooms open at once by default (`rooms.maxTournamentRoomsPerAccount`). The referees need only `Player`.

## Open the room

Type the command in a private message to BasilBot, or in any channel that is not a room's own channel:

```text
!mp make Grand Final
!mp makeprivate Grand Final
```

`make` opens a room anyone may see. `makeprivate` opens one that only its participants and `Tournament` accounts see.
Only you read the answer, because it carries the password. It gives the match id, the name of the room's channel
`#mp_<match id>`, and an invite link that starts with `osump://`. The room is never listed in the osu! lobby, and its
password is always set: if you give none, the server picks a random one.

Whoever opens a room is its creator, whichever way it was opened. If your osu! client is online and in no room, you are
seated as host. If you are already in another room, you stay there and are not the host; use `!mp join <match id>` later
to enter the room without its password. You can also open a room from the HTTP API with `POST /v1/rooms`, or at the
console with `rooms create --name "Grand Final"`, and add `--private` for a private room.

## Add referees

The creator, and a `Tournament` account, decide who the referees are, up to eight. With `!mp addref <name>` and
`!mp removeref <name>` typed in the room's channel, add and remove them, and `!mp listrefs` shows the list. A referee
manages the room like the creator, except for the referee list. A referee keeps the role while disconnected and until it is removed.
The creator cannot be removed, kicked or banned. A referee who loses the `Player` privilege cannot manage until they have it back.

## Bring the players in

Send each player the invite link and the password, or invite them from the room with `!mp invite <name>`. They join from
the osu! client with the password; a player who already sits in another room must leave it first. Referees and the creator can
re-enter without the password. Change the password with `!mp password`, and the room's name and size with `!mp name` and
`!mp size`.

If the room must stay hidden after all, `!mp private on` hides it at once, and `!mp private off` shows it again. Hiding it
removes the people who may no longer read it from its channel.

## Run the rounds

All room commands act on the room whose channel you type in, so you type them in `#mp_<match id>` (in the osu! client,
`#multiplayer`). Choose the beatmap with `!mp map`, the mods with `!mp mods`, and the team and score modes with `!mp set`.
Start the round with `!mp start`, or `!mp start 30` for a countdown of 30 seconds that the bot announces at 60, 30, 10
and 5 seconds and at each of the last four. `!mp timer` runs a countdown that starts nothing, such as a break, and
`!mp aborttimer` cancels either. `!mp abort` ends a running round without a result.

While a round runs, the beatmap, mode, mods, team type, win condition, size and slots cannot change, but the name, password
and privacy can. Players who have not loaded the beatmap 60 seconds after the first one did stop being waited for.

When the players finish, BasilBot says the round ended and waits up to 10 seconds for their scores, the
`multiplayer.rounds.scoreWait` setting. It then announces that all scores arrived, or whose are missing, and the room records the
round. The win condition of the room decides the winner. Performance points never take part. A play that carries a
cheat sign reported by the client is announced privately to the creator and the referees who are online; the server takes
no other action. You decide what that means for the match.

`!mp kick`, `!mp ban`, `!mp move`, `!mp team`, `!mp host`, `!mp clearhost` and `!mp lock` manage the people in the room. A
host keeps only the osu! client's host controls in a tournament room, unless they are also a referee.

## Watch it live

The Lobby tab of the dashboard lists the open rooms, with the actions of a room's managers. A tool can follow a room with
`GET /v1/rooms/{id}` and its match with `GET /v1/matches/{id}`: each answers with a stream of events, a full snapshot
first and the changes of each second after it. [Build an API client](../servers/build-an-api-client.md) shows how to read
one. The osu! tournament client watches rooms too; it needs the `Tournament` privilege, and it joins a room as an observer and
sees its score frames, but it never joins a normal room.

## Close the room

`!mp close` closes it at any time. A tournament room with nobody in it closes by itself after 15 minutes; the bot warns
when 5 minutes remain, and anyone who sits down cancels the wait. Rooms do not survive a restart: a stopping server closes
every room it has open and records the reason as "Server stopped", and any room left open is closed at the next start.

## Read the match report

A tournament room is a recorded match. Its report holds the room's events and every round that was decided, with the
scores. At the console, run `matches list` for the matches, and `matches <id>` for one report:

```bash
docker compose exec basil ./Basil matches 12
```

Through the API, call `GET /v1/matches/{id}`. A private match that has ended is visible to `Tournament` accounts, to its
creator, to referees who were added and not removed, and to players who joined it; everyone else gets "not found". A public
one is visible to every signed-in user.

## Check

The room is open when `rooms list` shows it, or the Lobby tab lists it, with the match id the bot gave you. After a round,
the report of the match lists it with its result, and BasilBot has said in the channel that all scores arrived.
