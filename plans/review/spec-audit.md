# Spec audit: does the code do what the user stories say?

A brief for a session that audits `develop` against the specification. Read-only: the audit writes findings, it does not
change code. The fixes are batched afterwards from the findings.

## Why

Basil's defects are small behaviours that are wrong for the people using it, not crashes (F-121 mods, F-122 and F-132
osu!direct, R2 spectating). The owner's interviews of 2026-12-01 produced the specification those behaviours are judged
against: [`docs/user-stories.md`](../../docs/user-stories.md). The audit walks the code against it in three passes and
records every deviation, so that one batch of fixes can follow.

## Sources, in order of authority

1. **`docs/user-stories.md`**: the specification. Where it and anything else disagree, it wins. Each story names its
   source (`owner`, `bancho`, `osu`, `main`).
2. **bancho.py** at `/mnt/shared/Development/bancho.py/` (indexed by codegraph): the reference for every osu! (stable)
   client behaviour the stories do not settle. Cite file and line.
3. **`main`** branch: what already worked. `develop` must not regress it. `main` has an older layout (`src/`) and has
   hand-written wire tests (for example `tests/Basil.Application.Tests/Services/Beatmaps/DirectSearchServiceTests.cs`);
   compare behaviour and bytes, never code structure. Read it with `git show main:<path>`.
4. **`AGENTS.md`** and the documents it points to: the architecture and rules. Some are outdated by the stories (see
   "Documents to update" in the stories); a conflict there is a finding about the document, not about the code.

## Rules

* Read-only. No code edits, no commits other than the findings file. No tests are run (the owner's rule: tests come at
  the end); a build is allowed to check a doubt.
* Every finding is checked in the code before it is written: quote the file and line. "Probably" is not a finding; an
  unverified suspicion goes under "To check" with what would settle it.
* Do not duplicate: F-001 to F-133 and the layer audit ids (W14, closed) already exist. A known
  finding that turns out still open gets a line in its own entry, not a new id. Known open: R2, C1 (W14 marked done
  but they are not), F-121 to F-133.
* One finding per behaviour. Name the story it breaks (for example `TR-6`, `SPEC-2`).
* Slots are 1 to 16 everywhere except the osu! wire: any 0-based slot outside `WireMap` is a finding.
* MatchId and RoomId are easy to confuse: any user-visible surface that shows a RoomId (wire id) instead of a MatchId
  is a finding.
* User-visible text that changes is a contract change; note the reply enum member or constant involved.

## Finding format

Append to `plans/review/release-1.0.md`, under a new heading `### Found by the spec audit (<date>)`, ids from F-134 on:

```markdown
**F-1xx. <What is wrong, as the user sees it.>** <Pass and area>. Story <id>. `path/File.cs:line` does <what>;
the story says <what>. bancho.py `<file:line>` / `main` `<path>` does <what>, when relevant. Fix direction: <one line>.
```

Severity is left to the owner, except: a privilege or authority hole is marked "security"; a break of the osu! wire or
of a story marked `main` is marked "regression".

## Pass 1: Domain

`Basil.Domain/` holds the rules. A wrong rule here spreads to every flow, so this pass comes first. For each area, read
the rules and compare them with the stories; also check the rules that should exist and do not.

| Area | Files | Stories to check |
| --- | --- | --- |
| Rooms | `Multiplayer/Room/` (`Room`, `RoomSlots`, `RoomRounds`, `RoomMembers`, `RoomSettings`, `RoomSettingsChange`, `RoomRules`, `RoomPrivileges`) | The two kinds of room (nothing tells them apart today); tournament password always present and never empty (TR-5, TR-6); referees at most 8, creator only (TR-8); `private` switch (Room commands); mods in and out of freemod (NR-3, NR-4, F-121); slots 1 to 16; empty timeouts; `set` outside a running round; merged all-or-nothing change for chains (Command chains). |
| Match report | `Multiplayer/Report/` | Normal rooms keep no report (NR-8); visibility follows the current privacy (TR-12, TR-13); win condition decides, never pp (SCORE-3). |
| Users and authority | `Users/`, `Moderation/` | Three branches under Owner and "under authority" (USR-*); `Player` never removed; no restriction; default privileges at registration (ACC-1); Moderator grants only `Supporter`; password at least 8 characters (ACC-7). |
| Sessions | `Sessions/` (`SessionRules`, `Session`, `Credentials`) | Replaceable 10 s, expired 300 s for osu! and IRC; tourney sessions many at once; API never replaced, 8 h (ACC-4 to ACC-6). |
| Chat | `Chat/` | Silenced users read but cannot send (CHAT-4, USR-7); `#multiplayer` of a normal room has no public name (NR-7); message limits. |
| Beatmaps | `Beatmaps/` | Status numbering for osu!direct (`ToOsuApi` is commented out, F-122); hidden sets visible to `Tournament` and Moderators (MAP-3); status decides the leaderboard only (MAP-2). |
| Scores | `Scores/` | Accepted submission rules, grade, leaderboard statuses (SCORE-1, SCORE-2). |
| Game, client, content, spectating | `Game/`, `Client/`, `Content/`, `Spectating/` | Mods validity per mode; presence filter; FAQ and menu rules; spectating values. |

Also check `Basil.Application.*/Capabilities/` where a who-may rule lives (for example `ScopedRoom.Snapshot`, which maps
`Tournament` to creator power in **every** room today, normal ones included, against the stories).

## Pass 2: client to server

For every entry point: what the client sends, what the system does, whether it matches the story and bancho.py. Follow
each from the host through the message, the handler and the capability to the Domain rule.

**osu! (stable) packets** (`Basil.Host.Stable/Packets/`): `BeatmapInfoRequest`, `CantSpectate`, `ChangeAction`,
`ChannelJoin`, `ChannelPart`, `CreateMatch`, `ErrorReport`, `FriendAdd`, `FriendRemove`, `JoinLobby`, `JoinMatch`,
`Logout`, `MatchChangeMods`, `MatchChangePassword`, `MatchChangeSettings`, `MatchChangeSlot`, `MatchChangeTeam`,
`MatchComplete`, `MatchFailed`, `MatchHasBeatmap`, `MatchInvite`, `MatchLoadComplete`, `MatchLock`, `MatchNoBeatmap`,
`MatchNotReady`, `MatchReady`, `MatchScoreUpdate`, `MatchSkipRequest`, `MatchStart`, `MatchTransferHost`, `PartLobby`,
`PartMatch`, `ReceiveUpdates`, `RequestStatusUpdate`, `SendPrivateMessage`, `SendPublicMessage`, `SetAwayMessage`,
`SpectateFrames`, `StartSpectating`, `StopSpectating`, `ToggleBlockNonFriendDms`, `TournamentJoinMatchChannel`,
`TournamentLeaveMatchChannel`, `TournamentMatchInfoRequest`, `UserPresenceRequest`, `UserPresenceRequestAll`,
`UserStatsRequest`. Also the packets bancho.py handles that Basil does not: list them.

**osu! web endpoints** (`Basil.Host.Stable/Web/`, `Routes/`): sign-in at `/`, `/web/osu-submit-modular-selector.php`,
`/web/osu-osz2-getscores.php`, `/web/osu-getreplay.php`, `/web/osu-search.php`, `/web/osu-search-set.php`,
`/d/{setId}`, `/web/maps/{filename}`, `/web/osu-getbeatmapinfo.php`, `/web/osu-getfriends.php`,
`/web/osu-getseasonal.php`, `/web/osu-screenshot.php`, `/web/osu-error.php`, `/web/osu-getfavourites.php`,
`/web/osu-addfavourite.php`, `/web/osu-rate.php`, `/web/osu-comment.php`, `/web/lastfm.php`, `/difficulty-rating`,
`/users` (registration).

**IRC** (`Basil.Host.Irc/Commands/`): `PASS`, `NICK`, `USER`, `CAP`, `AUTHENTICATE`, `PING`, `PONG`, `JOIN`, `PART`,
`PRIVMSG`, `AWAY`, `ISON`, `LIST`, `NAMES`, `WHO`, `WHOIS`, `USERHOST`, `TOPIC`, `MODE`, `KICK`, `MOTD`.

**BasilBot** (`Basil.Infrastructure.Bot/Handlers/Commands/`): every `!mp` subcommand against the room command tables
(where it may be typed, who may run it in each kind of room), the removal of `!mp in` and `!mp out`, `!mp join` for
staff only, `listbans`, `private on|off`, the chain grammar and tiers (room commands only; `&&`, `;`, parentheses,
merged changes, limits), `!help`, `!roll`, `!where`, `!faq`, `!channel`, and the missing `!silence`, `!unsilence`.

**HTTP API** (`Basil.Host.Rest/Routes/`, `Sse/`): `AuthRoutes`, `UserRoutes`, `RoomRoutes`, `ChannelRoutes`,
`BeatmapRoutes`, `ScoreRoutes`, `ContentRoutes`, `MenuRoutes`, `RulesetRoutes`, `MatchRoutes`, `SpectateRoutes`,
`DiagnosticsRoutes`. Check the privilege of each against the permission tables; `POST /v1/rooms` makes tournament
rooms only; `/v1/rooms/{id}` and `/v1/matches/{id}` as the single SSE routes of API-1 to API-3.

**Gateway** (`Basil.Gateway/`): the class and allowance of each entry point against "Capacity and limits" (one load
threshold, getscores its own class, `Tournament` ×4 on tournament multiplayer only), sign-in failures.

## Pass 3: server to client

For every output: what the client receives and whether it is what the story, bancho.py and `main` produce. This pass
finds the F-122 kind of defect (a text or a number the client shows wrongly).

* **osu! packets** written by `Basil.Protocol.Game.Stable/Wire/` and sent by `Basil.Host.Stable/Delivery/`
  (`ChatDelivery`, `RoomDelivery`, `UserDelivery`) and the packet handlers: login reply and the privileges bit
  (Supporter, MAP-4), channel info and the `#multiplayer`/`#spectator` names, presence and stats, room state
  (`UpdateMatch`, slots, mods, password sent only to members), match start, score frames, spectating frames, transfer
  host, notifications, server restart. Who receives each: the audience must follow the stories (normal rooms in the
  lobby, tournament rooms never; private rooms hidden).
* **osu! web answers** (`OsuWebWriter`): leaderboard, submission charts, beatmap info, osu!direct lines (status
  numbering, stars, mode, F-122, F-123), friends, seasonal, replay. Compare each with bancho.py's format and `main`'s
  output byte for byte where `main` has a test or a writer.
* **IRC lines** (`Basil.Host.Irc/Delivery/`, numerics): JOIN/PART/QUIT, NAMES prefixes, PRIVMSG framing, the replies
  of `IrcReply`.
* **BasilBot replies** (`BotReply`, `Data/Localizations/bot.json`): every reply says what happened, names the room by
  its MatchId, `!mp help` answers privately, chain replies.
* **HTTP and SSE**: envelope, error codes and messages, the snapshot and events of `/v1/rooms/{id}` and
  `/v1/matches/{id}` (offline: snapshot then close; live: snapshot then events then `closed`), the spectate stream.

## Deliverable

1. The new findings in `plans/review/release-1.0.md` (ids F-134 on), each verified, each naming its story.
2. A short summary at the top of that new section: counts per pass and area, the regressions from `main`, the security
   findings, and the "To check" items with what would settle them.
3. Stories that turned out ambiguous or contradictory while auditing: list them for the owner; do not decide.
4. One commit on `develop` with only the findings file, ending with the session's attribution lines.

## Order and size

W16 (the rulesets ship with Basil, the ruleset management goes) is done (`4d6c58d4a`), so the removed ruleset paths
are not audited. Pass 2 and Pass 3 run after the Domain rebuild of W18 to W23, on the new code.

Do the passes in order; Pass 1 first because Pass 2 and 3 judge flows against its rules. Within a pass, Multiplayer
first: most of the new decisions are there. The audit is large (about 50 packets, 20 web endpoints, 21 IRC commands,
30 `!mp` subcommands, 12 API route files); it may be split across sessions by pass, each committing its findings.
