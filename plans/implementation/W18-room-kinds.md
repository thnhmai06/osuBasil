# W18: the two kinds of room

Source: `plans/review/release-1.0.md` F-134 to F-145, F-160, decision 21 (`Locks.Rooms`); specification
`docs/user-stories.md` ("Room roles", "Effective power in a room", "The two kinds of room", NR-1 to NR-9, TR-1 to
TR-14, "Room commands", TC-1 to TC-3, API-2, API-3, decisions 1 to 4, 16, 18, 19, 21). The stories win.

Runs beside W19 (user authority) in its own worktree. **Do not touch** `Basil.Domain/Users/`,
`Basil.Domain/Sessions/`, `Basil.Application.Users/`, `Basil.Application.Sessions/`, `Basil.Application.Servers/`
(except where step 12 names a settings key), `Basil.Application.Shared/Actors/`. BasilBot command grammar, chains,
`!mp in/out` removal and `listbans` are W22: in `Basil.Infrastructure.Bot` change only what the steps below name.

## Decisions (fixed, do not reopen)

1. **Room kind is Domain state.** New `Basil.Domain/Multiplayer/Room/RoomKind.cs`: `enum RoomKind : byte { Normal,
   Tournament }`. The Domain `Room` constructor takes the kind; it never changes. `RoomSource.Game` opens `Normal`;
   `RoomSource.Api` (`!mp make`, `!mp makeprivate`, `POST /v1/rooms`, the console) opens `Tournament`.
2. **A normal room has no match.** The Domain `Room` holds `MatchData Data` (name, creator, start, end, privacy) for
   both kinds and `MatchRecord? Match` only for a tournament room (`Match.Value` is the same `Data` object).
   `IsClosed` reads `Data.EndedAt`. `Round.Match` becomes `MatchRecord?` (null in a normal room); code that reads
   stored rounds keeps a non-null match. `Lobby.OpenRoomAsync` stores a match (`Context.Matches.CreateAsync`) only for
   a tournament room; a normal room builds its `MatchData` in memory.
   Every `*Recorder` handler in `Basil.Infrastructure.Multiplayer/Handlers/` returns at once when the room has no
   match (normal rooms keep no report, NR-8).
3. **Identity.** The Application `Room` drops `Id`; it exposes `int? MatchId => Match?.Id` and keeps `WireId`.
   `Lobby` keys its rooms by `WireId`. `Lobby.Find(int matchId)` finds an open tournament room by match id;
   `FindByWireId` stays. `Room.Equals` compares `WireId` and reference (a wire id is unique among open rooms).
   Every surface a user sees (`#mp_<MatchId>`, `/v1/rooms/{MatchId}`, `/v1/matches/{MatchId}`, BasilBot, dashboard)
   uses `MatchId`; a normal room has none and is not found there (API-3, TC-2). The dashboard and the logs show a
   normal room by its name and `WireId` (operator surfaces), never as a match id.
4. **Normal room** (NR-*): listed in the lobby; never private (`isPrivate` refused/ignored for `Game`); password
   optional, set by the host; closes at once when its last player leaves (`Lobby.Emptied` closes it instead of
   starting the empty clock, F-135); no referees and no creator role (F-139, F-140); its host holds every room
   management command (NR-5, NR-6); one room per person (the opener is seated; already enforced by
   `AlreadyInRoom`); `Tournament` gets no power in it (F-142); nobody outside sees it beyond the lobby listing
   (NR-9): not viewable, its chat readable and writable only by the people in it (NR-7).
5. **Tournament room** (TR-*):
   * Opening needs `UserPrivileges.Tournament` (F-136, security). Remove the `Player | Player` branch.
   * At most N open tournament rooms per account, N from the settings (new key `Rooms.MaxTournamentRoomsPerAccount`,
     default 32, a people section; read it through `Context.Settings`), with no exemption (F-137). Delete
     `MaxRoomsPerCreator`.
   * `Locks.Rooms` refuses the opening of every room, both kinds, with no exemption (decision 21).
   * Never listed in the lobby, never sent to lobby watchers (`ListedRooms`, `WatchersOf`).
   * Always has a password (F-138, TR-5, TR-6): the Domain refuses an empty password for a tournament room
     (`RoomSettings` constructor and `Configure` throw `InvalidRoomSettingsException` on an empty password when the
     kind is `Tournament`). Application generates one when none or an empty one is given, at opening and on
     `!mp password` without text: 8 characters from `[a-z0-9]` with `RandomNumberGenerator.GetString`. The opening
     reply already carries the password and the invite link; check it does.
   * Referees: at most `RoomRules.MaxReferees = 8`; a ninth answers the new `RoomActionResult.TooManyReferees`;
     `AddReferee` in a normal room answers the new `RoomActionResult.NotTournament` (append both at the end of the
     enum with summaries; map them in `RoomTargetResults`, `OutcomeTexts`/`MpReplies` with a sentence through the
     reply enums). Only the creator (and `Tournament`, which acts as creator) changes the list (already so).
   * `makeprivate` hides the room from Viewers (TR-13); `!mp private on|off` switches it; turning it on removes from
     `#mp_<MatchId>` every member who can no longer read it and ends their room streams (check how the SSE room
     stream reacts to the settings-changed event and make it close streams of callers who lost the view).
6. **Who manages a room** is a Domain rule: `Room.Managers` (`RoomPrivileges`): `Host` for a normal room,
   `Moderators` (Referee | Creator) for a tournament room. Every `!mp`/API room command in the `Scoped*` views that
   today requires `Staff` or `Moderators` requires `State.Managers` instead (kick, ban, unban, move, team, arrange,
   start, abort, timers, configure, private, room lock, host transfer, close, invite keeps `Player | Managers`).
   Referee list: `Creator` (tournament only).
7. **Host controls of the osu! client** (decision 18, A1, F-141): a new category view
   `ScopedRoomHostControls` (`scoped.HostControls`) holds the operations the osu! client sends as host:
   change settings (`WantedRoomSettings`, packet `MatchChangeSettings`), the room's mods (`MatchChangeMods` from the
   host), slot lock toggle (`MatchLock`), host transfer (`MatchTransferHost`), start (`MatchStart`). They require
   `RoomPrivileges.Host | State.Managers`. The Stable host's messages for those packets go to handlers that call
   `HostControls`; the `!mp`/API messages call the other views. Create separate message types where today one
   message serves both (for example `StartRound` and `SetRoomHost`); a host never decides which. In a normal room
   both views require the host, so behaviour is the same there. `!mp clearhost` (a manager command) removes the host.
8. **Effective power** (decision 1, "Effective power in a room", F-142): in `ScopedRoom.Snapshot`, `Tournament`
   becomes `Creator` only in a tournament room. `RoleGroups` gives `Creator` and `Referee` only in a tournament
   room. In `Domain.Room.Involves`, a `Tournament` account takes part only in tournament rooms.
9. **Viewing and chat** (F-143, F-144, TC-3):
   * `Room.CanBeViewedBy`: normal → `Involves`; tournament → not private, or `Involves`.
   * `RoomChannel.CanRead`: normal → `Involves`; tournament → `CanBeViewedBy` (Viewers read a `make` room's channel).
   * `RoomChannel.CanWrite`: normal → `Involves`; tournament → seated, or holding the referee or creator room role
     by effective power (so a `Tournament` account types `!mp` in `#mp_<n>`), except a tourney client session,
     which writes only when the account actually holds the Referee or Creator role of that room (TC-3).
   * The channel name of a normal room is internal and never listed on IRC: `RoomChannelRules` gets
     `NameFor(Room room)`: `#mp_<MatchId>` for a tournament room, `#mp_r<WireId>` for a normal one, and the IRC
     host's `LIST`/`JOIN` must not offer a normal room's channel (it already refuses non-members; confirm).
10. **Entry** (F-145, TR-7, TR-7a): every join checks the password, in both kinds, `Tournament` included. Only
    `!mp join <MatchId>` re-enters a tournament room without the password, and only for its creator, its referees
    and `Tournament`; for anyone else it answers `Denied`. Replace the `managesAnyRoom` flag of
    `Room.JoinClaiming`/`Join`/`JoinRefusal` by `bool skipPassword`, set only by a new capability method
    `ScopedRoomMembers.RejoinAsync()` (requires tournament kind and creator/referee power) that `!mp join` calls.
    `!mp join` of a normal room answers that the room does not exist (no MatchId). The tourney client watches a
    `make` room without the password and a `makeprivate` room by role (TC-1); it never finds a normal room (TC-2).
11. **A round locks** (F-160, decision 19): `RoomSettings.Configure` refuses during a round only when the change
    touches beatmap, mode, mods, freemod, team type, win condition or size; name, password and privacy change during
    a round. `RoomSlots.MovePlayer`, `SetTeam` and `LockSlot` answer `InProgress` during a round, like `ChangeSlot`
    and `ToggleTeam`. Fix the summaries ("regardless of a round in progress" goes).
12. **Settings key**: add `Rooms.MaxTournamentRoomsPerAccount` (int, 1..1000, default 32) to `ServerSettings` and its
    schema/shipped JSON in the people part; W19 assigns section privileges, so only add the key.
13. **Slots 1 to 16** (decision 16): check that nothing outside `Basil.Host.Stable` (`WireMap`) uses a 0-based slot;
    list any you find in the report, fix the obvious ones.

## Surfaces to update for "no match id in a normal room"

Find every use of the removed `Room.Id` with Rider find-usages. Known: `Basil.Host.Stable/Delivery/RoomDelivery.cs`,
`Basil.Host.Stable/Packets/PacketHandlers.Multiplayer.cs`, `Basil.Host.Rest/Sse/MatchRoutes.cs`,
`Basil.Host.Rest/Sse/RoomLiveFeeds.cs`, `Basil.Host.Rest/Routes/RoomRoutes.cs`, `Basil.Host.Rest/Images/ImageProviders.cs`,
`Basil.Host.Cli/Dashboard/Tabs/RoomDetails.cs`, `LobbyTab.cs`, `Dashboard/Data/DashboardSampler.cs`,
`Basil/Logging/LifecycleLog.cs`, `Basil.Infrastructure.Bot/Workers/RoomCountdowns.cs`,
`Basil.Infrastructure.Bot/Handlers/Commands/Mp/MpCommands.Lifecycle.cs`, `Basil.Application.Chat/Objects/RoomChannel.cs`,
`Basil.Infrastructure.Multiplayer/Persistence/EfRoundScoreRepository.cs`, `LobbyRoomClosedRecorder.cs`,
`LobbyMatchRecoveredRecorder.cs`. The API room list (`SearchRooms`) and `GET /v1/rooms/{id}` show tournament rooms
only.

## Docs (same commit)

`docs/for-developers/multiplayer.md` (two kinds of room, RoomId and MatchId, password rules, referees, empty
timeouts, host controls, slot numbering), `AGENTS.md` "Authority" (creator, referee, host per kind; `Tournament`
in tournament rooms only), `docs/for-developers/chat.md` and `docs/for-developers/irc.md` (`#multiplayer` of normal
rooms, tourney client read-only). Link to `docs/user-stories.md` instead of copying its tables.

## Rules for the implementer

* Read `AGENTS.md`, `docs/for-agents/application-design.md` and `docs/for-developers/multiplayer.md` first. Rules
  live in Domain (synchronous, no lock, no timer, no repository); Application holds the lock, the lobby, timers and
  events; hosts only translate. Never await under the room lock.
* Use Rider MCP (`mcp__mcpm_rider__find_usages`, `rename_refactoring`, `search_symbol`; load with ToolSearch
  `select:`) and `mcp__mcpm_codegraph__codegraph_explore`. bancho.py is at `/mnt/shared/Development/bancho.py/`
  (codegraph `projectPath`) for osu! client behaviour.
* Build only: `dotnet build Basil.slnx -c Release --nologo -v q`. No tests. No commit, no `git add`.
* No `.ConfigureAwait(false)`, no reformatting of untouched lines, keep tabs and final newlines, XML docs describe
  behaviour (AGENTS rule 6). New reply texts go through the reply enums.
* Write a report to `/tmp/claude-1000/w18-report.md`: files changed, each decision → where, open questions, anything
  not done.
