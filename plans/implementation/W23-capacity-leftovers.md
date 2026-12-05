# W23: capacity, Gateway and the leftovers

Source: `plans/review/release-1.0.md` F-026 (routes), F-067, F-083, F-084, F-085, F-120, F-126, E8.11 (docs half not
done by W22), the IRC multi-line action (W7 leftover); specification `docs/user-stories.md` "Capacity and limits",
decision 15. Runs after W22 is merged. Two implementers in parallel worktrees: **W23-A** (sections A and B) and
**W23-C** (sections C and D); their files do not overlap (A/B: `Basil.Gateway`, `Basil.Host.*` routes and options,
`Basil/`; C/D: `Basil.Host.Cli`, `.github/`, `docs/`, `docker/`). Where a file falls in both, A/B owns it.

## A. Capacity (decision 15, F-126)

Bring `GatewayLimits` and `Admission` to the stories' "Values" table:

* One load threshold, 0.9, for every class: `Sheds` uses one value; remove `DegradedAbove`/`ShedAbove` if nothing else
  needs them (`HealthAt` reports shedding at the same threshold).
* `getscores` is its own work class (`WorkClass.Scores` or similar): 300 per minute per user, its own concurrency
  (use the listing concurrency value 32 unless the code shows a better existing number), not shed before 0.9. Assign
  `/web/osu-osz2-getscores.php` to it.
* The `Tournament` ×4 allowance (Elevated tier) applies only to the tournament-multiplayer entry points: room commands
  (`POST /v1/rooms...`, `!mp` through chat), making rooms, room streams. Every other class admits `Tournament` as
  everyone. Decide per entry point through its admission policy, not by the session kind.
* Sessions target 2 000: no code change unless a hard-coded cap is lower; list what you find.
* Keep the settings keys (D2); any new key goes in the right settings section with a default from the table.

## B. Hosts and core leftovers

1. **Authorize before reading the body** (F-026 routes): `PATCH /v1/users/{id}`, `PATCH /v1/beatmapsets/{id}`,
   `POST`/`PATCH /v1/channels`, `POST /v1/rooms` send an early `May…` authorization message (the pattern W4/W10 used,
   for example `MayAnnounce`) before `ReadBodyAsync`; a caller without the privilege gets 403 before any 422.
2. **API reference** (F-067): `UserRoutes.cs:64` names the session types (no "bitmask"); every route description
   follows `AGENTS.md` rule 5 (what it provides, special cases, related routes, errors), no implementation detail;
   OpenAPI lists the error codes each route can answer (add a per-route `.Errors(...)` helper or reuse the existing
   response metadata; one place maps outcome to status). `BotReference` and `IrcReference` get one worked example
   each.
3. **IRC multi-line action** (W7): `MessageDelivery.cs` frames every line of a multi-line or long action as an action
   (split first, then wrap each line in `CtcpAction`).
4. **Options binding** (F-084, D44): `RestHost.cs:26`, `IrcHost.cs:27-29`, `TelemetrySetup.cs:20` bind their options
   types from their section (`Bind`/`Configure<T>`), keeping every key path and environment variable name.
   `ContentReference.cs:84` stops catching `FormatException` around `Parse` (use `TryParse`). Update
   `docs/for-developers/migration-status.md` to what is true. `SessionRegistry` (545 lines): split only if a clear
   responsibility can leave without changing behaviour; otherwise leave it and say why in the report.
5. **Small leftovers** (F-085): `Api.cs:74` takes the time from the injected `TimeProvider`; delete the unused
   `DashboardModel` output list and property (C/D owns `Basil.Host.Cli`, so leave this one to C/D).

## C. Console and operation

1. F-083: `CommandActions.cs:41-45` shows a failure toast (not "cannot") when the check faulted, and logs it.
2. F-085: delete the unused `DashboardModel._output`, `Output` and their lock.
3. F-120 (owner question Q3, decided for now): `CHANGELOG.md` was removed by the owner (`f8c75b63b`); `release.yml`
   drops the step that requires a changelog section and creates the release with GitHub's generated notes
   (`generate_release_notes: true` or `gh release create --generate-notes`). Do not add a `CHANGELOG.md`.
4. Leave F-036 (`Trace` in `appsettings.json`) and F-102 (HSTS) untouched: they wait for the owner (Q1, Q4).

## D. Documentation

1. E8.11: `docs/for-client/basil-bot.md` names no internal project, holds a worked `!mp` session for a referee of a
   tournament room, and follows `docs/for-developers/docs-guideline.md`. If W22 already did it, check and fix.
2. Every row of the stories' "Documents to update" table: check the named document says what the stories say (link
   to the stories instead of copying tables). W18 to W22 updated most; fix what is left, and list per document what
   you changed or found already right.
3. `docs/for-developers/logging.md` and `docs/for-technicians/logging.md`: say what the code does (one pipeline, no
   per-session files, `Trace` available for requests, packets and IRC lines); do not change the shipped levels.

## Rules for the implementers

Same as every phase: read `AGENTS.md` first; codegraph and Rider MCP; build only
(`dotnet build Basil.slnx -c Release --nologo -v q`), no tests, no commit, no `git add`; no `.ConfigureAwait(false)`;
user-visible text through the reply classes. Reports: `/tmp/claude-1000/w23a-report.md`, `/tmp/claude-1000/w23c-report.md`.
