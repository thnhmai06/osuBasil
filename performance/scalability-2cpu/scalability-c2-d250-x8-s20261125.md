> test info



test suite: `nbomber_default_test_suite_name`

test name: `nbomber_default_test_name`

session id: `2026-12-08_01-32-26_b95841ef`

> scenario stats



scenario: `match_room`

  - duration: `00:45:33`

load simulations:

  - `ramping_constant`, copies: `11`, during: `00:00:37`

  - `keep_constant`, copies: `11`, during: `00:05:00`

  - `ramping_constant`, copies: `21`, during: `00:00:37`

  - `keep_constant`, copies: `21`, during: `00:05:00`

  - `ramping_constant`, copies: `32`, during: `00:00:37`

  - `keep_constant`, copies: `32`, during: `00:05:00`

  - `ramping_constant`, copies: `43`, during: `00:00:37`

  - `keep_constant`, copies: `43`, during: `00:05:00`

  - `ramping_constant`, copies: `54`, during: `00:00:37`

  - `keep_constant`, copies: `54`, during: `00:05:00`

  - `ramping_constant`, copies: `64`, during: `00:00:37`

  - `keep_constant`, copies: `64`, during: `00:05:00`

  - `ramping_constant`, copies: `75`, during: `00:00:37`

  - `keep_constant`, copies: `75`, during: `00:05:00`

  - `ramping_constant`, copies: `86`, during: `00:00:37`

  - `keep_constant`, copies: `86`, during: `00:05:00`

  - `ramping_constant`, copies: `0`, during: `00:00:37`

|scenario and steps|ok stats|
|---|---|
|scenario name|`match_room`|
|requests|total = `1322206`, ok = `1322175`, fail = `31`|
|RPS (req/sec)|total = `483.79`/s, ok = `483.78`/s, fail = `0.01`/s|
|latency (ms)|min = `0.07`, mean = `20.22`, max = `4268.4`, StdDev = `57.8`|
|latency percentile (ms)|p50 = `2.25`, p75 = `11.7`, p95 = `140.93`, p99 = `252.41`|
|||
|step name|`irc`|
|requests|total = `5481`, ok = `5457`, fail = `24`|
|RPS (req/sec)|total = `2.01`/s, ok = `2`/s, fail = `0.01`/s|
|latency (ms)|min = `0.16`, mean = `69.07`, max = `4268.4`, StdDev = `194.27`|
|latency percentile (ms)|p50 = `15.81`, p75 = `54.05`, p95 = `312.83`, p99 = `911.36`|
|||
|step name|`login`|
|requests|total = `941`, ok = `941`, fail = `0`|
|RPS (req/sec)|total = `0.34`/s, ok = `0.34`/s, fail = `0`/s|
|latency (ms)|min = `4.34`, mean = `304.71`, max = `1179.24`, StdDev = `244.44`|
|latency percentile (ms)|p50 = `247.42`, p75 = `479.23`, p95 = `778.75`, p99 = `950.27`|
|||
|step name|`poll`|
|requests|total = `1042234`, ok = `1042234`, fail = `0`|
|RPS (req/sec)|total = `381.35`/s, ok = `381.35`/s, fail = `0`/s|
|latency (ms)|min = `0.08`, mean = `22.38`, max = `644.18`, StdDev = `54.51`|
|latency percentile (ms)|p50 = `3.57`, p75 = `14.02`, p95 = `200.45`, p99 = `251.9`|
|||
|step name|`room`|
|requests|total = `408`, ok = `408`, fail = `0`|
|RPS (req/sec)|total = `0.15`/s, ok = `0.15`/s, fail = `0`/s|
|latency (ms)|min = `3.95`, mean = `504.89`, max = `3385.78`, StdDev = `777.97`|
|latency percentile (ms)|p50 = `99.45`, p75 = `1034.75`, p95 = `2238.46`, p99 = `3354.62`|
|||
|step name|`sse`|
|requests|total = `172`, ok = `172`, fail = `0`|
|RPS (req/sec)|total = `0.06`/s, ok = `0.06`/s, fail = `0`/s|
|latency (ms)|min = `0.48`, mean = `118.25`, max = `1620.81`, StdDev = `205.77`|
|latency percentile (ms)|p50 = `27.33`, p75 = `142.34`, p95 = `449.54`, p99 = `785.92`|
|||
|step name|`rest`|
|requests|total = `5142`, ok = `5135`, fail = `7`|
|RPS (req/sec)|total = `1.88`/s, ok = `1.88`/s, fail = `0.003`/s|
|latency (ms)|min = `0.25`, mean = `18.36`, max = `1077.91`, StdDev = `46.96`|
|latency percentile (ms)|p50 = `6`, p75 = `16.78`, p95 = `68.67`, p99 = `208.77`|
|||
|step name|`poll.limited`|
|requests|total = `241516`, ok = `241516`, fail = `0`|
|RPS (req/sec)|total = `88.37`/s, ok = `88.37`/s, fail = `0`/s|
|latency (ms)|min = `0.07`, mean = `2.62`, max = `258.48`, StdDev = `8.48`|
|latency percentile (ms)|p50 = `0.53`, p75 = `1.13`, p95 = `12.14`, p99 = `38.21`|
|||
|step name|`submit.limited`|
|requests|total = `13015`, ok = `13015`, fail = `0`|
|RPS (req/sec)|total = `4.76`/s, ok = `4.76`/s, fail = `0`/s|
|latency (ms)|min = `0.15`, mean = `10.15`, max = `230.93`, StdDev = `17.06`|
|latency percentile (ms)|p50 = `4.86`, p75 = `13.08`, p95 = `36.99`, p99 = `69.31`|
|||
|step name|`submit`|
|requests|total = `11232`, ok = `11232`, fail = `0`|
|RPS (req/sec)|total = `4.11`/s, ok = `4.11`/s, fail = `0`/s|
|latency (ms)|min = `8.01`, mean = `147.35`, max = `2397.24`, StdDev = `169.12`|
|latency percentile (ms)|p50 = `88.58`, p75 = `197.76`, p95 = `461.06`, p99 = `800.25`|
|||
|step name|`sse.limited`|
|requests|total = `10`, ok = `10`, fail = `0`|
|RPS (req/sec)|total = `0.004`/s, ok = `0.004`/s, fail = `0`/s|
|latency (ms)|min = `2.71`, mean = `7.48`, max = `18.15`, StdDev = `4.26`|
|latency percentile (ms)|p50 = `5.01`, p75 = `9.72`, p95 = `18.16`, p99 = `18.16`|
|||
|step name|`login.limited`|
|requests|total = `228`, ok = `228`, fail = `0`|
|RPS (req/sec)|total = `0.08`/s, ok = `0.08`/s, fail = `0`/s|
|latency (ms)|min = `0.1`, mean = `5.58`, max = `44.17`, StdDev = `7.49`|
|latency percentile (ms)|p50 = `1.65`, p75 = `8.36`, p95 = `19.57`, p99 = `34.49`|
|||
|step name|`irc.limited`|
|requests|total = `899`, ok = `899`, fail = `0`|
|RPS (req/sec)|total = `0.33`/s, ok = `0.33`/s, fail = `0`/s|
|latency (ms)|min = `0.07`, mean = `4.25`, max = `125.09`, StdDev = `10.88`|
|latency percentile (ms)|p50 = `0.36`, p75 = `2.48`, p95 = `22.88`, p99 = `46.34`|
|||
|step name|`rest.limited`|
|requests|total = `928`, ok = `928`, fail = `0`|
|RPS (req/sec)|total = `0.34`/s, ok = `0.34`/s, fail = `0`/s|
|latency (ms)|min = `0.15`, mean = `3.79`, max = `74.56`, StdDev = `8.69`|
|latency percentile (ms)|p50 = `0.47`, p75 = `2.29`, p95 = `18.96`, p99 = `46.3`|


|scenario and steps|failures stats|
|---|---|
|scenario name|`match_room`|
|requests|total = `1322206`, ok = `1322175`, fail = `31`|
|RPS (req/sec)|total = `483.79`/s, ok = `483.78`/s, fail = `0.01`/s|
|latency (ms)|min = `0.2`, mean = `9203.22`, max = `15019.18`, StdDev = `7298.76`|
|latency percentile (ms)|p50 = `15007.74`, p75 = `15007.74`, p95 = `15007.74`, p99 = `15024.13`|
|||
|step name|`irc`|
|requests|total = `5481`, ok = `5457`, fail = `24`|
|RPS (req/sec)|total = `2.01`/s, ok = `2`/s, fail = `0.01`/s|
|latency (ms)|min = `0.2`, mean = `11880.84`, max = `15019.18`, StdDev = `6087.04`|
|latency percentile (ms)|p50 = `15007.74`, p75 = `15007.74`, p95 = `15007.74`, p99 = `15024.13`|
|||
|step name|`rest`|
|requests|total = `5142`, ok = `5135`, fail = `7`|
|RPS (req/sec)|total = `1.88`/s, ok = `1.88`/s, fail = `0.003`/s|
|latency (ms)|min = `3.54`, mean = `22.81`, max = `108.91`, StdDev = `35.69`|
|latency percentile (ms)|p50 = `7.51`, p75 = `7.88`, p95 = `108.93`, p99 = `108.93`|


> status codes for scenario: `match_room`



|status code|count|message|
|---|---|---|
|ok:001|56||
|ok:200|1048123||
|ok:201|187||
|ok:join|47||
|ok:match_join|408||
|ok:mp_make|51||
|ok:mp_map|2677||
|ok:mp_mods|44||
|ok:mp_set|47||
|ok:mp_start|2535||
|ok:sse|172||
|ok:submitted|11232||
|shed:503|255697||
|shed:irc_busy|899||
|error:irc_timeout|19|irc_timeout|
|error:mp_make_parse|5|mp_make_parse|
|error:room_id_missing|7|room_id_missing|


> scenario stats



scenario: `free_player`

  - duration: `00:45:33`

load simulations:

  - `ramping_constant`, copies: `50`, during: `00:00:37`

  - `keep_constant`, copies: `50`, during: `00:05:00`

  - `ramping_constant`, copies: `100`, during: `00:00:37`

  - `keep_constant`, copies: `100`, during: `00:05:00`

  - `ramping_constant`, copies: `150`, during: `00:00:37`

  - `keep_constant`, copies: `150`, during: `00:05:00`

  - `ramping_constant`, copies: `200`, during: `00:00:37`

  - `keep_constant`, copies: `200`, during: `00:05:00`

  - `ramping_constant`, copies: `250`, during: `00:00:37`

  - `keep_constant`, copies: `250`, during: `00:05:00`

  - `ramping_constant`, copies: `300`, during: `00:00:37`

  - `keep_constant`, copies: `300`, during: `00:05:00`

  - `ramping_constant`, copies: `350`, during: `00:00:37`

  - `keep_constant`, copies: `350`, during: `00:05:00`

  - `ramping_constant`, copies: `400`, during: `00:00:37`

  - `keep_constant`, copies: `400`, during: `00:05:00`

  - `ramping_constant`, copies: `0`, during: `00:00:37`

|scenario and steps|ok stats|
|---|---|
|scenario name|`free_player`|
|requests|total = `839514`, ok = `839514`, fail = `0`|
|RPS (req/sec)|total = `307.18`/s, ok = `307.18`/s, fail = `0`/s|
|latency (ms)|min = `0.08`, mean = `29.81`, max = `3491.38`, StdDev = `79.52`|
|latency percentile (ms)|p50 = `4.4`, p75 = `16.93`, p95 = `210.05`, p99 = `314.62`|
|data transfer (KB)|min = `2`, mean = `0.081`, max = `2`, throughput = `25.013` KB/s, total = `66.758` MB|
|||
|step name|`getscores`|
|requests|total = `47519`, ok = `47519`, fail = `0`|
|RPS (req/sec)|total = `17.39`/s, ok = `17.39`/s, fail = `0`/s|
|latency (ms)|min = `2.98`, mean = `47.11`, max = `2992.68`, StdDev = `116.85`|
|latency percentile (ms)|p50 = `14.92`, p75 = `37.22`, p95 = `194.94`, p99 = `519.42`|
|||
|step name|`poll`|
|requests|total = `509705`, ok = `509705`, fail = `0`|
|RPS (req/sec)|total = `186.5`/s, ok = `186.5`/s, fail = `0`/s|
|latency (ms)|min = `0.1`, mean = `30.15`, max = `700.09`, StdDev = `64.97`|
|latency percentile (ms)|p50 = `5.03`, p75 = `17.28`, p95 = `214.14`, p99 = `254.08`|
|||
|step name|`getscores.limited`|
|requests|total = `49704`, ok = `49704`, fail = `0`|
|RPS (req/sec)|total = `18.19`/s, ok = `18.19`/s, fail = `0`/s|
|latency (ms)|min = `0.08`, mean = `9.04`, max = `381.51`, StdDev = `16.73`|
|latency percentile (ms)|p50 = `2.22`, p75 = `11.44`, p95 = `37.28`, p99 = `72.25`|
|||
|step name|`poll.limited`|
|requests|total = `134977`, ok = `134977`, fail = `0`|
|RPS (req/sec)|total = `49.39`/s, ok = `49.39`/s, fail = `0`/s|
|latency (ms)|min = `0.08`, mean = `2.98`, max = `257.23`, StdDev = `9.28`|
|latency percentile (ms)|p50 = `0.63`, p75 = `1.36`, p95 = `13.23`, p99 = `40.86`|
|||
|step name|`submit`|
|requests|total = `24597`, ok = `24597`, fail = `0`|
|RPS (req/sec)|total = `9`/s, ok = `9`/s, fail = `0`/s|
|latency (ms)|min = `7.43`, mean = `140.26`, max = `3491.38`, StdDev = `208.06`|
|latency percentile (ms)|p50 = `51.36`, p75 = `175.62`, p95 = `562.69`, p99 = `929.28`|
|||
|step name|`replay`|
|requests|total = `34180`, ok = `34180`, fail = `0`|
|RPS (req/sec)|total = `12.51`/s, ok = `12.51`/s, fail = `0`/s|
|latency (ms)|min = `0.81`, mean = `79.26`, max = `1761.47`, StdDev = `156.97`|
|latency percentile (ms)|p50 = `21.65`, p75 = `71.17`, p95 = `379.13`, p99 = `790.01`|
|data transfer (KB)|min = `2`, mean = `2`, max = `2`, throughput = `25.013` KB/s, total = `66.758` MB|
|||
|step name|`login`|
|requests|total = `381`, ok = `381`, fail = `0`|
|RPS (req/sec)|total = `0.14`/s, ok = `0.14`/s, fail = `0`/s|
|latency (ms)|min = `15.78`, mean = `228.66`, max = `1176.62`, StdDev = `186.22`|
|latency percentile (ms)|p50 = `157.82`, p75 = `306.43`, p95 = `614.4`, p99 = `881.66`|
|||
|step name|`login.limited`|
|requests|total = `83`, ok = `83`, fail = `0`|
|RPS (req/sec)|total = `0.03`/s, ok = `0.03`/s, fail = `0`/s|
|latency (ms)|min = `0.11`, mean = `1.07`, max = `14.6`, StdDev = `2.22`|
|latency percentile (ms)|p50 = `0.54`, p75 = `0.74`, p95 = `3.12`, p99 = `10.65`|
|||
|step name|`submit.limited`|
|requests|total = `23976`, ok = `23976`, fail = `0`|
|RPS (req/sec)|total = `8.77`/s, ok = `8.77`/s, fail = `0`/s|
|latency (ms)|min = `0.16`, mean = `11.7`, max = `463.98`, StdDev = `22.09`|
|latency percentile (ms)|p50 = `4.47`, p75 = `15.47`, p95 = `43.07`, p99 = `78.91`|
|||
|step name|`replay.limited`|
|requests|total = `14392`, ok = `14392`, fail = `0`|
|RPS (req/sec)|total = `5.27`/s, ok = `5.27`/s, fail = `0`/s|
|latency (ms)|min = `0.09`, mean = `2.74`, max = `223.42`, StdDev = `8.01`|
|latency percentile (ms)|p50 = `0.32`, p75 = `1.7`, p95 = `13.64`, p99 = `37.34`|


> status codes for scenario: `free_player`



|status code|count|message|
|---|---|---|
|ok:200|591785||
|ok:submitted|24597||
|shed:503|223132||


> scenario stats



scenario: `casual_room`

  - duration: `00:45:33`

load simulations:

  - `ramping_constant`, copies: `10`, during: `00:00:37`

  - `keep_constant`, copies: `10`, during: `00:05:00`

  - `ramping_constant`, copies: `20`, during: `00:00:37`

  - `keep_constant`, copies: `20`, during: `00:05:00`

  - `ramping_constant`, copies: `30`, during: `00:00:37`

  - `keep_constant`, copies: `30`, during: `00:05:00`

  - `ramping_constant`, copies: `40`, during: `00:00:37`

  - `keep_constant`, copies: `40`, during: `00:05:00`

  - `ramping_constant`, copies: `50`, during: `00:00:37`

  - `keep_constant`, copies: `50`, during: `00:05:00`

  - `ramping_constant`, copies: `60`, during: `00:00:37`

  - `keep_constant`, copies: `60`, during: `00:05:00`

  - `ramping_constant`, copies: `70`, during: `00:00:37`

  - `keep_constant`, copies: `70`, during: `00:05:00`

  - `ramping_constant`, copies: `80`, during: `00:00:37`

  - `keep_constant`, copies: `80`, during: `00:05:00`

  - `ramping_constant`, copies: `0`, during: `00:00:37`

|scenario and steps|ok stats|
|---|---|
|scenario name|`casual_room`|
|requests|total = `225363`, ok = `225363`, fail = `0`|
|RPS (req/sec)|total = `82.46`/s, ok = `82.46`/s, fail = `0`/s|
|latency (ms)|min = `0.09`, mean = `21.13`, max = `3373.13`, StdDev = `56.52`|
|latency percentile (ms)|p50 = `2.81`, p75 = `13.09`, p95 = `155.65`, p99 = `252.8`|
|||
|step name|`login`|
|requests|total = `156`, ok = `156`, fail = `0`|
|RPS (req/sec)|total = `0.06`/s, ok = `0.06`/s, fail = `0`/s|
|latency (ms)|min = `16.38`, mean = `216.46`, max = `1157.36`, StdDev = `183.39`|
|latency percentile (ms)|p50 = `143.23`, p75 = `275.45`, p95 = `519.17`, p99 = `823.29`|
|||
|step name|`poll`|
|requests|total = `177857`, ok = `177857`, fail = `0`|
|RPS (req/sec)|total = `65.08`/s, ok = `65.08`/s, fail = `0`/s|
|latency (ms)|min = `0.09`, mean = `24.19`, max = `584.8`, StdDev = `55.88`|
|latency percentile (ms)|p50 = `4.62`, p75 = `16.09`, p95 = `202.88`, p99 = `254.08`|
|||
|step name|`room`|
|requests|total = `78`, ok = `78`, fail = `0`|
|RPS (req/sec)|total = `0.03`/s, ok = `0.03`/s, fail = `0`/s|
|latency (ms)|min = `0.33`, mean = `312.23`, max = `3373.13`, StdDev = `687.67`|
|latency percentile (ms)|p50 = `5.7`, p75 = `69.89`, p95 = `2236.41`, p99 = `2351.1`|
|||
|step name|`poll.limited`|
|requests|total = `44052`, ok = `44052`, fail = `0`|
|RPS (req/sec)|total = `16.12`/s, ok = `16.12`/s, fail = `0`/s|
|latency (ms)|min = `0.09`, mean = `2.95`, max = `190.43`, StdDev = `9.28`|
|latency percentile (ms)|p50 = `0.63`, p75 = `1.31`, p95 = `12.89`, p99 = `42.3`|
|||
|step name|`login.limited`|
|requests|total = `18`, ok = `18`, fail = `0`|
|RPS (req/sec)|total = `0.01`/s, ok = `0.01`/s, fail = `0`/s|
|latency (ms)|min = `0.27`, mean = `5.96`, max = `94.52`, StdDev = `21.48`|
|latency percentile (ms)|p50 = `0.65`, p75 = `0.85`, p95 = `2.5`, p99 = `94.53`|
|||
|step name|`submit`|
|requests|total = `1449`, ok = `1449`, fail = `0`|
|RPS (req/sec)|total = `0.53`/s, ok = `0.53`/s, fail = `0`/s|
|latency (ms)|min = `8.08`, mean = `176.08`, max = `1325.7`, StdDev = `193.68`|
|latency percentile (ms)|p50 = `113.98`, p75 = `239.87`, p95 = `555.52`, p99 = `937.47`|
|||
|step name|`submit.limited`|
|requests|total = `1753`, ok = `1753`, fail = `0`|
|RPS (req/sec)|total = `0.64`/s, ok = `0.64`/s, fail = `0`/s|
|latency (ms)|min = `0.18`, mean = `9.25`, max = `216.28`, StdDev = `17.63`|
|latency percentile (ms)|p50 = `2.88`, p75 = `12.04`, p95 = `35.42`, p99 = `59.97`|


> status codes for scenario: `casual_room`



|status code|count|message|
|---|---|---|
|ok:200|178013||
|ok:match_join|78||
|ok:submitted|1449||
|shed:503|45823||


> scenario stats



scenario: `spectator`

  - duration: `00:45:33`

load simulations:

  - `ramping_constant`, copies: `15`, during: `00:00:37`

  - `keep_constant`, copies: `15`, during: `00:05:00`

  - `ramping_constant`, copies: `30`, during: `00:00:37`

  - `keep_constant`, copies: `30`, during: `00:05:00`

  - `ramping_constant`, copies: `45`, during: `00:00:37`

  - `keep_constant`, copies: `45`, during: `00:05:00`

  - `ramping_constant`, copies: `60`, during: `00:00:37`

  - `keep_constant`, copies: `60`, during: `00:05:00`

  - `ramping_constant`, copies: `75`, during: `00:00:37`

  - `keep_constant`, copies: `75`, during: `00:05:00`

  - `ramping_constant`, copies: `90`, during: `00:00:37`

  - `keep_constant`, copies: `90`, during: `00:05:00`

  - `ramping_constant`, copies: `105`, during: `00:00:37`

  - `keep_constant`, copies: `105`, during: `00:05:00`

  - `ramping_constant`, copies: `120`, during: `00:00:37`

  - `keep_constant`, copies: `120`, during: `00:05:00`

  - `ramping_constant`, copies: `0`, during: `00:00:37`

|scenario and steps|ok stats|
|---|---|
|scenario name|`spectator`|
|requests|total = `192623`, ok = `192623`, fail = `0`|
|RPS (req/sec)|total = `70.48`/s, ok = `70.48`/s, fail = `0`/s|
|latency (ms)|min = `0.1`, mean = `25.09`, max = `803.24`, StdDev = `60.81`|
|latency percentile (ms)|p50 = `2.97`, p75 = `13.65`, p95 = `214.91`, p99 = `256`|
|||
|step name|`poll`|
|requests|total = `153602`, ok = `153602`, fail = `0`|
|RPS (req/sec)|total = `56.2`/s, ok = `56.2`/s, fail = `0`/s|
|latency (ms)|min = `0.11`, mean = `30.5`, max = `803.24`, StdDev = `66.26`|
|latency percentile (ms)|p50 = `4.97`, p75 = `17.55`, p95 = `220.67`, p99 = `261.89`|
|||
|step name|`poll.limited`|
|requests|total = `38881`, ok = `38881`, fail = `0`|
|RPS (req/sec)|total = `14.23`/s, ok = `14.23`/s, fail = `0`/s|
|latency (ms)|min = `0.1`, mean = `3.03`, max = `173.05`, StdDev = `9.28`|
|latency percentile (ms)|p50 = `0.63`, p75 = `1.29`, p95 = `13.46`, p99 = `43.87`|
|||
|step name|`login.limited`|
|requests|total = `26`, ok = `26`, fail = `0`|
|RPS (req/sec)|total = `0.01`/s, ok = `0.01`/s, fail = `0`/s|
|latency (ms)|min = `0.17`, mean = `0.61`, max = `2.52`, StdDev = `0.45`|
|latency percentile (ms)|p50 = `0.59`, p75 = `0.73`, p95 = `1.01`, p99 = `2.52`|
|||
|step name|`login`|
|requests|total = `114`, ok = `114`, fail = `0`|
|RPS (req/sec)|total = `0.04`/s, ok = `0.04`/s, fail = `0`/s|
|latency (ms)|min = `16.35`, mean = `263.16`, max = `754.86`, StdDev = `200.65`|
|latency percentile (ms)|p50 = `171.26`, p75 = `387.33`, p95 = `666.11`, p99 = `736.77`|


> status codes for scenario: `spectator`



|status code|count|message|
|---|---|---|
|ok:200|153716||
|shed:503|38907||


> scenario stats



scenario: `tourney_cluster`

  - duration: `00:45:33`

load simulations:

  - `ramping_constant`, copies: `2`, during: `00:00:37`

  - `keep_constant`, copies: `2`, during: `00:05:00`

  - `ramping_constant`, copies: `5`, during: `00:00:37`

  - `keep_constant`, copies: `5`, during: `00:05:00`

  - `ramping_constant`, copies: `8`, during: `00:00:37`

  - `keep_constant`, copies: `8`, during: `00:05:00`

  - `ramping_constant`, copies: `10`, during: `00:00:37`

  - `keep_constant`, copies: `10`, during: `00:05:00`

  - `ramping_constant`, copies: `12`, during: `00:00:37`

  - `keep_constant`, copies: `12`, during: `00:05:00`

  - `ramping_constant`, copies: `15`, during: `00:00:37`

  - `keep_constant`, copies: `15`, during: `00:05:00`

  - `ramping_constant`, copies: `18`, during: `00:00:37`

  - `keep_constant`, copies: `18`, during: `00:05:00`

  - `ramping_constant`, copies: `20`, during: `00:00:37`

  - `keep_constant`, copies: `20`, during: `00:05:00`

  - `ramping_constant`, copies: `0`, during: `00:00:37`

|scenario and steps|ok stats|
|---|---|
|scenario name|`tourney_cluster`|
|requests|total = `101217`, ok = `101217`, fail = `0`|
|RPS (req/sec)|total = `37.04`/s, ok = `37.04`/s, fail = `0`/s|
|latency (ms)|min = `0.08`, mean = `6.44`, max = `1117.38`, StdDev = `15.97`|
|latency percentile (ms)|p50 = `1.08`, p75 = `6.79`, p95 = `27.31`, p99 = `61.95`|
|||
|step name|`poll`|
|requests|total = `80187`, ok = `80187`, fail = `0`|
|RPS (req/sec)|total = `29.34`/s, ok = `29.34`/s, fail = `0`/s|
|latency (ms)|min = `0.08`, mean = `7.5`, max = `425.41`, StdDev = `16.09`|
|latency percentile (ms)|p50 = `2.14`, p75 = `8.57`, p95 = `30.21`, p99 = `67.52`|
|||
|step name|`poll.limited`|
|requests|total = `20944`, ok = `20944`, fail = `0`|
|RPS (req/sec)|total = `7.66`/s, ok = `7.66`/s, fail = `0`/s|
|latency (ms)|min = `0.08`, mean = `1.91`, max = `158.14`, StdDev = `6.5`|
|latency percentile (ms)|p50 = `0.33`, p75 = `0.72`, p95 = `9.34`, p99 = `30.46`|
|||
|step name|`login`|
|requests|total = `68`, ok = `68`, fail = `0`|
|RPS (req/sec)|total = `0.02`/s, ok = `0.02`/s, fail = `0`/s|
|latency (ms)|min = `4.81`, mean = `145.01`, max = `1117.38`, StdDev = `186.08`|
|latency percentile (ms)|p50 = `91.33`, p75 = `197.12`, p95 = `416`, p99 = `581.63`|
|||
|step name|`login.limited`|
|requests|total = `18`, ok = `18`, fail = `0`|
|RPS (req/sec)|total = `0.01`/s, ok = `0.01`/s, fail = `0`/s|
|latency (ms)|min = `0.16`, mean = `6.24`, max = `31.57`, StdDev = `7.54`|
|latency percentile (ms)|p50 = `2.46`, p75 = `10`, p95 = `15.96`, p99 = `31.58`|


> status codes for scenario: `tourney_cluster`



|status code|count|message|
|---|---|---|
|ok:200|80255||
|shed:503|20962||


> scenario stats



scenario: `overlay_viewer`

  - duration: `00:45:33`

load simulations:

  - `ramping_constant`, copies: `8`, during: `00:00:37`

  - `keep_constant`, copies: `8`, during: `00:05:00`

  - `ramping_constant`, copies: `15`, during: `00:00:37`

  - `keep_constant`, copies: `15`, during: `00:05:00`

  - `ramping_constant`, copies: `22`, during: `00:00:37`

  - `keep_constant`, copies: `22`, during: `00:05:00`

  - `ramping_constant`, copies: `30`, during: `00:00:37`

  - `keep_constant`, copies: `30`, during: `00:05:00`

  - `ramping_constant`, copies: `38`, during: `00:00:37`

  - `keep_constant`, copies: `38`, during: `00:05:00`

  - `ramping_constant`, copies: `45`, during: `00:00:37`

  - `keep_constant`, copies: `45`, during: `00:05:00`

  - `ramping_constant`, copies: `52`, during: `00:00:37`

  - `keep_constant`, copies: `52`, during: `00:05:00`

  - `ramping_constant`, copies: `60`, during: `00:00:37`

  - `keep_constant`, copies: `60`, during: `00:05:00`

  - `ramping_constant`, copies: `0`, during: `00:00:37`

|scenario and steps|ok stats|
|---|---|
|scenario name|`overlay_viewer`|
|requests|total = `7693`, ok = `7693`, fail = `0`|
|RPS (req/sec)|total = `2.81`/s, ok = `2.81`/s, fail = `0`/s|
|latency (ms)|min = `0.14`, mean = `79.92`, max = `5832.2`, StdDev = `251.81`|
|latency percentile (ms)|p50 = `11.55`, p75 = `44.93`, p95 = `414.21`, p99 = `1107.97`|
|||
|step name|`login`|
|requests|total = `62`, ok = `62`, fail = `0`|
|RPS (req/sec)|total = `0.02`/s, ok = `0.02`/s, fail = `0`/s|
|latency (ms)|min = `6.92`, mean = `195.37`, max = `836.12`, StdDev = `166.86`|
|latency percentile (ms)|p50 = `124.29`, p75 = `242.3`, p95 = `573.95`, p99 = `616.96`|
|||
|step name|`sse`|
|requests|total = `6089`, ok = `6089`, fail = `0`|
|RPS (req/sec)|total = `2.23`/s, ok = `2.23`/s, fail = `0`/s|
|latency (ms)|min = `0.27`, mean = `98.01`, max = `5832.2`, StdDev = `279.03`|
|latency percentile (ms)|p50 = `16.38`, p75 = `64.73`, p95 = `500.74`, p99 = `1199.1`|
|||
|step name|`login.limited`|
|requests|total = `19`, ok = `19`, fail = `0`|
|RPS (req/sec)|total = `0.01`/s, ok = `0.01`/s, fail = `0`/s|
|latency (ms)|min = `0.23`, mean = `0.86`, max = `4.18`, StdDev = `0.85`|
|latency percentile (ms)|p50 = `0.63`, p75 = `0.81`, p95 = `1.54`, p99 = `4.18`|
|||
|step name|`sse.limited`|
|requests|total = `1523`, ok = `1523`, fail = `0`|
|RPS (req/sec)|total = `0.56`/s, ok = `0.56`/s, fail = `0`/s|
|latency (ms)|min = `0.14`, mean = `3.89`, max = `249.32`, StdDev = `12.67`|
|latency percentile (ms)|p50 = `0.53`, p75 = `1.35`, p95 = `19.21`, p99 = `59.23`|


> status codes for scenario: `overlay_viewer`



|status code|count|message|
|---|---|---|
|ok:201|62||
|ok:sse|6089||
|shed:503|1542||


> scenario stats



scenario: `irc_chatter`

  - duration: `00:45:33`

load simulations:

  - `ramping_constant`, copies: `12`, during: `00:00:37`

  - `keep_constant`, copies: `12`, during: `00:05:00`

  - `ramping_constant`, copies: `25`, during: `00:00:37`

  - `keep_constant`, copies: `25`, during: `00:05:00`

  - `ramping_constant`, copies: `38`, during: `00:00:37`

  - `keep_constant`, copies: `38`, during: `00:05:00`

  - `ramping_constant`, copies: `50`, during: `00:00:37`

  - `keep_constant`, copies: `50`, during: `00:05:00`

  - `ramping_constant`, copies: `62`, during: `00:00:37`

  - `keep_constant`, copies: `62`, during: `00:05:00`

  - `ramping_constant`, copies: `75`, during: `00:00:37`

  - `keep_constant`, copies: `75`, during: `00:05:00`

  - `ramping_constant`, copies: `88`, during: `00:00:37`

  - `keep_constant`, copies: `88`, during: `00:05:00`

  - `ramping_constant`, copies: `100`, during: `00:00:37`

  - `keep_constant`, copies: `100`, during: `00:05:00`

  - `ramping_constant`, copies: `0`, during: `00:00:37`

|scenario and steps|ok stats|
|---|---|
|scenario name|`irc_chatter`|
|requests|total = `75124`, ok = `75091`, fail = `33`|
|RPS (req/sec)|total = `27.49`/s, ok = `27.48`/s, fail = `0.01`/s|
|latency (ms)|min = `0.08`, mean = `17.95`, max = `2071.27`, StdDev = `43.29`|
|latency percentile (ms)|p50 = `5.24`, p75 = `20.77`, p95 = `61.09`, p99 = `169.73`|
|||
|step name|`irc`|
|requests|total = `60676`, ok = `60643`, fail = `33`|
|RPS (req/sec)|total = `22.2`/s, ok = `22.19`/s, fail = `0.01`/s|
|latency (ms)|min = `0.1`, mean = `21.46`, max = `2071.27`, StdDev = `47.19`|
|latency percentile (ms)|p50 = `8.63`, p75 = `26.5`, p95 = `67.84`, p99 = `188.54`|
|||
|step name|`irc.limited`|
|requests|total = `14448`, ok = `14448`, fail = `0`|
|RPS (req/sec)|total = `5.29`/s, ok = `5.29`/s, fail = `0`/s|
|latency (ms)|min = `0.08`, mean = `3.23`, max = `212.36`, StdDev = `11.06`|
|latency percentile (ms)|p50 = `0.38`, p75 = `0.75`, p95 = `14.9`, p99 = `57.09`|


|scenario and steps|failures stats|
|---|---|
|scenario name|`irc_chatter`|
|requests|total = `75124`, ok = `75091`, fail = `33`|
|RPS (req/sec)|total = `27.49`/s, ok = `27.48`/s, fail = `0.01`/s|
|latency (ms)|min = `15001.1`, mean = `15002.28`, max = `15008.66`, StdDev = `2.14`|
|latency percentile (ms)|p50 = `15007.74`, p75 = `15007.74`, p95 = `15007.74`, p99 = `15015.93`|
|||
|step name|`irc`|
|requests|total = `60676`, ok = `60643`, fail = `33`|
|RPS (req/sec)|total = `22.2`/s, ok = `22.19`/s, fail = `0.01`/s|
|latency (ms)|min = `15001.1`, mean = `15002.28`, max = `15008.66`, StdDev = `2.14`|
|latency percentile (ms)|p50 = `15007.74`, p75 = `15007.74`, p95 = `15007.74`, p99 = `15015.93`|


> status codes for scenario: `irc_chatter`



|status code|count|message|
|---|---|---|
|ok:001|96||
|ok:305|7567||
|ok:306|7569||
|ok:315|7564||
|ok:318|7571||
|ok:323|7554||
|ok:332|7531||
|ok:366|7537||
|ok:bot_cmd|7565||
|ok:join|89||
|shed:irc_busy|14448||
|error:irc_timeout|33|irc_timeout|


> scenario stats



scenario: `background`

  - duration: `00:44:56`

load simulations:

  - `inject`, rate: `1`, interval: `00:00:03.7500000`, during: `00:05:37`

  - `inject`, rate: `1`, interval: `00:00:01.8181818`, during: `00:05:37`

  - `inject`, rate: `1`, interval: `00:00:01.2000000`, during: `00:05:37`

  - `inject`, rate: `2`, interval: `00:00:01.8181818`, during: `00:05:37`

  - `inject`, rate: `2`, interval: `00:00:01.4457831`, during: `00:05:37`

  - `inject`, rate: `2`, interval: `00:00:01.2000000`, during: `00:05:37`

  - `inject`, rate: `2`, interval: `00:00:01.0344827`, during: `00:05:37`

  - `inject`, rate: `3`, interval: `00:00:01.3533834`, during: `00:05:37`

|scenario and steps|ok stats|
|---|---|
|scenario name|`background`|
|requests|total = `66019`, ok = `66019`, fail = `0`|
|RPS (req/sec)|total = `24.49`/s, ok = `24.49`/s, fail = `0`/s|
|latency (ms)|min = `0.09`, mean = `13.14`, max = `2185.14`, StdDev = `44.69`|
|latency percentile (ms)|p50 = `2.88`, p75 = `10.73`, p95 = `51.23`, p99 = `157.95`|
|data transfer (KB)|min = `0.068`, mean = `389.080`, max = `66149.421`, throughput = `9527.705` KB/s, total = `25084.660` MB|
|||
|step name|`poll`|
|requests|total = `13247`, ok = `13247`, fail = `0`|
|RPS (req/sec)|total = `4.91`/s, ok = `4.91`/s, fail = `0`/s|
|latency (ms)|min = `0.15`, mean = `29.6`, max = `2185.14`, StdDev = `82.65`|
|latency percentile (ms)|p50 = `8.05`, p75 = `25.02`, p95 = `120.38`, p99 = `330.75`|
|||
|step name|`osuweb`|
|requests|total = `11714`, ok = `11714`, fail = `0`|
|RPS (req/sec)|total = `4.34`/s, ok = `4.34`/s, fail = `0`/s|
|latency (ms)|min = `0.24`, mean = `14.98`, max = `1163.72`, StdDev = `33.38`|
|latency percentile (ms)|p50 = `4.97`, p75 = `15.32`, p95 = `57.76`, p99 = `148.99`|
|||
|step name|`asset`|
|requests|total = `12108`, ok = `12108`, fail = `0`|
|RPS (req/sec)|total = `4.49`/s, ok = `4.49`/s, fail = `0`/s|
|latency (ms)|min = `0.12`, mean = `9.82`, max = `976.11`, StdDev = `23.46`|
|latency percentile (ms)|p50 = `3.25`, p75 = `9.46`, p95 = `39.04`, p99 = `90.56`|
|data transfer (KB)|min = `2.173`, mean = `927.103`, max = `7630.563`, throughput = `4163.712` KB/s, total = `10962.273` MB|
|||
|step name|`login`|
|requests|total = `55`, ok = `55`, fail = `0`|
|RPS (req/sec)|total = `0.02`/s, ok = `0.02`/s, fail = `0`/s|
|latency (ms)|min = `3.84`, mean = `197.79`, max = `1540.6`, StdDev = `258.6`|
|latency percentile (ms)|p50 = `112.51`, p75 = `229.5`, p95 = `646.65`, p99 = `674.82`|
|||
|step name|`rest`|
|requests|total = `6619`, ok = `6619`, fail = `0`|
|RPS (req/sec)|total = `2.46`/s, ok = `2.46`/s, fail = `0`/s|
|latency (ms)|min = `0.1`, mean = `9.44`, max = `1072.48`, StdDev = `29.49`|
|latency percentile (ms)|p50 = `2.65`, p75 = `8.61`, p95 = `36.99`, p99 = `99.97`|
|||
|step name|`poll.limited`|
|requests|total = `3773`, ok = `3773`, fail = `0`|
|RPS (req/sec)|total = `1.4`/s, ok = `1.4`/s, fail = `0`/s|
|latency (ms)|min = `0.09`, mean = `2.24`, max = `176.4`, StdDev = `7.15`|
|latency percentile (ms)|p50 = `0.48`, p75 = `1`, p95 = `10.29`, p99 = `34.4`|
|||
|step name|`osuweb.limited`|
|requests|total = `5041`, ok = `5041`, fail = `0`|
|RPS (req/sec)|total = `1.87`/s, ok = `1.87`/s, fail = `0`/s|
|latency (ms)|min = `0.09`, mean = `3.41`, max = `345.22`, StdDev = `10.26`|
|latency percentile (ms)|p50 = `0.22`, p75 = `2.32`, p95 = `16.59`, p99 = `36`|
|||
|step name|`asset.limited`|
|requests|total = `7994`, ok = `7994`, fail = `0`|
|RPS (req/sec)|total = `2.97`/s, ok = `2.97`/s, fail = `0`/s|
|latency (ms)|min = `0.1`, mean = `4.33`, max = `182.42`, StdDev = `10.15`|
|latency percentile (ms)|p50 = `0.39`, p75 = `4.44`, p95 = `19.55`, p99 = `43.26`|
|||
|step name|`download.limited`|
|requests|total = `231`, ok = `231`, fail = `0`|
|RPS (req/sec)|total = `0.09`/s, ok = `0.09`/s, fail = `0`/s|
|latency (ms)|min = `0.12`, mean = `1.76`, max = `30.96`, StdDev = `4.31`|
|latency percentile (ms)|p50 = `0.17`, p75 = `0.75`, p95 = `10.31`, p99 = `20.41`|
|||
|step name|`rest.limited`|
|requests|total = `3389`, ok = `3389`, fail = `0`|
|RPS (req/sec)|total = `1.26`/s, ok = `1.26`/s, fail = `0`/s|
|latency (ms)|min = `0.11`, mean = `3.77`, max = `143.32`, StdDev = `8.88`|
|latency percentile (ms)|p50 = `0.34`, p75 = `3.58`, p95 = `17.74`, p99 = `38.88`|
|||
|step name|`upload`|
|requests|total = `737`, ok = `737`, fail = `0`|
|RPS (req/sec)|total = `0.27`/s, ok = `0.27`/s, fail = `0`/s|
|latency (ms)|min = `1.01`, mean = `13`, max = `1106.01`, StdDev = `44.58`|
|latency percentile (ms)|p50 = `4.81`, p75 = `14.94`, p95 = `41.79`, p99 = `69.57`|
|data transfer (KB)|min = `0.068`, mean = `0.037`, max = `0.068`, throughput = `0.01` KB/s, total = `0.027` MB|
|||
|step name|`download`|
|requests|total = `607`, ok = `607`, fail = `0`|
|RPS (req/sec)|total = `0.23`/s, ok = `0.23`/s, fail = `0`/s|
|latency (ms)|min = `1.97`, mean = `37.43`, max = `341.25`, StdDev = `37.85`|
|latency percentile (ms)|p50 = `31.3`, p75 = `47.87`, p95 = `91.78`, p99 = `180.09`|
|data transfer (KB)|min = `1342.232`, mean = `23824.212`, max = `66149.421`, throughput = `5363.983` KB/s, total = `14122.360` MB|
|||
|step name|`upload.limited`|
|requests|total = `487`, ok = `487`, fail = `0`|
|RPS (req/sec)|total = `0.18`/s, ok = `0.18`/s, fail = `0`/s|
|latency (ms)|min = `0.13`, mean = `3.97`, max = `99.08`, StdDev = `8.98`|
|latency percentile (ms)|p50 = `0.39`, p75 = `3.8`, p95 = `18.27`, p99 = `36.77`|
|||
|step name|`login.limited`|
|requests|total = `17`, ok = `17`, fail = `0`|
|RPS (req/sec)|total = `0.01`/s, ok = `0.01`/s, fail = `0`/s|
|latency (ms)|min = `0.18`, mean = `5.32`, max = `15.63`, StdDev = `4.94`|
|latency percentile (ms)|p50 = `5.28`, p75 = `9.41`, p95 = `11.4`, p99 = `15.64`|


> status codes for scenario: `background`



|status code|count|message|
|---|---|---|
|ok:200|43052||
|ok:201|25||
|refused:404|2010||
|shed:503|20932||


> scenario stats



scenario: `churn`

  - duration: `00:44:56`

load simulations:

  - `inject`, rate: `1`, interval: `00:00:06`, during: `00:05:37`

  - `inject`, rate: `1`, interval: `00:00:03`, during: `00:05:37`

  - `inject`, rate: `1`, interval: `00:00:02`, during: `00:05:37`

  - `inject`, rate: `1`, interval: `00:00:01.5000000`, during: `00:05:37`

  - `inject`, rate: `1`, interval: `00:00:01.2000000`, during: `00:05:37`

  - `inject`, rate: `1`, interval: `00:00:01`, during: `00:05:37`

  - `inject`, rate: `2`, interval: `00:00:01.7142857`, during: `00:05:37`

  - `inject`, rate: `2`, interval: `00:00:01.5000000`, during: `00:05:37`

|scenario and steps|ok stats|
|---|---|
|scenario name|`churn`|
|requests|total = `5148`, ok = `5012`, fail = `136`|
|RPS (req/sec)|total = `1.91`/s, ok = `1.86`/s, fail = `0.05`/s|
|latency (ms)|min = `0.13`, mean = `54.02`, max = `2760.7`, StdDev = `105.23`|
|latency percentile (ms)|p50 = `8.91`, p75 = `92.8`, p95 = `215.04`, p99 = `422.4`|
|||
|step name|`login`|
|requests|total = `1044`, ok = `1044`, fail = `0`|
|RPS (req/sec)|total = `0.39`/s, ok = `0.39`/s, fail = `0`/s|
|latency (ms)|min = `4.49`, mean = `134.2`, max = `2760.7`, StdDev = `159.45`|
|latency percentile (ms)|p50 = `104.06`, p75 = `140.03`, p95 = `346.37`, p99 = `769.53`|
|||
|step name|`rest`|
|requests|total = `509`, ok = `509`, fail = `0`|
|RPS (req/sec)|total = `0.19`/s, ok = `0.19`/s, fail = `0`/s|
|latency (ms)|min = `0.18`, mean = `5.9`, max = `77.96`, StdDev = `11.16`|
|latency percentile (ms)|p50 = `1.36`, p75 = `6.04`, p95 = `27.93`, p99 = `60.06`|
|||
|step name|`logout`|
|requests|total = `845`, ok = `845`, fail = `0`|
|RPS (req/sec)|total = `0.31`/s, ok = `0.31`/s, fail = `0`/s|
|latency (ms)|min = `2.48`, mean = `68.95`, max = `863.78`, StdDev = `99.86`|
|latency percentile (ms)|p50 = `14.6`, p75 = `107.78`, p95 = `228.48`, p99 = `344.32`|
|||
|step name|`irc`|
|requests|total = `674`, ok = `538`, fail = `136`|
|RPS (req/sec)|total = `0.25`/s, ok = `0.2`/s, fail = `0.05`/s|
|latency (ms)|min = `4.81`, mean = `106.57`, max = `1321.78`, StdDev = `102.77`|
|latency percentile (ms)|p50 = `97.09`, p75 = `123.26`, p95 = `242.43`, p99 = `489.21`|
|||
|step name|`poll`|
|requests|total = `1326`, ok = `1326`, fail = `0`|
|RPS (req/sec)|total = `0.49`/s, ok = `0.49`/s, fail = `0`/s|
|latency (ms)|min = `0.14`, mean = `7.01`, max = `218.02`, StdDev = `14.93`|
|latency percentile (ms)|p50 = `1.9`, p75 = `7.42`, p95 = `27.02`, p99 = `69.38`|
|||
|step name|`login.limited`|
|requests|total = `303`, ok = `303`, fail = `0`|
|RPS (req/sec)|total = `0.11`/s, ok = `0.11`/s, fail = `0`/s|
|latency (ms)|min = `0.13`, mean = `3.25`, max = `77.99`, StdDev = `8.82`|
|latency percentile (ms)|p50 = `0.59`, p75 = `0.97`, p95 = `18.5`, p99 = `48.86`|
|||
|step name|`logout.limited`|
|requests|total = `199`, ok = `199`, fail = `0`|
|RPS (req/sec)|total = `0.07`/s, ok = `0.07`/s, fail = `0`/s|
|latency (ms)|min = `0.19`, mean = `3.72`, max = `82.67`, StdDev = `10.75`|
|latency percentile (ms)|p50 = `0.62`, p75 = `1.17`, p95 = `17.42`, p99 = `58.34`|
|||
|step name|`poll.limited`|
|requests|total = `233`, ok = `233`, fail = `0`|
|RPS (req/sec)|total = `0.09`/s, ok = `0.09`/s, fail = `0`/s|
|latency (ms)|min = `0.13`, mean = `3.92`, max = `190.28`, StdDev = `14.48`|
|latency percentile (ms)|p50 = `0.59`, p75 = `1.51`, p95 = `16.21`, p99 = `53.38`|
|||
|step name|`rest.limited`|
|requests|total = `15`, ok = `15`, fail = `0`|
|RPS (req/sec)|total = `0.01`/s, ok = `0.01`/s, fail = `0`/s|
|latency (ms)|min = `0.31`, mean = `8.66`, max = `33.98`, StdDev = `8.81`|
|latency percentile (ms)|p50 = `5.73`, p75 = `10.21`, p95 = `20.38`, p99 = `33.98`|


|scenario and steps|failures stats|
|---|---|
|scenario name|`churn`|
|requests|total = `5148`, ok = `5012`, fail = `136`|
|RPS (req/sec)|total = `1.91`/s, ok = `1.86`/s, fail = `0.05`/s|
|latency (ms)|min = `15000.92`, mean = `15002.43`, max = `15020.14`, StdDev = `2.24`|
|latency percentile (ms)|p50 = `15007.74`, p75 = `15007.74`, p95 = `15007.74`, p99 = `15015.93`|
|||
|step name|`irc`|
|requests|total = `674`, ok = `538`, fail = `136`|
|RPS (req/sec)|total = `0.25`/s, ok = `0.2`/s, fail = `0.05`/s|
|latency (ms)|min = `15000.92`, mean = `15002.43`, max = `15020.14`, StdDev = `2.24`|
|latency percentile (ms)|p50 = `15007.74`, p75 = `15007.74`, p95 = `15007.74`, p99 = `15015.93`|


> status codes for scenario: `churn`



|status code|count|message|
|---|---|---|
|ok:001|538||
|ok:200|3200||
|ok:201|524||
|shed:503|750||
|error:irc_timeout|136|irc_timeout|


> scenario stats



scenario: `edge_cases`

  - duration: `00:44:57`

load simulations:

  - `inject`, rate: `1`, interval: `00:00:15`, during: `00:05:37`

  - `inject`, rate: `1`, interval: `00:00:07.5000000`, during: `00:05:37`

  - `inject`, rate: `1`, interval: `00:00:05`, during: `00:05:37`

  - `inject`, rate: `1`, interval: `00:00:03.7500000`, during: `00:05:37`

  - `inject`, rate: `1`, interval: `00:00:03`, during: `00:05:37`

  - `inject`, rate: `1`, interval: `00:00:02.4000000`, during: `00:05:37`

  - `inject`, rate: `1`, interval: `00:00:02.0689655`, during: `00:05:37`

  - `inject`, rate: `1`, interval: `00:00:01.8181818`, during: `00:05:37`

|scenario and steps|ok stats|
|---|---|
|scenario name|`edge_cases`|
|requests|total = `8181`, ok = `8181`, fail = `0`|
|RPS (req/sec)|total = `3.03`/s, ok = `3.03`/s, fail = `0`/s|
|latency (ms)|min = `0`, mean = `41.15`, max = `2809.54`, StdDev = `105.42`|
|latency percentile (ms)|p50 = `6.32`, p75 = `28.18`, p95 = `209.53`, p99 = `467.45`|
|||
|step name|`login`|
|requests|total = `2384`, ok = `2384`, fail = `0`|
|RPS (req/sec)|total = `0.88`/s, ok = `0.88`/s, fail = `0`/s|
|latency (ms)|min = `0.71`, mean = `57.1`, max = `2809.54`, StdDev = `125.52`|
|latency percentile (ms)|p50 = `13.89`, p75 = `77.18`, p95 = `212.22`, p99 = `478.98`|
|||
|step name|`poll`|
|requests|total = `651`, ok = `651`, fail = `0`|
|RPS (req/sec)|total = `0.24`/s, ok = `0.24`/s, fail = `0`/s|
|latency (ms)|min = `0.14`, mean = `7.22`, max = `247.82`, StdDev = `16.92`|
|latency percentile (ms)|p50 = `1.91`, p75 = `7.74`, p95 = `28.82`, p99 = `53.7`|
|||
|step name|`edge`|
|requests|total = `651`, ok = `651`, fail = `0`|
|RPS (req/sec)|total = `0.24`/s, ok = `0.24`/s, fail = `0`/s|
|latency (ms)|min = `0`, mean = `0`, max = `0.19`, StdDev = `0.01`|
|latency percentile (ms)|p50 = `0`, p75 = `0`, p95 = `0`, p99 = `0.01`|
|||
|step name|`submit`|
|requests|total = `1039`, ok = `1039`, fail = `0`|
|RPS (req/sec)|total = `0.39`/s, ok = `0.39`/s, fail = `0`/s|
|latency (ms)|min = `7`, mean = `115.35`, max = `1537.59`, StdDev = `168.74`|
|latency percentile (ms)|p50 = `44.38`, p75 = `147.97`, p95 = `465.41`, p99 = `804.86`|
|||
|step name|`rest`|
|requests|total = `1131`, ok = `1131`, fail = `0`|
|RPS (req/sec)|total = `0.42`/s, ok = `0.42`/s, fail = `0`/s|
|latency (ms)|min = `0.17`, mean = `8.57`, max = `521.15`, StdDev = `28.06`|
|latency percentile (ms)|p50 = `1.24`, p75 = `6.46`, p95 = `32.32`, p99 = `110.33`|
|||
|step name|`logout`|
|requests|total = `1373`, ok = `1373`, fail = `0`|
|RPS (req/sec)|total = `0.51`/s, ok = `0.51`/s, fail = `0`/s|
|latency (ms)|min = `2.29`, mean = `45.1`, max = `1609.93`, StdDev = `92.18`|
|latency percentile (ms)|p50 = `9.3`, p75 = `29.98`, p95 = `212.61`, p99 = `288`|
|||
|step name|`logout.limited`|
|requests|total = `427`, ok = `427`, fail = `0`|
|RPS (req/sec)|total = `0.16`/s, ok = `0.16`/s, fail = `0`/s|
|latency (ms)|min = `0.12`, mean = `2.01`, max = `156.13`, StdDev = `8.73`|
|latency percentile (ms)|p50 = `0.35`, p75 = `0.73`, p95 = `9.24`, p99 = `30.61`|
|||
|step name|`login.limited`|
|requests|total = `321`, ok = `321`, fail = `0`|
|RPS (req/sec)|total = `0.12`/s, ok = `0.12`/s, fail = `0`/s|
|latency (ms)|min = `0.13`, mean = `3.4`, max = `92.36`, StdDev = `9.43`|
|latency percentile (ms)|p50 = `0.61`, p75 = `2.17`, p95 = `16.03`, p99 = `57.09`|
|||
|step name|`submit.limited`|
|requests|total = `155`, ok = `155`, fail = `0`|
|RPS (req/sec)|total = `0.06`/s, ok = `0.06`/s, fail = `0`/s|
|latency (ms)|min = `0.32`, mean = `11.82`, max = `207.92`, StdDev = `21.09`|
|latency percentile (ms)|p50 = `6.85`, p75 = `13.6`, p95 = `34.81`, p99 = `89.92`|
|||
|step name|`rest.limited`|
|requests|total = `25`, ok = `25`, fail = `0`|
|RPS (req/sec)|total = `0.01`/s, ok = `0.01`/s, fail = `0`/s|
|latency (ms)|min = `0.2`, mean = `7.86`, max = `33.54`, StdDev = `7.79`|
|latency percentile (ms)|p50 = `7.54`, p75 = `10.74`, p95 = `19.01`, p99 = `33.57`|
|||
|step name|`poll.limited`|
|requests|total = `24`, ok = `24`, fail = `0`|
|RPS (req/sec)|total = `0.01`/s, ok = `0.01`/s, fail = `0`/s|
|latency (ms)|min = `0.18`, mean = `14.46`, max = `109.97`, StdDev = `23.13`|
|latency percentile (ms)|p50 = `6.75`, p75 = `15.53`, p95 = `49.76`, p99 = `110.02`|


> status codes for scenario: `edge_cases`



|status code|count|message|
|---|---|---|
|ok:200|2675||
|ok:201|1149||
|ok:submitted|543||
|refused:403|564||
|refused:404|567||
|refused:already_online|584||
|refused:error: no|496||
|refused:match_join_fail|651||
|shed:503|952||


