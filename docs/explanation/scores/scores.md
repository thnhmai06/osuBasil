# Scores

Audience: Developers

This page explains how a play becomes a stored score: what the server checks before it accepts a submission, what it
records, how pp work, and how the leaderboards and replays are served.

## Why

A score is the one record of a play that leaves the game client, so the server has to be sure it came from the client
the player signed in with, for the map they claim, and that the same play is not counted twice. At the same time, Basil
is a tournament server: it records and shows scores, but the people running a match decide what they mean. That is why
validation is a consistency check and pp are shown but never used to rank anything.

## Submission

The osu! client posts each finished play, encrypted, to the score submission endpoint, with the replay frames as a file.
The host decrypts it into a `Submission`, authenticates the player and asks the Scores module to record it as that
player's `StableSession`. The play must come from an actor holding `Player`; otherwise the answer is `Denied`.

The client's anticheat flags are reported first (see [Anticheat](../anticheat/anticheat.md)), so a play that is refused
below still reports them.

### Checks

A submission is checked against what the player signed in with and the map the server knows. The first check that fails
refuses the play with one reason.

| Reason | The check that failed |
| --- | --- |
| `UnknownBeatmap` | The server holds no beatmap with that hash, and the player's room is not waiting for a score on it |
| `VersionMismatch` | The client's build date differs from the one it signed in with |
| `ClientHashMismatch` | The client's fingerprint differs from the one it signed in with |
| `UninstallerHashMismatch` | The uninstall id differs from the login's |
| `DiskSignatureHashMismatch` | The disk signature differs from the login's |
| `SubmissionHashMismatch` | The MD5 the client computed for the play differs from the one the server derives |
| `BeatmapHashMismatch` | The beatmap hash inside the submission differs from the beatmap checksum |
| `Duplicate` | The same play, by checksum, is already stored |

These checks say that the submission is consistent with the client session, not that the client is honest. The MD5 the
server derives follows the osu! client's own formula and must not be changed.

A map the server does not hold is accepted only when the player is in a room whose running round still waits for that
player's score on that beatmap hash; the score is then recorded against the unknown hash.

### Recording

An accepted play is stored together with the checksum the client sent, whether the player passed or failed. Storing a
duplicate fails on the checksum and answers `Duplicate`. The player's statistics for that game mode change in the same
step: the play count goes up by one, the total score grows by the play's score, and the ranked score grows by the play's
score only when the play was passed. A passed score counts toward ranked score whatever status the beatmapset has. Total
score, ranked score and play count are what the server keeps per player and mode; the accuracy and pp shown for a
player are fixed values, not calculated ones.

The replay is kept only for a passed play whose replay is at least 24 bytes long. The server writes it as an `.osr` file
named after the score, the player, the map, the date and the mode, with the header made from the stored score and the
frames copied from the client. A play without a replay still has its score.

After the score is stored the server publishes `ScoreSubmitted`, which the multiplayer module uses to settle rounds. A
score knows nothing about rounds: the round refers to the score, never the other way round.

The client is answered with the beatmap and overall charts for a passed play, comparing the new standing with the
player's previous best on that map. A failed play or a refused submission gets the client's standard refusal text.

## Performance points

pp are display-only. A score carries its pp, but the pp never decide a ranking, a leaderboard order, a player's standing
or a match result.

For a passed play on a known beatmap, the server asks the Rulesets module for pp and waits up to `beatmaps.scoreWait`
(5 s by default) while it records the score. If the answer arrives, the score is stored with it. If not, the score is
stored without pp and the pp are written when they arrive, within `beatmaps.performanceTimeout` (30 s). A failed play
never has pp, and neither does a play on a beatmap the server does not hold; those stay `null`. `null` means "not
calculated yet", and a late answer fills it in. Waiting happens only inside the submission, never in a notification
handler.

At startup the server looks for passed scores without pp and, if there are any, calculates them in the background. A
Developer can also start a recalculation for the scores that lack pp or for all of them; only one runs at a time, and a
second request is answered busy. A score whose beatmap the server does not hold keeps the pp it has.

## Leaderboards

A beatmap has a leaderboard only when its beatmapset is `Ranked`, `Approved` or `Loved` (see
[Beatmap ingestion](../beatmaps/beatmap-ingestion.md)); for any other status the board is empty. The board lists up to
50 players, one passed score per player, the highest score first, earlier plays winning a tie. A failed play is stored
but never shown on a board. It is asked for in a game mode
and in one of five views:

| View | Lists |
| --- | --- |
| `Local` and `Top` | Every player |
| `Mods` | Scores set with exactly the mods the asking client sent |
| `Friends` | The asking player and their friends |
| `Country` | Players from the asking player's country |

The answer also carries the asking player's own best score and its place on the board, one past the last listed place
when it is not among the listed scores.

## Replays

The osu! client downloads the frames of a replay from the replay endpoint. The HTTP API serves the whole `.osr` file of a
score, and answers that the score has no replay when none was kept.

## Invariants

- A score is accepted only when it matches the client session and the beatmap it names.
- The same play is never stored twice.
- A play fills the player's statistics in the same step as its score is stored.
- pp are display-only and `null` until they are calculated.
- A refusal is the outcome `Denied` or `Rejected` with one reason; the answer does not say which checks passed.
- A score never refers to a round; the round refers to its scores.

## Related code

- [`Submission.cs`](../../../src/Basil.Domain/Scores/Submission.cs): the checks, the refusal reasons and when a replay is kept
- [`ScoreSubmitter.cs`](../../../src/Basil.Application.Scores/Objects/ScoreSubmitter.cs): the submission flow
- [`ScoreRecorder.cs`](../../../src/Basil.Application.Scores/Logic/ScoreRecorder.cs): storing a score, statistics and replay
- [`ScorePerformanceRequests.cs`](../../../src/Basil.Application.Scores/Objects/ScorePerformanceRequests.cs): asking for pp and waiting
- [`ScoreQueries.cs`](../../../src/Basil.Application.Scores/Logic/ScoreQueries.cs): leaderboard and score search
- [`ScorePerformanceBackfill.cs`](../../../src/Basil.Infrastructure.Scores/Workers/ScorePerformanceBackfill.cs): the startup pp pass
- [`ScorePerformanceRecalculator.cs`](../../../src/Basil.Infrastructure.Scores/Services/ScorePerformanceRecalculator.cs): bulk recalculation
- [`FileReplayStorage.cs`](../../../src/Basil.Infrastructure.Scores/Storage/FileReplayStorage.cs): replay files and their names
- [`ReplayFile.cs`](../../../src/Basil.Infrastructure.Scores/Storage/ReplayFile.cs): the `.osr` layout
- [`OsuWebRoutes.cs`](../../../src/Basil.Host.Stable/Web/OsuWebRoutes.cs): the osu! endpoints for submission, replays and boards
- [`ScoreRoutes.cs`](../../../src/Basil.Host.Rest/Routes/ScoreRoutes.cs): the API routes for scores
