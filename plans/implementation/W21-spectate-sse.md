# W21: spectating, one SSE route per live resource, the match stream

Source: `plans/review/release-1.0.md` F-041 (R2), F-082, F-124, F-157; specification `docs/user-stories.md` SPEC-1 to
SPEC-7, API-1 to API-6, decision 6 and 7. Runs after W18 to W20 are merged.

## Decisions (fixed)

1. **A block does not touch spectating** (F-157, SPEC-6): remove the block check from
   `ScopedStableSession.SpectateAsync` (`Basil.Application.Sessions/Capabilities/ScopedStableSession.cs`). If the
   `Blocked` outcome is then unused on that path, remove it from that path only (keep enum members other code uses).
2. **The spectate route only translates** (F-041, R2, SPEC-2, SPEC-4, SPEC-5): `SpectateRoutes.SpectateAsync` stops
   reading `SessionRegistry`. It sends one message carrying the target user id (for example `SpectateUser` taking the
   id instead of a `StableSession`); Sessions finds the player's open osu! client and answers
   `SessionAuthResult.TargetOffline` when there is none; the route maps the outcome with `Refusal()`. The stop on
   disconnect goes through a message too. Self-spectating is allowed; the player's own client does not show that
   spectator (check `Session.Spectate`). An API stream keeps the player it was opened on: an osu! client of the same
   account switching to another player must neither move nor end it (verify `SessionRegistry.FindSpectating` and the
   spectator bookkeeping; fix if one list holds both). Update the route description: no "blocks" sentence, 409 only
   for an offline player, the description order of `AGENTS.md` rule 5.
3. **One SSE route per live resource** (decision 7, API-1, API-2): `GET /v1/rooms/{id}` becomes the SSE stream of the
   room record (snapshot, then events, then `closed` when the room closes); `/v1/rooms/{id}/live` is removed;
   `GET /v1/matches/{id}` stays SSE (finished match: snapshot, then the connection closes; running: snapshot, events,
   `closed`). A normal room or an unknown id is 404 on both (W18 made normal rooms match-less). The room list
   `GET /v1/rooms` stays plain JSON. Room command routes (`POST /v1/rooms/{id}/<command>`) keep answering the plain
   `RoomView`. Update `AGENTS.md` "SSE" ("A live HTTP stream is a route of its own" goes; one route per live resource,
   an offline resource sends its snapshot and closes), `docs/for-developers/sse.md`, `docs/for-client/api/sse.md`,
   and the OpenAPI marks (`.Sse()`) of both routes.
4. **The match stream is fed by events** (F-124, API-5): `MatchRoutes` no longer sends `GetMatchReport` on every hub
   tick. After the snapshot, it forwards the room's events (rounds started, scores, round completed, people joining
   and leaving, settings changes) as they happen, as the room stream does (`RoomLiveFeeds`). Also remove the N+1 in
   `EfRoundRepository.ListAsync` (one query for the round scores of all rounds of a match).
5. **Named values** (F-082): `MatchRoutes.cs` sends `mods` as the same named-value array the other views use
   (`FlagsArrayConverterFactory`), not `Mods.ToString()`; check the room and score views for the same.

## Rules for the implementer

Same as every phase: read `AGENTS.md` and `docs/for-developers/sse.md` first; codegraph and Rider MCP; build only
(`dotnet build Basil.slnx -c Release --nologo -v q`), no tests, no commit, no `git add`; no
`.ConfigureAwait(false)`; route descriptions follow `AGENTS.md` rule 5. Report to `/tmp/claude-1000/w21-report.md`.
