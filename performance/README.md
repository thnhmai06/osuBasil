# Load test results, commit d83212dc4

NBomber on one machine (i7-11370H, 4 cores / 8 threads, 15 GiB, turbo off) running the server and the load generator in Docker. N = 1000 target sessions. The two CPUs of `scalability-2cpu` are two threads of one core.

| Run | Target sessions | Failed thresholds | Errors | Shed |
| --- | --- | --- | --- | --- |
| smoke | 33 | 0 | 0 | 0 |
| load-500 | 500 | 0 | 8 | 1,427 |
| load-1000 | 1000 | 0 | 15 | 1,502 |
| load-2000 | 2000 | 4 | 35 | 22,060 |
| stress | 1000 to 2000, then 500 | not enforced | 1,273 | 49,259 |
| spike | 1000, then 250 | not enforced | 6 | 471 |
| capacity (4 CPUs) | 250 to 2000 | 8 | 4 | 50,205 |
| scalability-1cpu | 250 to 2000 | 20 | 1,339 | 1,301,138 |
| scalability-2cpu | 250 to 2000 | 17 | 202 | 624,143 |
| soak (6 h) | 700 | 17 | 19 | 315,306 |

Each folder holds the NBomber report, `run-meta.json` and `server-summary.json`. Raw server and nginx logs are not included.
