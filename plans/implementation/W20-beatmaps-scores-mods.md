# W20: beatmapsets, osu!direct, leaderboard, the host's mods

Source: `plans/review/release-1.0.md` F-121, F-122, F-123, F-132, F-154, F-155, F-158; specification
`docs/user-stories.md` MAP-1 to MAP-7, SCORE-2, NR-3, NR-4, "Content and system". bancho.py at
`/mnt/shared/Development/bancho.py/` (codegraph `projectPath`) is the reference for the osu! client; `main` is the
reference for the bytes it already wrote (`git show main:<path>`). Runs after W18 and W19 are merged.

## Decisions (fixed)

1. **Beatmapset privileges** (F-154 security, F-155, MAP-1 to MAP-3): uploading an `.osz`
   (`ScopedServerBeatmapsets.MayUploadAsync` and the upload path), deleting, hiding, locking and setting the status
   (`ScopedBeatmapset`) need `Moderator` (Owner passes as everywhere: use the same "Moderator or Owner" helper W19
   introduced, if any; otherwise check both flags). The `Beatmapsets` lock no longer matters for players (they cannot
   upload); keep the lock for Moderators only if the settings still define it, otherwise leave it. Hidden sets are
   visible to `Tournament` or `Moderator` (`BeatmapsetRecord.MayViewHidden`); Owner too.
2. **Download open to players** (F-132, MAP-4, MAP-5): `/d/{setId}` needs only a signed-in player
   (`OpenBeatmapsetArchiveDirectHandler` drops `MayUseDirect`). `osu-search.php` and `osu-search-set.php` need a
   signed-in, online osu! player, as bancho.py (`app/api/domains/osu.py:378-469`); the Supporter bit sent at sign-in
   gates browsing in the client. Remove the Supporter check from both search endpoints; if `MayUseDirect` is then
   unused, delete it.
3. **osu!direct status** (F-122, regression from `main`, MAP-6): restore `BeatmapsetStatusExtensions.ToOsuApi()`
   (Pending 0, Ranked 1, Approved 2, Qualified 3, Loved 4) and write it in every osu!direct line
   (`DirectSetOf` in `Basil.Host.Stable/Web/OsuWebRoutes.cs`). Delete the commented-out `FromOsuApi` unless used.
4. **osu!direct stars and mode** (F-123, MAP-6): stars to two decimals under the invariant culture, the difficulty's
   own mode (`@<mode number>` of that beatmap, not the set's first). Compare `develop`'s `OsuWebWriter.DirectLine`
   and `Difficulty` with `main`'s writer (find it with `git grep -n "osz|" main -- src`) and bancho.py's
   `format_direct_search_response`; make the bytes match bancho.py's format where `main` and bancho.py agree, and
   write in the report every difference that remains and why. `osu-search-set.php` answers the set line as bancho.py
   does (no difficulties). Check how `map.Metadata.Mode` is filled at import for a non-standard `.osu` file; fix the
   import if it stores standard for every map.
5. **Leaderboard** (F-158, SCORE-2): a Domain rule `BeatmapsetStatus.HasLeaderboard()` true for Ranked, Approved and
   Loved only. `GetScoresAsync` answers `<status>|false` (game numbering, as today's enum carries it) when the set has
   no leaderboard, as bancho.py `getScores` (`osu.py:914-922`). The `v` parameter is the leaderboard type, as
   bancho.py `LeaderboardType` (Local 0, Top 1, Mods 2, Friends 3, Country 4): Mods filters by the requested mods;
   Friends limits to the player's friends and the player (read friends through the relationship registry of Users);
   Country limits to the player's country; Top and Local show the global list. Add a leaderboard type enum in Domain
   Scores (or the Scores Application messages) and carry it in `GetLeaderboard`; the host maps the wire number.
   Order stays by score (pp never ranks).
6. **The host's mods from the game** (F-121, NR-3, NR-4, decision 18): bancho.py `MatchChangeMods`
   (`app/api/domains/cho.py:1766-1793`): freemod off: the host's mods become the room's mods, anyone else is ignored;
   freemod on: the host's speed-changing mods go to the room's mods and the rest to the host's slot; every other
   player's mods go to their own slot, speed-changing mods stripped (not refused). Put the rule in Domain
   (`RoomSlots`/`RoomSettings`), reached through the host-controls view W18 added for the host and the slot view for
   the others; the room's mods follow the same validity rules as `!mp mods`.

## Docs

`docs/for-developers/osu-stable.md` (osu!direct, download, leaderboard types), the beatmap privileges in the docs
that list them. Link to the stories.

## Rules for the implementer

Same as every phase: read `AGENTS.md` first; codegraph and Rider MCP for reading and usages; build only
(`dotnet build Basil.slnx -c Release --nologo -v q`), no tests, no commit, no `git add`; no `.ConfigureAwait(false)`;
user-visible texts through the reply classes. Report to `/tmp/claude-1000/w20-report.md`.
