# Load testing

How Basil is measured, and the ledger of every tuning attempt. Nothing is tuned by guess: each change is measured the same
way before and after, kept only when it beats the run-to-run variance, and reverted otherwise. Reverted attempts stay in
the ledger so nobody tries them again without a new reason.

## The harness

`Basil.Tests.LoadTests` (backed by `Basil.Tests.Shared.Clients`, `Basil.Tests.Shared.Workload` and
`Basil.Tests.Shared.Environment`) drives a running server through nginx with NBomber the way real clients do:

* **Tournament rooms (`match_room`)**: 2–8 players (`1v1`, `2v2`, `4v4`), one referee (half over IRC `!mp`, half over REST),
  0–2 osu!tourney clusters (manager plus one child client per slot), in-game spectators, and SSE overlay viewers on
  `/v1/matches/{id}` and `/v1/rooms/{id}/live` (to become `/v1/rooms/{id}`, decision 7 of the user stories);
* **Outside rooms**: solo players (`free_player` — `getscores`, play, encrypted score submission with replay, `getreplay`,
  chat), casual rooms (`casual_room`), standalone spectators (`spectator`), tourney observers (`tourney_cluster`), overlay
  viewers (`overlay_viewer`), IRC users (`irc_chatter`), background activities (`background`), login/logout churn (`churn`),
  and deliberate rule refusals (`edge_cases`).

It classifies every request into `ok`, `refused`, `throttled` (429), `shed` (503) or `error` (only `error` counts against
the SLO), records per-channel latency (`poll`, `submit`, `getscores`, `login`, `rest`, `irc`, `sse`, `download`, `upload`),
streams Basil's `/v1/diagnostics` SSE feed into NBomber custom gauges and `diagnostics.jsonl`, and writes HTML, CSV, Markdown,
text and `run-meta.json` reports under `reports/<test>-<timestamp>/`.

### Seeding accounts and world data

Seed once against the running stack through the public REST API (raises `rest.mutations` and `admission.requests` temporarily, creates player,
referee, tourney and developer accounts, restores both limits, and writes `accounts.csv` and `world-data.json`):

```bash
BASIL_OWNER_PASSWORD=<password> dotnet run --project Basil.Tests.LoadTests -c Release -- \
  seed --connect 172.29.0.5 --port 8443 --domain basil.local \
  --owner-user admin \
  --accounts accounts.csv --world world-data.json
```

The owner password is read from the `BASIL_OWNER_PASSWORD` environment variable only (a flag would show in `ps` and the shell
history). When an account already exists from an earlier seed, the seeder signs in once with one account of each role and
stops with a clear message if the password in the new `accounts.csv` is wrong (seed again with the same `--seed`, or reset
the database).

`accounts.csv`, `world-data.json`, database dumps and `reports/` hold credentials or generated outputs: keep them out of git.

### nginx limits and server-side SLO log

nginx limits requests and connections per address (`docker/nginx/nginx.conf`), and a load generator comes from one address,
so the default limits would answer it with 429. `docker/loadtests/nginx-load.conf` raises the per-address limits, listens on
8443 (HTTPS) and 6697 (IRC TLS), and writes a space-separated `load` access log (time, host, method, URI, status, whether `osu-token`
was sent to tell a poll from a login, request length, bytes sent, `$request_time`, `$upstream_response_time`) for
server-side SLO reporting.

### Running it

Run a single test locally:

```bash
dotnet run --project Basil.Tests.LoadTests -c Release -- \
  smoke --connect 172.29.0.5 --port 8443 --irc-port 6697 --domain basil.local \
  --accounts accounts.csv --world world-data.json --seed 20261125
```

Available test commands: `seed`, `smoke`, `pilot`, `load`, `stress`, `spike`, `soak`, `capacity`, `scalability`, `control`.
Exit codes: `0` the SLO held, `3` the run was sound and the SLO broke (a failed threshold, the 95th percentile of server CPU above 80 % while a step holds its load, or a failed
server-side check of the smoke run), `1` the run itself broke (bad options, the login lockout guard tripped, the server
restarted, a crash). Capacity, pilot, stress and scalability are meant to break the SLO, so the runner reports `3` as a
successful run for them. `run-meta.json` carries the verdict, the step schedule (`plan.steps`: index, target N, start and end
offset in seconds from the end of the warm-up, for splitting the NBomber timeline and `diagnostics.jsonl` per step), the users
online the server measured beside the target N, and, for smoke, the server-side checks (matches have finished rounds, each
score is stored once, no room or session is left over). `plan <test> [options]` prints the planned duration in seconds.

On the Docker bench (`docker/loadtests/compose.yaml`, everything on one machine) one script builds HEAD, resets state,
runs the generator and the control probe in containers and gathers every report and infrastructure log into
`reports/<test>-<timestamp>/`:

```bash
./docker/loadtests/run-docker.sh build
./docker/loadtests/run-docker.sh reset
./docker/loadtests/run-docker.sh run smoke
./docker/loadtests/run-docker.sh run load --n 200 --seed 20261125
./docker/loadtests/run-docker.sh scalability --step-delta 50 --steps 6
```

Before every run the script restores the baseline database and clears `Replays/`, `Screenshots/`, uploaded `Avatars/`,
`Cache/`, `Logs/` and the nginx load log with a throwaway root container; it stops if anything is left. The control probe
lasts as long as the test plans to, plus three minutes. The bench runs from the folder `~/basil-load` (server data, cache,
logs and nginx log); its layout, CPU pinning and limits are in
[`W15-load-test.md`](../implementation/W15-load-test.md). `docker/loadtests/run.sh` and `k3s/`
run the earlier three-node k3s bench.

## Pass criteria

The capacity target and what a run must meet are in [`docs/user-stories.md`, "Capacity and limits"](../../docs/user-stories.md#capacity-and-limits):
2 000 sessions on a machine the size of `mocha`; up to that, no request refused for load (0 % 503 on every channel),
p95 poll 200 ms, getscores 500 ms, submission 1 000 ms; above it, refusals spread evenly with no crash and no lost data.

The harness still judges the thresholds below; they must be brought in line with the stories (a ceiling on the 503 rate
per channel, F-126) before the next measured run.

| Channel | Threshold in the harness today |
|---|---|
| osu! poll (`poll`) | p95 <= 200 ms, p99 <= 500 ms |
| score submission (`submit`) | p95 <= 1 s |
| getscores (`getscores`) | p95 <= 500 ms |
| REST read (`rest`) | p95 <= 300 ms |
| login (`login`) | p95 <= 2 s |
| real errors (`error`) | < 0.5 % |
| server | CPU p95 <= 80 % while a step holds its load, no OOM, no restart |

`/d/` downloads (`download`) and uploads (`upload`) are reported separately and are not judged against latency targets.

## Ledger

One row per attempt, kept or reverted. Baseline and result are the medians of three runs, as
`osu p95 ms / irc p95 ms / api p95 ms / server CPU % avg / memory MiB max / failed`.

| # | Idea | Baseline | Result | Verdict | Why |
|---|---|---|---|---|---|
| 0 | Baseline (image `e91917168`, 4 cores, 2026-11-25) | 1.98 / 1.63 / 2.87 / 12.2 / 195 / 0 | - | - | Spread over the three runs: osu p95 1.98–1.99, irc 1.59–1.69, api 2.83–2.90, CPU 11.8–13.1 %. One run shed 8 sign-ins while the ramp held the CPU near 0.9: sign-in cost (bcrypt, presence to everyone) is the first candidate. |
| 1 | W14: every layer does only its own job (image `26b078a10` against `4dc697312`, 4 cores, 2026-11-26) | 1.99 / 1.62 / 2.85 / 12.4 / 152 / 0 | 1.98 / 1.66 / 2.68 / 12.4 / 157 / 0 | Kept | A placement change, not a tuning: every figure is within the run-to-run spread (osu p95 1.94–2.03, irc 1.62–1.74, api 2.66–3.01, CPU 11.7–12.9 %). The harness has no multiplayer or spectating, so the score and frame relay that W14 moved are not measured here. |
| 2 | W15 campaign on the Docker bench (`develop`, 4 threads for Basil on 2 cores, 2026-11-26 to 27) | - | Ceiling 1 200 sessions (375 / 600 / 1 200 on 1 / 2 / 4 threads); at 1 000: server-side targets met while holding, getscores 503 at 4.0–7.6 %; soak 6 h at 700: submit p95 182 → 2 135 ms, 503 submit 67.3 %, getscores 89.3 % | Reference | The starting point for F-124, F-126, F-127. Results and hypotheses: the campaign archive (`.load/`), findings F-124 to F-129. |

## Known limits

**Sign-in cost.** A sign-in checks the password with bcrypt (cost 11 today, about 145 ms of CPU) and sends the new
player everyone's presence. A wave of sign-ins saturates the CPU (spike ramp: 98 %, 30–38 % of requests shed). The
owner decided (2026-12-01): bcrypt cost 10, successful checks remembered in memory until the password changes, online
guessing left to the Gateway (F-127). The ramp of the harness is still derived from `N * 0.145 / (cores * 0.5)`; revise
it once the change is measured.

**Live match stream.** The match report stream re-reads the whole report every second (F-124), the strongest candidate
for the soak slowdown.
