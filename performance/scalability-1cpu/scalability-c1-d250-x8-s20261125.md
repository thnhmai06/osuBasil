> test info



test suite: `nbomber_default_test_suite_name`

test name: `nbomber_default_test_name`

session id: `2026-12-08_00-40-06_b91009c9`

> scenario stats



scenario: `match_room`

  - duration: `00:50:57`

load simulations:

  - `ramping_constant`, copies: `11`, during: `00:01:13`

  - `keep_constant`, copies: `11`, during: `00:05:00`

  - `ramping_constant`, copies: `21`, during: `00:01:13`

  - `keep_constant`, copies: `21`, during: `00:05:00`

  - `ramping_constant`, copies: `32`, during: `00:01:13`

  - `keep_constant`, copies: `32`, during: `00:05:00`

  - `ramping_constant`, copies: `43`, during: `00:01:13`

  - `keep_constant`, copies: `43`, during: `00:05:00`

  - `ramping_constant`, copies: `54`, during: `00:01:13`

  - `keep_constant`, copies: `54`, during: `00:05:00`

  - `ramping_constant`, copies: `64`, during: `00:01:13`

  - `keep_constant`, copies: `64`, during: `00:05:00`

  - `ramping_constant`, copies: `75`, during: `00:01:13`

  - `keep_constant`, copies: `75`, during: `00:05:00`

  - `ramping_constant`, copies: `86`, during: `00:01:13`

  - `keep_constant`, copies: `86`, during: `00:05:00`

  - `ramping_constant`, copies: `0`, during: `00:01:13`

|scenario and steps|ok stats|
|---|---|
|scenario name|`match_room`|
|requests|total = `1098109`, ok = `1097224`, fail = `885`|
|RPS (req/sec)|total = `359.21`/s, ok = `358.92`/s, fail = `0.29`/s|
|latency (ms)|min = `0.06`, mean = `29.55`, max = `11438.97`, StdDev = `92.71`|
|latency percentile (ms)|p50 = `3.23`, p75 = `15.13`, p95 = `210.05`, p99 = `346.88`|
|||
|step name|`irc`|
|requests|total = `6103`, ok = `5367`, fail = `736`|
|RPS (req/sec)|total = `2`/s, ok = `1.76`/s, fail = `0.24`/s|
|latency (ms)|min = `0.1`, mean = `236.63`, max = `2709.07`, StdDev = `356.21`|
|latency percentile (ms)|p50 = `63.84`, p75 = `317.44`, p95 = `1028.1`, p99 = `1460.22`|
|||
|step name|`rest`|
|requests|total = `5999`, ok = `5966`, fail = `33`|
|RPS (req/sec)|total = `1.96`/s, ok = `1.95`/s, fail = `0.01`/s|
|latency (ms)|min = `0.2`, mean = `54.38`, max = `1163.18`, StdDev = `105.26`|
|latency percentile (ms)|p50 = `15.47`, p75 = `55.23`, p95 = `247.81`, p99 = `512.77`|
|||
|step name|`poll`|
|requests|total = `630399`, ok = `630283`, fail = `116`|
|RPS (req/sec)|total = `206.22`/s, ok = `206.18`/s, fail = `0.04`/s|
|latency (ms)|min = `0.07`, mean = `39.61`, max = `1078.83`, StdDev = `80.96`|
|latency percentile (ms)|p50 = `6.2`, p75 = `27.17`, p95 = `232.96`, p99 = `358.91`|
|||
|step name|`login`|
|requests|total = `948`, ok = `948`, fail = `0`|
|RPS (req/sec)|total = `0.31`/s, ok = `0.31`/s, fail = `0`/s|
|latency (ms)|min = `4.56`, mean = `596.66`, max = `1985.64`, StdDev = `425.78`|
|latency percentile (ms)|p50 = `581.63`, p75 = `866.3`, p95 = `1394.69`, p99 = `1649.66`|
|||
|step name|`room`|
|requests|total = `412`, ok = `412`, fail = `0`|
|RPS (req/sec)|total = `0.13`/s, ok = `0.13`/s, fail = `0`/s|
|latency (ms)|min = `7.46`, mean = `1810.15`, max = `11438.97`, StdDev = `1850.62`|
|latency percentile (ms)|p50 = `1152`, p75 = `2242.56`, p95 = `6283.26`, p99 = `7335.94`|
|||
|step name|`sse`|
|requests|total = `184`, ok = `184`, fail = `0`|
|RPS (req/sec)|total = `0.06`/s, ok = `0.06`/s, fail = `0`/s|
|latency (ms)|min = `1.03`, mean = `301.76`, max = `1865.69`, StdDev = `420.24`|
|latency percentile (ms)|p50 = `49.25`, p75 = `473.34`, p95 = `1172.48`, p99 = `1699.84`|
|||
|step name|`poll.limited`|
|requests|total = `423935`, ok = `423935`, fail = `0`|
|RPS (req/sec)|total = `138.68`/s, ok = `138.68`/s, fail = `0`/s|
|latency (ms)|min = `0.07`, mean = `7.05`, max = `1089.34`, StdDev = `24.64`|
|latency percentile (ms)|p50 = `1.43`, p75 = `5.52`, p95 = `23.86`, p99 = `98.88`|
|||
|step name|`rest.limited`|
|requests|total = `4398`, ok = `4398`, fail = `0`|
|RPS (req/sec)|total = `1.44`/s, ok = `1.44`/s, fail = `0`/s|
|latency (ms)|min = `0.11`, mean = `10.66`, max = `516.31`, StdDev = `27.2`|
|latency percentile (ms)|p50 = `2.37`, p75 = `10.29`, p95 = `43.07`, p99 = `135.04`|
|||
|step name|`login.limited`|
|requests|total = `1674`, ok = `1674`, fail = `0`|
|RPS (req/sec)|total = `0.55`/s, ok = `0.55`/s, fail = `0`/s|
|latency (ms)|min = `0.09`, mean = `6.64`, max = `143.32`, StdDev = `11.5`|
|latency percentile (ms)|p50 = `3.02`, p75 = `7.92`, p95 = `23.77`, p99 = `44.38`|
|||
|step name|`submit`|
|requests|total = `6791`, ok = `6791`, fail = `0`|
|RPS (req/sec)|total = `2.22`/s, ok = `2.22`/s, fail = `0`/s|
|latency (ms)|min = `8.05`, mean = `187.38`, max = `1869.81`, StdDev = `227.5`|
|latency percentile (ms)|p50 = `107.14`, p75 = `226.69`, p95 = `663.55`, p99 = `1110.02`|
|||
|step name|`sse.limited`|
|requests|total = `90`, ok = `90`, fail = `0`|
|RPS (req/sec)|total = `0.03`/s, ok = `0.03`/s, fail = `0`/s|
|latency (ms)|min = `0.23`, mean = `13.84`, max = `118.78`, StdDev = `27.29`|
|latency percentile (ms)|p50 = `3.37`, p75 = `12.62`, p95 = `100.03`, p99 = `118.78`|
|||
|step name|`submit.limited`|
|requests|total = `11895`, ok = `11895`, fail = `0`|
|RPS (req/sec)|total = `3.89`/s, ok = `3.89`/s, fail = `0`/s|
|latency (ms)|min = `0.15`, mean = `11.2`, max = `379.9`, StdDev = `21.37`|
|latency percentile (ms)|p50 = `3.69`, p75 = `12.98`, p95 = `46.14`, p99 = `113.86`|
|||
|step name|`irc.limited`|
|requests|total = `5281`, ok = `5281`, fail = `0`|
|RPS (req/sec)|total = `1.73`/s, ok = `1.73`/s, fail = `0`/s|
|latency (ms)|min = `0.06`, mean = `8.76`, max = `1024.57`, StdDev = `27.99`|
|latency percentile (ms)|p50 = `2.06`, p75 = `8.55`, p95 = `41.22`, p99 = `77.89`|


|scenario and steps|failures stats|
|---|---|
|scenario name|`match_room`|
|requests|total = `1098109`, ok = `1097224`, fail = `885`|
|RPS (req/sec)|total = `359.21`/s, ok = `358.92`/s, fail = `0.29`/s|
|latency (ms)|min = `0`, mean = `10551.29`, max = `15054.3`, StdDev = `6836.2`|
|latency percentile (ms)|p50 = `15007.74`, p75 = `15007.74`, p95 = `15007.74`, p99 = `15024.13`|
|||
|step name|`irc`|
|requests|total = `6103`, ok = `5367`, fail = `736`|
|RPS (req/sec)|total = `2`/s, ok = `1.76`/s, fail = `0.24`/s|
|latency (ms)|min = `0`, mean = `12681.95`, max = `15054.3`, StdDev = `5389.13`|
|latency percentile (ms)|p50 = `15007.74`, p75 = `15007.74`, p95 = `15007.74`, p99 = `15024.13`|
|||
|step name|`rest`|
|requests|total = `5999`, ok = `5966`, fail = `33`|
|RPS (req/sec)|total = `1.96`/s, ok = `1.95`/s, fail = `0.01`/s|
|latency (ms)|min = `0.29`, mean = `12.91`, max = `156.63`, StdDev = `27.74`|
|latency percentile (ms)|p50 = `5.46`, p75 = `11.51`, p95 = `36.06`, p99 = `156.67`|
|||
|step name|`poll`|
|requests|total = `630399`, ok = `630283`, fail = `116`|
|RPS (req/sec)|total = `206.22`/s, ok = `206.18`/s, fail = `0.04`/s|
|latency (ms)|min = `0.43`, mean = `30.57`, max = `199.18`, StdDev = `44.68`|
|latency percentile (ms)|p50 = `10.09`, p75 = `29.6`, p95 = `162.3`, p99 = `163.07`|


> status codes for scenario: `match_room`



|status code|count|message|
|---|---|---|
|ok:001|364||
|ok:200|636183||
|ok:201|241||
|ok:join|118||
|ok:match_join|412||
|ok:mp_make|275||
|ok:mp_map|2593||
|ok:mp_mods|62||
|ok:mp_set|116||
|ok:mp_start|1839||
|ok:sse|184||
|ok:submitted|6791||
|refused:inProgress|773||
|shed:503|441992||
|shed:irc_busy|5281||
|error:irc_timeout|622|irc_timeout|
|error:mp_make_parse|89|mp_make_parse|
|error:mp_start_unconfirmed|25|mp_start_unconfirmed|
|error:room_id_missing|33|room_id_missing|
|error:session_dropped|116|session_dropped|


> scenario stats



scenario: `free_player`

  - duration: `00:50:57`

load simulations:

  - `ramping_constant`, copies: `50`, during: `00:01:13`

  - `keep_constant`, copies: `50`, during: `00:05:00`

  - `ramping_constant`, copies: `100`, during: `00:01:13`

  - `keep_constant`, copies: `100`, during: `00:05:00`

  - `ramping_constant`, copies: `150`, during: `00:01:13`

  - `keep_constant`, copies: `150`, during: `00:05:00`

  - `ramping_constant`, copies: `200`, during: `00:01:13`

  - `keep_constant`, copies: `200`, during: `00:05:00`

  - `ramping_constant`, copies: `250`, during: `00:01:13`

  - `keep_constant`, copies: `250`, during: `00:05:00`

  - `ramping_constant`, copies: `300`, during: `00:01:13`

  - `keep_constant`, copies: `300`, during: `00:05:00`

  - `ramping_constant`, copies: `350`, during: `00:01:13`

  - `keep_constant`, copies: `350`, during: `00:05:00`

  - `ramping_constant`, copies: `400`, during: `00:01:13`

  - `keep_constant`, copies: `400`, during: `00:05:00`

  - `ramping_constant`, copies: `0`, during: `00:01:13`

|scenario and steps|ok stats|
|---|---|
|scenario name|`free_player`|
|requests|total = `919760`, ok = `919760`, fail = `0`|
|RPS (req/sec)|total = `300.87`/s, ok = `300.87`/s, fail = `0`/s|
|latency (ms)|min = `0.07`, mean = `36.8`, max = `2750.46`, StdDev = `93.91`|
|latency percentile (ms)|p50 = `4.38`, p75 = `19.05`, p95 = `230.91`, p99 = `420.35`|
|data transfer (KB)|min = `2`, mean = `0.046`, max = `2`, throughput = `13.866` KB/s, total = `41.395` MB|
|||
|step name|`getscores`|
|requests|total = `27620`, ok = `27620`, fail = `0`|
|RPS (req/sec)|total = `9.04`/s, ok = `9.04`/s, fail = `0`/s|
|latency (ms)|min = `3.42`, mean = `76.79`, max = `2525.38`, StdDev = `138.02`|
|latency percentile (ms)|p50 = `20.93`, p75 = `80.89`, p95 = `336.38`, p99 = `724.48`|
|||
|step name|`poll`|
|requests|total = `369318`, ok = `369318`, fail = `0`|
|RPS (req/sec)|total = `120.81`/s, ok = `120.81`/s, fail = `0`/s|
|latency (ms)|min = `0.11`, mean = `58.98`, max = `1111.92`, StdDev = `103.59`|
|latency percentile (ms)|p50 = `9.31`, p75 = `51.65`, p95 = `278.78`, p99 = `429.57`|
|||
|step name|`poll.limited`|
|requests|total = `336860`, ok = `336860`, fail = `0`|
|RPS (req/sec)|total = `110.19`/s, ok = `110.19`/s, fail = `0`/s|
|latency (ms)|min = `0.07`, mean = `7.61`, max = `1079.9`, StdDev = `26.04`|
|latency percentile (ms)|p50 = `1.82`, p75 = `6.42`, p95 = `25.17`, p99 = `101.76`|
|||
|step name|`submit`|
|requests|total = `15267`, ok = `15267`, fail = `0`|
|RPS (req/sec)|total = `4.99`/s, ok = `4.99`/s, fail = `0`/s|
|latency (ms)|min = `7.55`, mean = `182.71`, max = `2750.46`, StdDev = `266.28`|
|latency percentile (ms)|p50 = `75.97`, p75 = `214.14`, p95 = `775.68`, p99 = `1268.73`|
|||
|step name|`replay`|
|requests|total = `21194`, ok = `21194`, fail = `0`|
|RPS (req/sec)|total = `6.93`/s, ok = `6.93`/s, fail = `0`/s|
|latency (ms)|min = `0.85`, mean = `123.73`, max = `1678.49`, StdDev = `213.75`|
|latency percentile (ms)|p50 = `29.58`, p75 = `138.37`, p95 = `553.47`, p99 = `1050.62`|
|data transfer (KB)|min = `2`, mean = `2`, max = `2`, throughput = `13.866` KB/s, total = `41.395` MB|
|||
|step name|`login`|
|requests|total = `391`, ok = `391`, fail = `0`|
|RPS (req/sec)|total = `0.13`/s, ok = `0.13`/s, fail = `0`/s|
|latency (ms)|min = `16.11`, mean = `487.2`, max = `2067.94`, StdDev = `371.94`|
|latency percentile (ms)|p50 = `404.99`, p75 = `729.09`, p95 = `1146.88`, p99 = `1530.88`|
|||
|step name|`login.limited`|
|requests|total = `238`, ok = `238`, fail = `0`|
|RPS (req/sec)|total = `0.08`/s, ok = `0.08`/s, fail = `0`/s|
|latency (ms)|min = `0.13`, mean = `8.76`, max = `503.32`, StdDev = `43.97`|
|latency percentile (ms)|p50 = `1.04`, p75 = `2.96`, p95 = `20.06`, p99 = `286.21`|
|||
|step name|`getscores.limited`|
|requests|total = `78875`, ok = `78875`, fail = `0`|
|RPS (req/sec)|total = `25.8`/s, ok = `25.8`/s, fail = `0`/s|
|latency (ms)|min = `0.08`, mean = `10.93`, max = `611.81`, StdDev = `24`|
|latency percentile (ms)|p50 = `2.85`, p75 = `12.01`, p95 = `45.38`, p99 = `106.11`|
|||
|step name|`replay.limited`|
|requests|total = `32035`, ok = `32035`, fail = `0`|
|RPS (req/sec)|total = `10.48`/s, ok = `10.48`/s, fail = `0`/s|
|latency (ms)|min = `0.09`, mean = `8.17`, max = `339.44`, StdDev = `18.1`|
|latency percentile (ms)|p50 = `1.92`, p75 = `9.41`, p95 = `32.11`, p99 = `77.18`|
|||
|step name|`submit.limited`|
|requests|total = `37962`, ok = `37962`, fail = `0`|
|RPS (req/sec)|total = `12.42`/s, ok = `12.42`/s, fail = `0`/s|
|latency (ms)|min = `0.15`, mean = `17.19`, max = `563.59`, StdDev = `40.23`|
|latency percentile (ms)|p50 = `4.19`, p75 = `16.91`, p95 = `73.41`, p99 = `190.97`|


> status codes for scenario: `free_player`



|status code|count|message|
|---|---|---|
|ok:200|418523||
|ok:submitted|15267||
|shed:503|485970||


> scenario stats



scenario: `casual_room`

  - duration: `00:50:57`

load simulations:

  - `ramping_constant`, copies: `10`, during: `00:01:13`

  - `keep_constant`, copies: `10`, during: `00:05:00`

  - `ramping_constant`, copies: `20`, during: `00:01:13`

  - `keep_constant`, copies: `20`, during: `00:05:00`

  - `ramping_constant`, copies: `30`, during: `00:01:13`

  - `keep_constant`, copies: `30`, during: `00:05:00`

  - `ramping_constant`, copies: `40`, during: `00:01:13`

  - `keep_constant`, copies: `40`, during: `00:05:00`

  - `ramping_constant`, copies: `50`, during: `00:01:13`

  - `keep_constant`, copies: `50`, during: `00:05:00`

  - `ramping_constant`, copies: `60`, during: `00:01:13`

  - `keep_constant`, copies: `60`, during: `00:05:00`

  - `ramping_constant`, copies: `70`, during: `00:01:13`

  - `keep_constant`, copies: `70`, during: `00:05:00`

  - `ramping_constant`, copies: `80`, during: `00:01:13`

  - `keep_constant`, copies: `80`, during: `00:05:00`

  - `ramping_constant`, copies: `0`, during: `00:01:13`

|scenario and steps|ok stats|
|---|---|
|scenario name|`casual_room`|
|requests|total = `271069`, ok = `271069`, fail = `0`|
|RPS (req/sec)|total = `88.67`/s, ok = `88.67`/s, fail = `0`/s|
|latency (ms)|min = `0.07`, mean = `41.91`, max = `7588.52`, StdDev = `100.84`|
|latency percentile (ms)|p50 = `4.27`, p75 = `21.28`, p95 = `248.96`, p99 = `402.94`|
|||
|step name|`login`|
|requests|total = `160`, ok = `160`, fail = `0`|
|RPS (req/sec)|total = `0.05`/s, ok = `0.05`/s, fail = `0`/s|
|latency (ms)|min = `31.89`, mean = `518.78`, max = `1890.85`, StdDev = `389.81`|
|latency percentile (ms)|p50 = `438.78`, p75 = `718.85`, p95 = `1338.37`, p99 = `1655.81`|
|||
|step name|`poll`|
|requests|total = `141837`, ok = `141837`, fail = `0`|
|RPS (req/sec)|total = `46.4`/s, ok = `46.4`/s, fail = `0`/s|
|latency (ms)|min = `0.09`, mean = `68.52`, max = `1081.45`, StdDev = `110.93`|
|latency percentile (ms)|p50 = `11.7`, p75 = `78.91`, p95 = `291.58`, p99 = `446.46`|
|||
|step name|`poll.limited`|
|requests|total = `122518`, ok = `122518`, fail = `0`|
|RPS (req/sec)|total = `40.08`/s, ok = `40.08`/s, fail = `0`/s|
|latency (ms)|min = `0.07`, mean = `7.94`, max = `1089.34`, StdDev = `26.24`|
|latency percentile (ms)|p50 = `1.84`, p75 = `6.45`, p95 = `26.22`, p99 = `122.24`|
|||
|step name|`room`|
|requests|total = `79`, ok = `79`, fail = `0`|
|RPS (req/sec)|total = `0.03`/s, ok = `0.03`/s, fail = `0`/s|
|latency (ms)|min = `0.28`, mean = `1229.02`, max = `7588.52`, StdDev = `1872.04`|
|latency percentile (ms)|p50 = `50.14`, p75 = `2211.84`, p95 = `5541.89`, p99 = `6373.38`|
|||
|step name|`login.limited`|
|requests|total = `83`, ok = `83`, fail = `0`|
|RPS (req/sec)|total = `0.03`/s, ok = `0.03`/s, fail = `0`/s|
|latency (ms)|min = `0.14`, mean = `16.45`, max = `659.99`, StdDev = `77.63`|
|latency percentile (ms)|p50 = `0.89`, p75 = `4.09`, p95 = `73.53`, p99 = `241.15`|
|||
|step name|`submit`|
|requests|total = `1417`, ok = `1417`, fail = `0`|
|RPS (req/sec)|total = `0.46`/s, ok = `0.46`/s, fail = `0`/s|
|latency (ms)|min = `8.12`, mean = `296.98`, max = `1501.4`, StdDev = `309.87`|
|latency percentile (ms)|p50 = `183.81`, p75 = `430.59`, p95 = `1003.01`, p99 = `1271.81`|
|||
|step name|`submit.limited`|
|requests|total = `4975`, ok = `4975`, fail = `0`|
|RPS (req/sec)|total = `1.63`/s, ok = `1.63`/s, fail = `0`/s|
|latency (ms)|min = `0.17`, mean = `13.22`, max = `212.48`, StdDev = `24.38`|
|latency percentile (ms)|p50 = `3.71`, p75 = `14.94`, p95 = `55.2`, p99 = `136.96`|


> status codes for scenario: `casual_room`



|status code|count|message|
|---|---|---|
|ok:200|141997||
|ok:match_join|79||
|ok:submitted|1417||
|shed:503|127576||


> scenario stats



scenario: `spectator`

  - duration: `00:50:57`

load simulations:

  - `ramping_constant`, copies: `15`, during: `00:01:13`

  - `keep_constant`, copies: `15`, during: `00:05:00`

  - `ramping_constant`, copies: `30`, during: `00:01:13`

  - `keep_constant`, copies: `30`, during: `00:05:00`

  - `ramping_constant`, copies: `45`, during: `00:01:13`

  - `keep_constant`, copies: `45`, during: `00:05:00`

  - `ramping_constant`, copies: `60`, during: `00:01:13`

  - `keep_constant`, copies: `60`, during: `00:05:00`

  - `ramping_constant`, copies: `75`, during: `00:01:13`

  - `keep_constant`, copies: `75`, during: `00:05:00`

  - `ramping_constant`, copies: `90`, during: `00:01:13`

  - `keep_constant`, copies: `90`, during: `00:05:00`

  - `ramping_constant`, copies: `105`, during: `00:01:13`

  - `keep_constant`, copies: `105`, during: `00:05:00`

  - `ramping_constant`, copies: `120`, during: `00:01:13`

  - `keep_constant`, copies: `120`, during: `00:05:00`

  - `ramping_constant`, copies: `0`, during: `00:01:13`

|scenario and steps|ok stats|
|---|---|
|scenario name|`spectator`|
|requests|total = `210886`, ok = `210886`, fail = `0`|
|RPS (req/sec)|total = `68.98`/s, ok = `68.98`/s, fail = `0`/s|
|latency (ms)|min = `0.08`, mean = `34.99`, max = `1665.79`, StdDev = `82.51`|
|latency percentile (ms)|p50 = `3.77`, p75 = `17.66`, p95 = `239.23`, p99 = `371.71`|
|||
|step name|`poll`|
|requests|total = `112708`, ok = `112708`, fail = `0`|
|RPS (req/sec)|total = `36.87`/s, ok = `36.87`/s, fail = `0`/s|
|latency (ms)|min = `0.11`, mean = `57.98`, max = `1089.21`, StdDev = `102.88`|
|latency percentile (ms)|p50 = `9.25`, p75 = `49.44`, p95 = `280.57`, p99 = `423.42`|
|||
|step name|`poll.limited`|
|requests|total = `97997`, ok = `97997`, fail = `0`|
|RPS (req/sec)|total = `32.06`/s, ok = `32.06`/s, fail = `0`/s|
|latency (ms)|min = `0.08`, mean = `8.02`, max = `1077.71`, StdDev = `27.28`|
|latency percentile (ms)|p50 = `1.79`, p75 = `6.39`, p95 = `27.52`, p99 = `116.48`|
|||
|step name|`login`|
|requests|total = `117`, ok = `117`, fail = `0`|
|RPS (req/sec)|total = `0.04`/s, ok = `0.04`/s, fail = `0`/s|
|latency (ms)|min = `35.78`, mean = `489.83`, max = `1665.79`, StdDev = `348.49`|
|latency percentile (ms)|p50 = `408.06`, p75 = `722.94`, p95 = `1153.02`, p99 = `1350.65`|
|||
|step name|`login.limited`|
|requests|total = `64`, ok = `64`, fail = `0`|
|RPS (req/sec)|total = `0.02`/s, ok = `0.02`/s, fail = `0`/s|
|latency (ms)|min = `0.22`, mean = `23.73`, max = `579.53`, StdDev = `86.06`|
|latency percentile (ms)|p50 = `1.37`, p75 = `4.11`, p95 = `123.2`, p99 = `293.63`|


> status codes for scenario: `spectator`



|status code|count|message|
|---|---|---|
|ok:200|112825||
|shed:503|98061||


> scenario stats



scenario: `tourney_cluster`

  - duration: `00:50:57`

load simulations:

  - `ramping_constant`, copies: `2`, during: `00:01:13`

  - `keep_constant`, copies: `2`, during: `00:05:00`

  - `ramping_constant`, copies: `5`, during: `00:01:13`

  - `keep_constant`, copies: `5`, during: `00:05:00`

  - `ramping_constant`, copies: `8`, during: `00:01:13`

  - `keep_constant`, copies: `8`, during: `00:05:00`

  - `ramping_constant`, copies: `10`, during: `00:01:13`

  - `keep_constant`, copies: `10`, during: `00:05:00`

  - `ramping_constant`, copies: `12`, during: `00:01:13`

  - `keep_constant`, copies: `12`, during: `00:05:00`

  - `ramping_constant`, copies: `15`, during: `00:01:13`

  - `keep_constant`, copies: `15`, during: `00:05:00`

  - `ramping_constant`, copies: `18`, during: `00:01:13`

  - `keep_constant`, copies: `18`, during: `00:05:00`

  - `ramping_constant`, copies: `20`, during: `00:01:13`

  - `keep_constant`, copies: `20`, during: `00:05:00`

  - `ramping_constant`, copies: `0`, during: `00:01:13`

|scenario and steps|ok stats|
|---|---|
|scenario name|`tourney_cluster`|
|requests|total = `111959`, ok = `111959`, fail = `0`|
|RPS (req/sec)|total = `36.62`/s, ok = `36.62`/s, fail = `0`/s|
|latency (ms)|min = `0.07`, mean = `12.08`, max = `1276.35`, StdDev = `33.62`|
|latency percentile (ms)|p50 = `1.98`, p75 = `9.46`, p95 = `55.23`, p99 = `164.09`|
|||
|step name|`login`|
|requests|total = `63`, ok = `63`, fail = `0`|
|RPS (req/sec)|total = `0.02`/s, ok = `0.02`/s, fail = `0`/s|
|latency (ms)|min = `5.32`, mean = `261.93`, max = `1276.35`, StdDev = `317.29`|
|latency percentile (ms)|p50 = `118.08`, p75 = `384`, p95 = `911.87`, p99 = `1152`|
|||
|step name|`login.limited`|
|requests|total = `41`, ok = `41`, fail = `0`|
|RPS (req/sec)|total = `0.01`/s, ok = `0.01`/s, fail = `0`/s|
|latency (ms)|min = `0.14`, mean = `14.02`, max = `180.17`, StdDev = `35.75`|
|latency percentile (ms)|p50 = `1.59`, p75 = `11.14`, p95 = `43.84`, p99 = `180.22`|
|||
|step name|`poll.limited`|
|requests|total = `50911`, ok = `50911`, fail = `0`|
|RPS (req/sec)|total = `16.65`/s, ok = `16.65`/s, fail = `0`/s|
|latency (ms)|min = `0.07`, mean = `6.16`, max = `1074.85`, StdDev = `22.84`|
|latency percentile (ms)|p50 = `0.84`, p75 = `4.23`, p95 = `21.95`, p99 = `92.67`|
|||
|step name|`poll`|
|requests|total = `60944`, ok = `60944`, fail = `0`|
|RPS (req/sec)|total = `19.94`/s, ok = `19.94`/s, fail = `0`/s|
|latency (ms)|min = `0.08`, mean = `16.76`, max = `730.92`, StdDev = `37.69`|
|latency percentile (ms)|p50 = `3.9`, p75 = `15`, p95 = `80.38`, p99 = `197.5`|


> status codes for scenario: `tourney_cluster`



|status code|count|message|
|---|---|---|
|ok:200|61007||
|shed:503|50952||


> scenario stats



scenario: `overlay_viewer`

  - duration: `00:50:57`

load simulations:

  - `ramping_constant`, copies: `8`, during: `00:01:13`

  - `keep_constant`, copies: `8`, during: `00:05:00`

  - `ramping_constant`, copies: `15`, during: `00:01:13`

  - `keep_constant`, copies: `15`, during: `00:05:00`

  - `ramping_constant`, copies: `22`, during: `00:01:13`

  - `keep_constant`, copies: `22`, during: `00:05:00`

  - `ramping_constant`, copies: `30`, during: `00:01:13`

  - `keep_constant`, copies: `30`, during: `00:05:00`

  - `ramping_constant`, copies: `38`, during: `00:01:13`

  - `keep_constant`, copies: `38`, during: `00:05:00`

  - `ramping_constant`, copies: `45`, during: `00:01:13`

  - `keep_constant`, copies: `45`, during: `00:05:00`

  - `ramping_constant`, copies: `52`, during: `00:01:13`

  - `keep_constant`, copies: `52`, during: `00:05:00`

  - `ramping_constant`, copies: `60`, during: `00:01:13`

  - `keep_constant`, copies: `60`, during: `00:05:00`

  - `ramping_constant`, copies: `0`, during: `00:01:13`

|scenario and steps|ok stats|
|---|---|
|scenario name|`overlay_viewer`|
|requests|total = `8525`, ok = `8525`, fail = `0`|
|RPS (req/sec)|total = `2.79`/s, ok = `2.79`/s, fail = `0`/s|
|latency (ms)|min = `0.13`, mean = `117.21`, max = `2451.27`, StdDev = `293.21`|
|latency percentile (ms)|p50 = `7.43`, p75 = `40.61`, p95 = `820.22`, p99 = `1432.58`|
|||
|step name|`sse`|
|requests|total = `4510`, ok = `4510`, fail = `0`|
|RPS (req/sec)|total = `1.48`/s, ok = `1.48`/s, fail = `0`/s|
|latency (ms)|min = `0.21`, mean = `206.66`, max = `2451.27`, StdDev = `374.01`|
|latency percentile (ms)|p50 = `23.41`, p75 = `195.84`, p95 = `1087.49`, p99 = `1622.02`|
|||
|step name|`login`|
|requests|total = `70`, ok = `70`, fail = `0`|
|RPS (req/sec)|total = `0.02`/s, ok = `0.02`/s, fail = `0`/s|
|latency (ms)|min = `5.81`, mean = `442.8`, max = `1496.69`, StdDev = `347.21`|
|latency percentile (ms)|p50 = `378.11`, p75 = `714.75`, p95 = `1068.03`, p99 = `1268.73`|
|||
|step name|`login.limited`|
|requests|total = `42`, ok = `42`, fail = `0`|
|RPS (req/sec)|total = `0.01`/s, ok = `0.01`/s, fail = `0`/s|
|latency (ms)|min = `0.24`, mean = `19.3`, max = `508.28`, StdDev = `77.8`|
|latency percentile (ms)|p50 = `1.69`, p75 = `7.88`, p95 = `54.21`, p99 = `508.42`|
|||
|step name|`sse.limited`|
|requests|total = `3903`, ok = `3903`, fail = `0`|
|RPS (req/sec)|total = `1.28`/s, ok = `1.28`/s, fail = `0`/s|
|latency (ms)|min = `0.13`, mean = `9.07`, max = `692.49`, StdDev = `31.2`|
|latency percentile (ms)|p50 = `1.58`, p75 = `6.46`, p95 = `32.69`, p99 = `154.75`|


> status codes for scenario: `overlay_viewer`



|status code|count|message|
|---|---|---|
|ok:201|70||
|ok:sse|4510||
|shed:503|3945||


> scenario stats



scenario: `irc_chatter`

  - duration: `00:50:57`

load simulations:

  - `ramping_constant`, copies: `12`, during: `00:01:13`

  - `keep_constant`, copies: `12`, during: `00:05:00`

  - `ramping_constant`, copies: `25`, during: `00:01:13`

  - `keep_constant`, copies: `25`, during: `00:05:00`

  - `ramping_constant`, copies: `38`, during: `00:01:13`

  - `keep_constant`, copies: `38`, during: `00:05:00`

  - `ramping_constant`, copies: `50`, during: `00:01:13`

  - `keep_constant`, copies: `50`, during: `00:05:00`

  - `ramping_constant`, copies: `62`, during: `00:01:13`

  - `keep_constant`, copies: `62`, during: `00:05:00`

  - `ramping_constant`, copies: `75`, during: `00:01:13`

  - `keep_constant`, copies: `75`, during: `00:05:00`

  - `ramping_constant`, copies: `88`, during: `00:01:13`

  - `keep_constant`, copies: `88`, during: `00:05:00`

  - `ramping_constant`, copies: `100`, during: `00:01:13`

  - `keep_constant`, copies: `100`, during: `00:05:00`

  - `ramping_constant`, copies: `0`, during: `00:01:13`

|scenario and steps|ok stats|
|---|---|
|scenario name|`irc_chatter`|
|requests|total = `82264`, ok = `82151`, fail = `113`|
|RPS (req/sec)|total = `26.91`/s, ok = `26.87`/s, fail = `0.04`/s|
|latency (ms)|min = `0.03`, mean = `26.09`, max = `4653.59`, StdDev = `77.45`|
|latency percentile (ms)|p50 = `3.82`, p75 = `21.25`, p95 = `111.87`, p99 = `297.21`|
|||
|step name|`irc`|
|requests|total = `44010`, ok = `43897`, fail = `113`|
|RPS (req/sec)|total = `14.4`/s, ok = `14.36`/s, fail = `0.04`/s|
|latency (ms)|min = `0.03`, mean = `41.66`, max = `4653.59`, StdDev = `100`|
|latency percentile (ms)|p50 = `12.62`, p75 = `44.16`, p95 = `162.43`, p99 = `443.39`|
|||
|step name|`irc.limited`|
|requests|total = `38254`, ok = `38254`, fail = `0`|
|RPS (req/sec)|total = `12.51`/s, ok = `12.51`/s, fail = `0`/s|
|latency (ms)|min = `0.07`, mean = `8.23`, max = `1291.82`, StdDev = `28.46`|
|latency percentile (ms)|p50 = `1.21`, p75 = `5.08`, p95 = `38.3`, p99 = `126.78`|


|scenario and steps|failures stats|
|---|---|
|scenario name|`irc_chatter`|
|requests|total = `82264`, ok = `82151`, fail = `113`|
|RPS (req/sec)|total = `26.91`/s, ok = `26.87`/s, fail = `0.04`/s|
|latency (ms)|min = `177`, mean = `14871.83`, max = `15047.97`, StdDev = `1388.68`|
|latency percentile (ms)|p50 = `15007.74`, p75 = `15007.74`, p95 = `15007.74`, p99 = `15032.32`|
|||
|step name|`irc`|
|requests|total = `44010`, ok = `43897`, fail = `113`|
|RPS (req/sec)|total = `14.4`/s, ok = `14.36`/s, fail = `0.04`/s|
|latency (ms)|min = `177`, mean = `14871.83`, max = `15047.97`, StdDev = `1388.68`|
|latency percentile (ms)|p50 = `15007.74`, p75 = `15007.74`, p95 = `15007.74`, p99 = `15032.32`|


> status codes for scenario: `irc_chatter`



|status code|count|message|
|---|---|---|
|ok:001|99||
|ok:305|5466||
|ok:306|5467||
|ok:315|5463||
|ok:318|5454||
|ok:323|5455||
|ok:332|5447||
|ok:366|5439||
|ok:bot_cmd|5530||
|ok:join|77||
|shed:irc_busy|38254||
|error:irc_401|1|irc_401|
|error:irc_timeout|112|irc_timeout|


> scenario stats



scenario: `background`

  - duration: `00:49:44`

load simulations:

  - `inject`, rate: `1`, interval: `00:00:03.7500000`, during: `00:06:13`

  - `inject`, rate: `1`, interval: `00:00:01.8181818`, during: `00:06:13`

  - `inject`, rate: `1`, interval: `00:00:01.2000000`, during: `00:06:13`

  - `inject`, rate: `2`, interval: `00:00:01.8181818`, during: `00:06:13`

  - `inject`, rate: `2`, interval: `00:00:01.4457831`, during: `00:06:13`

  - `inject`, rate: `2`, interval: `00:00:01.2000000`, during: `00:06:13`

  - `inject`, rate: `2`, interval: `00:00:01.0344827`, during: `00:06:13`

  - `inject`, rate: `3`, interval: `00:00:01.3533834`, during: `00:06:13`

|scenario and steps|ok stats|
|---|---|
|scenario name|`background`|
|requests|total = `75287`, ok = `75287`, fail = `0`|
|RPS (req/sec)|total = `25.23`/s, ok = `25.23`/s, fail = `0`/s|
|latency (ms)|min = `0.08`, mean = `19.56`, max = `2888.8`, StdDev = `93.1`|
|latency percentile (ms)|p50 = `2.17`, p75 = `8.94`, p95 = `64.19`, p99 = `367.62`|
|data transfer (KB)|min = `0.068`, mean = `183.374`, max = `66149.421`, throughput = `4626.572` KB/s, total = `13482.119` MB|
|||
|step name|`poll`|
|requests|total = `10492`, ok = `10492`, fail = `0`|
|RPS (req/sec)|total = `3.52`/s, ok = `3.52`/s, fail = `0`/s|
|latency (ms)|min = `0.13`, mean = `87.11`, max = `2888.8`, StdDev = `224.41`|
|latency percentile (ms)|p50 = `12.9`, p75 = `55.26`, p95 = `467.71`, p99 = `1226.75`|
|||
|step name|`osuweb`|
|requests|total = `6937`, ok = `6937`, fail = `0`|
|RPS (req/sec)|total = `2.32`/s, ok = `2.32`/s, fail = `0`/s|
|latency (ms)|min = `0.22`, mean = `22.29`, max = `772.19`, StdDev = `49.12`|
|latency percentile (ms)|p50 = `4.86`, p75 = `21.95`, p95 = `96.89`, p99 = `249.73`|
|||
|step name|`asset`|
|requests|total = `7034`, ok = `7034`, fail = `0`|
|RPS (req/sec)|total = `2.36`/s, ok = `2.36`/s, fail = `0`/s|
|latency (ms)|min = `0.12`, mean = `14.44`, max = `1701.18`, StdDev = `43.06`|
|latency percentile (ms)|p50 = `3.2`, p75 = `10.59`, p95 = `60.13`, p99 = `174.08`|
|data transfer (KB)|min = `0.068`, mean = `906.748`, max = `7630.563`, throughput = `2137.422` KB/s, total = `6228.580` MB|
|||
|step name|`login`|
|requests|total = `65`, ok = `65`, fail = `0`|
|RPS (req/sec)|total = `0.02`/s, ok = `0.02`/s, fail = `0`/s|
|latency (ms)|min = `3.36`, mean = `421.32`, max = `1270.61`, StdDev = `364.35`|
|latency percentile (ms)|p50 = `350.46`, p75 = `689.15`, p95 = `1056.77`, p99 = `1253.38`|
|||
|step name|`rest`|
|requests|total = `4054`, ok = `4054`, fail = `0`|
|RPS (req/sec)|total = `1.36`/s, ok = `1.36`/s, fail = `0`/s|
|latency (ms)|min = `0.09`, mean = `8.73`, max = `628.35`, StdDev = `26.3`|
|latency percentile (ms)|p50 = `2.08`, p75 = `6.85`, p95 = `34.05`, p99 = `110.02`|
|||
|step name|`asset.limited`|
|requests|total = `15078`, ok = `15078`, fail = `0`|
|RPS (req/sec)|total = `5.05`/s, ok = `5.05`/s, fail = `0`/s|
|latency (ms)|min = `0.08`, mean = `4.17`, max = `611.5`, StdDev = `9.78`|
|latency percentile (ms)|p50 = `0.93`, p75 = `4.59`, p95 = `18.03`, p99 = `33.22`|
|||
|step name|`rest.limited`|
|requests|total = `6263`, ok = `6263`, fail = `0`|
|RPS (req/sec)|total = `2.1`/s, ok = `2.1`/s, fail = `0`/s|
|latency (ms)|min = `0.09`, mean = `3.5`, max = `381.87`, StdDev = `8.44`|
|latency percentile (ms)|p50 = `0.66`, p75 = `3.64`, p95 = `15.38`, p99 = `29.55`|
|||
|step name|`poll.limited`|
|requests|total = `11375`, ok = `11375`, fail = `0`|
|RPS (req/sec)|total = `3.81`/s, ok = `3.81`/s, fail = `0`/s|
|latency (ms)|min = `0.09`, mean = `6.66`, max = `1043.41`, StdDev = `28.36`|
|latency percentile (ms)|p50 = `1.31`, p75 = `4.77`, p95 = `21.09`, p99 = `76.29`|
|||
|step name|`download`|
|requests|total = `315`, ok = `315`, fail = `0`|
|RPS (req/sec)|total = `0.11`/s, ok = `0.11`/s, fail = `0`/s|
|latency (ms)|min = `2.3`, mean = `39.07`, max = `340.17`, StdDev = `42.85`|
|latency percentile (ms)|p50 = `30.93`, p75 = `47.74`, p95 = `97.22`, p99 = `228.99`|
|data transfer (KB)|min = `1342.232`, mean = `23579.709`, max = `66149.421`, throughput = `2489.145` KB/s, total = `7253.524` MB|
|||
|step name|`upload`|
|requests|total = `404`, ok = `404`, fail = `0`|
|RPS (req/sec)|total = `0.14`/s, ok = `0.14`/s, fail = `0`/s|
|latency (ms)|min = `0.91`, mean = `11.64`, max = `247.23`, StdDev = `24.26`|
|latency percentile (ms)|p50 = `3.51`, p75 = `11.2`, p95 = `50.02`, p99 = `105.41`|
|data transfer (KB)|min = `0.068`, mean = `0.038`, max = `0.068`, throughput = `0.005` KB/s, total = `0.015` MB|
|||
|step name|`login.limited`|
|requests|total = `272`, ok = `272`, fail = `0`|
|RPS (req/sec)|total = `0.09`/s, ok = `0.09`/s, fail = `0`/s|
|latency (ms)|min = `0.17`, mean = `16.11`, max = `398.7`, StdDev = `48.29`|
|latency percentile (ms)|p50 = `4.07`, p75 = `10.26`, p95 = `49.79`, p99 = `267.52`|
|||
|step name|`osuweb.limited`|
|requests|total = `11493`, ok = `11493`, fail = `0`|
|RPS (req/sec)|total = `3.85`/s, ok = `3.85`/s, fail = `0`/s|
|latency (ms)|min = `0.09`, mean = `4.53`, max = `266.45`, StdDev = `9.84`|
|latency percentile (ms)|p50 = `0.96`, p75 = `4.78`, p95 = `19.18`, p99 = `39.07`|
|||
|step name|`upload.limited`|
|requests|total = `900`, ok = `900`, fail = `0`|
|RPS (req/sec)|total = `0.3`/s, ok = `0.3`/s, fail = `0`/s|
|latency (ms)|min = `0.12`, mean = `3.97`, max = `90.24`, StdDev = `7.32`|
|latency percentile (ms)|p50 = `1.01`, p75 = `4.3`, p95 = `18.48`, p99 = `33.18`|
|||
|step name|`download.limited`|
|requests|total = `605`, ok = `605`, fail = `0`|
|RPS (req/sec)|total = `0.2`/s, ok = `0.2`/s, fail = `0`/s|
|latency (ms)|min = `0.1`, mean = `3.58`, max = `40.02`, StdDev = `6.12`|
|latency percentile (ms)|p50 = `0.68`, p75 = `4.42`, p95 = `17.15`, p99 = `28.35`|


> status codes for scenario: `background`



|status code|count|message|
|---|---|---|
|ok:200|28157||
|ok:201|18||
|refused:404|1126||
|shed:503|45986||


> scenario stats



scenario: `churn`

  - duration: `00:49:44`

load simulations:

  - `inject`, rate: `1`, interval: `00:00:06`, during: `00:06:13`

  - `inject`, rate: `1`, interval: `00:00:03`, during: `00:06:13`

  - `inject`, rate: `1`, interval: `00:00:02`, during: `00:06:13`

  - `inject`, rate: `1`, interval: `00:00:01.5000000`, during: `00:06:13`

  - `inject`, rate: `1`, interval: `00:00:01.2000000`, during: `00:06:13`

  - `inject`, rate: `1`, interval: `00:00:01`, during: `00:06:13`

  - `inject`, rate: `2`, interval: `00:00:01.7142857`, during: `00:06:13`

  - `inject`, rate: `2`, interval: `00:00:01.5000000`, during: `00:06:13`

|scenario and steps|ok stats|
|---|---|
|scenario name|`churn`|
|requests|total = `4580`, ok = `4240`, fail = `340`|
|RPS (req/sec)|total = `1.53`/s, ok = `1.42`/s, fail = `0.11`/s|
|latency (ms)|min = `0.13`, mean = `97.06`, max = `1955.22`, StdDev = `198.04`|
|latency percentile (ms)|p50 = `7.29`, p75 = `104.58`, p95 = `512`, p99 = `979.97`|
|||
|step name|`login`|
|requests|total = `781`, ok = `781`, fail = `0`|
|RPS (req/sec)|total = `0.26`/s, ok = `0.26`/s, fail = `0`/s|
|latency (ms)|min = `4.88`, mean = `316.95`, max = `1955.22`, StdDev = `289.26`|
|latency percentile (ms)|p50 = `197.12`, p75 = `431.87`, p95 = `920.06`, p99 = `1276.93`|
|||
|step name|`rest`|
|requests|total = `315`, ok = `315`, fail = `0`|
|RPS (req/sec)|total = `0.11`/s, ok = `0.11`/s, fail = `0`/s|
|latency (ms)|min = `0.17`, mean = `8.47`, max = `115.99`, StdDev = `14.95`|
|latency percentile (ms)|p50 = `2.65`, p75 = `10.3`, p95 = `34.72`, p99 = `67.01`|
|||
|step name|`logout`|
|requests|total = `478`, ok = `478`, fail = `0`|
|RPS (req/sec)|total = `0.16`/s, ok = `0.16`/s, fail = `0`/s|
|latency (ms)|min = `2.92`, mean = `74.56`, max = `813.09`, StdDev = `108.61`|
|latency percentile (ms)|p50 = `14.02`, p75 = `113.98`, p95 = `271.36`, p99 = `393.21`|
|||
|step name|`irc`|
|requests|total = `743`, ok = `403`, fail = `340`|
|RPS (req/sec)|total = `0.25`/s, ok = `0.14`/s, fail = `0.11`/s|
|latency (ms)|min = `5.02`, mean = `266.63`, max = `1386.93`, StdDev = `243.29`|
|latency percentile (ms)|p50 = `169.22`, p75 = `350.46`, p95 = `744.96`, p99 = `1160.19`|
|||
|step name|`poll`|
|requests|total = `789`, ok = `789`, fail = `0`|
|RPS (req/sec)|total = `0.26`/s, ok = `0.26`/s, fail = `0`/s|
|latency (ms)|min = `0.13`, mean = `10.61`, max = `563.59`, StdDev = `30.25`|
|latency percentile (ms)|p50 = `2.5`, p75 = `8.38`, p95 = `43.23`, p99 = `127.3`|
|||
|step name|`rest.limited`|
|requests|total = `74`, ok = `74`, fail = `0`|
|RPS (req/sec)|total = `0.02`/s, ok = `0.02`/s, fail = `0`/s|
|latency (ms)|min = `0.14`, mean = `11.97`, max = `175.11`, StdDev = `24.03`|
|latency percentile (ms)|p50 = `3.79`, p75 = `14.02`, p95 = `50.11`, p99 = `72.38`|
|||
|step name|`logout.limited`|
|requests|total = `303`, ok = `303`, fail = `0`|
|RPS (req/sec)|total = `0.1`/s, ok = `0.1`/s, fail = `0`/s|
|latency (ms)|min = `0.14`, mean = `6.66`, max = `365.87`, StdDev = `24.92`|
|latency percentile (ms)|p50 = `1.63`, p75 = `5.36`, p95 = `22.51`, p99 = `53.31`|
|||
|step name|`login.limited`|
|requests|total = `710`, ok = `710`, fail = `0`|
|RPS (req/sec)|total = `0.24`/s, ok = `0.24`/s, fail = `0`/s|
|latency (ms)|min = `0.15`, mean = `6.18`, max = `216.67`, StdDev = `17.63`|
|latency percentile (ms)|p50 = `1.29`, p75 = `4.64`, p95 = `23.3`, p99 = `100.99`|
|||
|step name|`poll.limited`|
|requests|total = `387`, ok = `387`, fail = `0`|
|RPS (req/sec)|total = `0.13`/s, ok = `0.13`/s, fail = `0`/s|
|latency (ms)|min = `0.13`, mean = `6.71`, max = `300.03`, StdDev = `23.16`|
|latency percentile (ms)|p50 = `1.57`, p75 = `6.1`, p95 = `19.68`, p99 = `59.07`|


|scenario and steps|failures stats|
|---|---|
|scenario name|`churn`|
|requests|total = `4580`, ok = `4240`, fail = `340`|
|RPS (req/sec)|total = `1.53`/s, ok = `1.42`/s, fail = `0.11`/s|
|latency (ms)|min = `15000.29`, mean = `15003.05`, max = `15047.13`, StdDev = `3.96`|
|latency percentile (ms)|p50 = `15007.74`, p75 = `15007.74`, p95 = `15007.74`, p99 = `15024.13`|
|||
|step name|`irc`|
|requests|total = `743`, ok = `403`, fail = `340`|
|RPS (req/sec)|total = `0.25`/s, ok = `0.14`/s, fail = `0.11`/s|
|latency (ms)|min = `15000.29`, mean = `15003.05`, max = `15047.13`, StdDev = `3.96`|
|latency percentile (ms)|p50 = `15007.74`, p75 = `15007.74`, p95 = `15007.74`, p99 = `15024.13`|


> status codes for scenario: `churn`



|status code|count|message|
|---|---|---|
|ok:001|403||
|ok:200|1974||
|ok:201|389||
|shed:503|1474||
|error:irc_timeout|340|irc_timeout|


> scenario stats



scenario: `edge_cases`

  - duration: `00:49:44`

load simulations:

  - `inject`, rate: `1`, interval: `00:00:15`, during: `00:06:13`

  - `inject`, rate: `1`, interval: `00:00:07.5000000`, during: `00:06:13`

  - `inject`, rate: `1`, interval: `00:00:05`, during: `00:06:13`

  - `inject`, rate: `1`, interval: `00:00:03.7500000`, during: `00:06:13`

  - `inject`, rate: `1`, interval: `00:00:03`, during: `00:06:13`

  - `inject`, rate: `1`, interval: `00:00:02.4000000`, during: `00:06:13`

  - `inject`, rate: `1`, interval: `00:00:02.0689655`, during: `00:06:13`

  - `inject`, rate: `1`, interval: `00:00:01.8181818`, during: `00:06:13`

|scenario and steps|ok stats|
|---|---|
|scenario name|`edge_cases`|
|requests|total = `6276`, ok = `6276`, fail = `0`|
|RPS (req/sec)|total = `2.1`/s, ok = `2.1`/s, fail = `0`/s|
|latency (ms)|min = `0`, mean = `66.64`, max = `1658.09`, StdDev = `162.36`|
|latency percentile (ms)|p50 = `6.8`, p75 = `39.33`, p95 = `375.81`, p99 = `835.07`|
|||
|step name|`login`|
|requests|total = `1536`, ok = `1536`, fail = `0`|
|RPS (req/sec)|total = `0.51`/s, ok = `0.51`/s, fail = `0`/s|
|latency (ms)|min = `0.7`, mean = `131.07`, max = `1658.09`, StdDev = `221.6`|
|latency percentile (ms)|p50 = `28.8`, p75 = `150.53`, p95 = `620.03`, p99 = `948.74`|
|||
|step name|`poll`|
|requests|total = `488`, ok = `488`, fail = `0`|
|RPS (req/sec)|total = `0.16`/s, ok = `0.16`/s, fail = `0`/s|
|latency (ms)|min = `0.13`, mean = `17.14`, max = `544.37`, StdDev = `42.5`|
|latency percentile (ms)|p50 = `4.02`, p75 = `14.51`, p95 = `78.21`, p99 = `212.48`|
|||
|step name|`edge`|
|requests|total = `488`, ok = `488`, fail = `0`|
|RPS (req/sec)|total = `0.16`/s, ok = `0.16`/s, fail = `0`/s|
|latency (ms)|min = `0`, mean = `0`, max = `0.02`, StdDev = `0`|
|latency percentile (ms)|p50 = `0`, p75 = `0`, p95 = `0`, p99 = `0.01`|
|||
|step name|`submit`|
|requests|total = `804`, ok = `804`, fail = `0`|
|RPS (req/sec)|total = `0.27`/s, ok = `0.27`/s, fail = `0`/s|
|latency (ms)|min = `6.47`, mean = `192.81`, max = `1402.42`, StdDev = `253.84`|
|latency percentile (ms)|p50 = `87.87`, p75 = `265.98`, p95 = `805.89`, p99 = `1104.89`|
|||
|step name|`rest`|
|requests|total = `632`, ok = `632`, fail = `0`|
|RPS (req/sec)|total = `0.21`/s, ok = `0.21`/s, fail = `0`/s|
|latency (ms)|min = `0.15`, mean = `11.54`, max = `486.59`, StdDev = `36.16`|
|latency percentile (ms)|p50 = `1.1`, p75 = `6.43`, p95 = `50.4`, p99 = `198.53`|
|||
|step name|`logout`|
|requests|total = `773`, ok = `773`, fail = `0`|
|RPS (req/sec)|total = `0.26`/s, ok = `0.26`/s, fail = `0`/s|
|latency (ms)|min = `2.3`, mean = `42.57`, max = `617.99`, StdDev = `76.76`|
|latency percentile (ms)|p50 = `9.43`, p75 = `33.22`, p95 = `214.14`, p99 = `320`|
|||
|step name|`login.limited`|
|requests|total = `703`, ok = `703`, fail = `0`|
|RPS (req/sec)|total = `0.24`/s, ok = `0.24`/s, fail = `0`/s|
|latency (ms)|min = `0.12`, mean = `8.81`, max = `323.53`, StdDev = `24.46`|
|latency percentile (ms)|p50 = `2.3`, p75 = `8.33`, p95 = `26.32`, p99 = `128.13`|
|||
|step name|`logout.limited`|
|requests|total = `396`, ok = `396`, fail = `0`|
|RPS (req/sec)|total = `0.13`/s, ok = `0.13`/s, fail = `0`/s|
|latency (ms)|min = `0.12`, mean = `4.83`, max = `115.44`, StdDev = `8.86`|
|latency percentile (ms)|p50 = `1.5`, p75 = `6.04`, p95 = `19.31`, p99 = `32.9`|
|||
|step name|`poll.limited`|
|requests|total = `264`, ok = `264`, fail = `0`|
|RPS (req/sec)|total = `0.09`/s, ok = `0.09`/s, fail = `0`/s|
|latency (ms)|min = `0.17`, mean = `8.13`, max = `420.58`, StdDev = `29.07`|
|latency percentile (ms)|p50 = `2.54`, p75 = `7.59`, p95 = `24.53`, p99 = `45.73`|
|||
|step name|`submit.limited`|
|requests|total = `124`, ok = `124`, fail = `0`|
|RPS (req/sec)|total = `0.04`/s, ok = `0.04`/s, fail = `0`/s|
|latency (ms)|min = `0.26`, mean = `18.98`, max = `176.04`, StdDev = `28.78`|
|latency percentile (ms)|p50 = `8.17`, p75 = `18.29`, p95 = `78.02`, p99 = `152.45`|
|||
|step name|`rest.limited`|
|requests|total = `68`, ok = `68`, fail = `0`|
|RPS (req/sec)|total = `0.02`/s, ok = `0.02`/s, fail = `0`/s|
|latency (ms)|min = `0.25`, mean = `10.95`, max = `100.78`, StdDev = `14.47`|
|latency percentile (ms)|p50 = `6.63`, p75 = `13.46`, p95 = `32.05`, p99 = `39.52`|


> status codes for scenario: `edge_cases`



|status code|count|message|
|---|---|---|
|ok:200|1749||
|ok:201|681||
|ok:submitted|440||
|refused:403|313||
|refused:404|319||
|refused:already_online|367||
|refused:error: no|364||
|refused:match_join_fail|488||
|shed:503|1555||


