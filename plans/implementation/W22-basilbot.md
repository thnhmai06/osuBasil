# W22: BasilBot

Source: `plans/review/release-1.0.md` F-009, F-026 (bot half); specification `docs/user-stories.md` BOT-1 to BOT-4,
"Room commands" (where each command may be typed and who may run it), "Command chains", decisions 12 to 14, USR-7,
CHAT-4. Runs after W18 to W21 are merged (rooms have kinds, `Room.MatchId`, managers per kind; users have the
"under" rule).

## Decisions (fixed)

1. **`!silence <user> <duration> <reason>` and `!unsilence <user>`** (BOT-3, USR-7): Moderator, on users under them,
   through the existing Users silence capability (`ScopedUserSilence`); the duration grammar is the one the API and
   console use (find it; reuse it). Add both to `CommandCatalog`, `BotReply` (with defaults) and the generated
   BasilBot reference. Not chainable.
2. **No remote control** (decision 13): remove `!mp in`, `MpTargets` and every `@<id>(...)` form if present. A room
   command acts on the room of the channel it is typed in: `#mp_<MatchId>` for a tournament room, the normal room's
   channel (`#multiplayer` in the client) for a normal room. Typed anywhere else, it answers that it must be sent in
   the room's channel (a new `BotReply`). The "seated room" fallback (c) of `ResolveRoom` goes too: the osu! client
   sends `#multiplayer` messages to the room channel already; check that a host typing `!mp` in `#multiplayer` of a
   normal room reaches its room.
3. **Where each command may be typed**: `!mp help` anywhere, answered in a private message; `!mp make`,
   `!mp makeprivate` and `!mp join <MatchId>` only in a private message or a general channel, never in a room channel
   (answer with a new `BotReply` there); every other `!mp` command only in the room's channel. `!mp join` is the
   re-entry of W18 (`ScopedRoomMembers.RejoinAsync`).
4. **Who may run each command** follows the capability (`Room.Managers`, W18); BasilBot adds no privilege rule. Remove
   any privilege test in the bot that duplicates one (`AGENTS.md`: a bot command runs with the typist's privileges).
   `addref`, `removeref`, `listrefs` answer in a normal room that the room has no referees.
5. **Authorize before looking up** (F-026, bot half): every `!mp` command that names a user resolves the name only
   after the capability says the typist may act (call the `Require…`/`May…` check of the view first, or send the
   message with the raw name and let the handler resolve after the check). Same for `addref`/`removeref`.
6. **`banlist` is renamed `listbans`** (decision 14) everywhere (command, catalog, replies, docs). No alias.
7. **Command chains** ("Command chains" section of the stories): only room commands chain; `!roll`, `!where`,
   `!faq`, `!channel`, `!help`, `!silence`, `!unsilence`, `!mp help`, `make`, `makeprivate`, `join` never chain (a
   chain containing one is refused with a reply naming it). Grammar: `&&` (AND, left to right, the right side runs
   only when the left succeeded), `;` (OR, every side runs), same precedence, left-associative, parentheses first;
   at most 32 commands and 8 levels of parentheses (refuse beyond with a reply). A command succeeds when its outcome
   is `Ok`. Nothing is undone. The sides of `;` at the same level run by tier (the table of the stories: 1 setup,
   2 `map`, 3 `mods`, 4 people, 5 read-only, 6 stop, 7 start, 8 `close`), lowest first, written order kept inside a
   tier; a parenthesised clause runs before the single commands of its level. Tiers 1, 2 and 3: the changes of the
   tier are merged into one `RoomSettingsChange` (plus the room lock for `lock`/`unlock`) applied once, all or
   nothing; the reply names the invalid part. Tier 4: the people changes of the tier are checked first and applied
   only if all are valid, under the room's lock (add one Application `Room` method that takes the list, asks the
   Domain for each refusal without changing anything, then applies them; the Domain gets side-effect-free check
   methods next to the existing operations). Rewrite `CommandLine` as a small recursive-descent parser producing a
   tree; keep it in `Basil.Infrastructure.Bot/Handlers/Commands/`. Each command still counts against the chat rate
   limit.
8. **One answer per help** (F-009): `!help` and `!help mp` answer one message each (a comma list), like `!mp help`.
9. **Strict mod parsing** (F-009): `!mp mods` with an unknown acronym answers which token is unknown and changes
   nothing (do not change `GameMods.FromModString` for other callers; add a strict parser in Domain Game and use it in
   the bot and the API room `mods` command).
10. **Replies say what happened** (F-009): an invite to a user with no osu! client says the user is not in game
    (trace how `RoomPlayerInvited` is delivered; answer `TargetOffline` from the room when the target has no open
    osu! client). Every reply names a tournament room by its MatchId; a normal room by "this room".
11. **Humanizer pass**: every `BotReply` default text added or changed in W18 to W22 goes through the `humanizer`
    skill (a Haiku agent will do this after you; leave the texts plain and short, and list every new or changed member
    in the report).

## Docs

`docs/for-developers/working-scopes.md` (`!silence`, normal rooms not recorded, no remote control, chains),
`docs/for-client/basil-bot.md` (a worked `!mp` session, no internal project names: E8.11). The command reference is
generated; do not write a second one.

## Rules for the implementer

Same as every phase: read `AGENTS.md` first; codegraph and Rider MCP; build only
(`dotnet build Basil.slnx -c Release --nologo -v q`), no tests, no commit, no `git add`; no `.ConfigureAwait(false)`.
Report to `/tmp/claude-1000/w22-report.md`.
