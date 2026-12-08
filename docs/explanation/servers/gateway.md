# Gateway

Audience: Developers

The Gateway is the admission control of Basil. For every request that wants to enter the system it answers `Allow` or
`Deny`, using only facts that exist before any business logic runs. A request that is too frequent, too concurrent, or
that arrives while the server is overloaded never reaches a module. This page explains what the Gateway decides, how a
host reports a denial, and why the limits live in one place.

## Why one guard

Limits written inside each host repeat, drift apart and are easy to forget on a new route. One guard makes the policy
visible and the same for every protocol. It is also kept apart from the business on purpose: a ban or a restriction is a
business fact, decided at sign-in and by the capabilities of the objects (see
[Identity and privileges](../users/identity-and-privileges.md)), while the Gateway only protects the process. Every
per-address rule belongs to nginx in front of Basil ([Edge](edge.md)); the Gateway limits a signed-in user, an account,
or the server's capacity.

## What the Gateway decides

A decision is `Allow`, or `Deny` with a reason and, when it helps, a retry delay. The Gateway translates nothing and
dispatches nothing. Hosts call `Admit` before they handle a request and `Release` when it ends, handing over the
`Session` of the caller (the osu! host hands over the `osu-token`, and the Gateway resolves the session itself). A host
reports a denial in its own protocol:

- Rest answers `429` when the caller is over an allowance and `503` when the server is shedding or the kind of work is
  full, both with `Retry-After`, in the [response envelope](../../reference/servers/response-envelope.md) with the codes
  `rateLimited` and `busy`. The osu! hosts answer the same statuses without a body.
- IRC answers a line over the allowance with a `NOTICE` and closes the connection. A line refused for load gets a
  `NOTICE` and is dropped.
- `GET /health` is never refused. It answers `healthy` or `shedding`, and its status code stays `200`, so a probe does
  not restart a busy server.

A request without a user (a picture, the sign-in form, `/health`, the docs) meets only the capacity of its kind of work.
A signed-in caller is one subject, whatever the number of its connections.

### Per-user allowances

An entry point does not pick an allowance. It declares its kind of work, a `WorkClass`, and the class decides the
allowance. A request is counted once, against one allowance.

| Allowance | Counts | Class | Player | Tournament |
| --- | --- | --- | --- | --- |
| Poll | the bancho poll of an open osu! client, per session | `Poll` | 1200 per minute | same |
| Actions | gameplay, rooms, accounts, every change through the HTTP API, and every IRC line | `Interactive` | 120 per minute | 480 per minute |
| Reads | listings, searches, leaderboards (`osu-osz2-getscores.php`) | `Listing`, `Scores` | 300 per minute | 1200 per minute |
| Chat | chat messages, `!mp` commands included, from every transport | the rule `Chat` | 10 per 5 s | 40 per 5 s |
| Uploads | upload requests, one at a time, and the declared bytes of each | `Upload` | 30 per minute, 1 GiB per hour | 120 per minute, 4 GiB per hour |
| Streams | live streams opened, and open at once | `Live` | 60 per minute, 20 open | 240 per minute, 80 open |

Moderator, Developer and Owner accounts get 240 actions and 600 reads; a Supporter has no counts of its own.

The windows are set once per allowance (`rateLimits.windows`); each privilege sets only counts
(`rateLimits.allowances.<privilege>`). The Player has every count. For another privilege a count may be left empty, and
then it is the Player's. A count of 0 or less is unlimited and is not charged, though the capacity caps and the load
threshold still apply. An account holds several privileges at once, so its count is the highest among them, and
unlimited beats any number. The effective privileges are read at each request, and no entry point is marked with a
privilege. The keys are listed in [Configuration](../../reference/servers/configuration.md).

The poll has an allowance of its own because a multiplayer round makes more than 120 polls a minute and would lock the
client out under the actions allowance. It is counted per session, so one noisy client cannot lock out another client of
the same account. Only the poll of an open client (`POST /` on a bancho host with the token of a Stable or StableTourney
session) is `Poll`; a sign-in and the osu-web endpoints keep the class their route declares.

An upload is also limited to one at a time per user, and its declared length is charged against the hourly byte
allowance, so a body that declares no length is refused before it is read ([Edge](edge.md)).

### Named rules

Some limits have no work class. An entry point names the rule it is under and the Gateway applies it:

- `Chat`: the chat allowance above, keyed by user.
- `Registration`: accounts created through the game client, 100 per hour for the whole server.
- `GcCollect`: the forced garbage collection of the diagnostics API, one per 30 seconds for the whole server.

### Sign-in attempts

Every sign-in (Rest, the osu! client, IRC and the osu-web endpoints) asks the Gateway for an attempt first. Attempts are
counted per address and account: five failures per 15 minutes by default, and ten times that per address across all
accounts. An IPv6 address counts as its `/64`. Only an unknown user or a wrong password counts as a failure, and an
attempt in flight counts until it ends, so a burst cannot get past the limit. A failure from one address never locks the
owner out from another.

### Capacity, load and shedding

Each class has a cap on the requests it serves at once. A request over the cap is denied with `ClassSaturated` without
touching the other classes.

| Class | Work | Default cap |
| --- | --- | --- |
| `Interactive` | gameplay, chat, rooms, accounts, IRC lines | 256 |
| `Poll` | the bancho poll of an open osu! client | 256, counted apart from `Interactive` |
| `Listing` | searches and listings | 32 |
| `Scores` | leaderboards of the osu! client | 32 |
| `Upload` | replays, screenshots, avatars, beatmapsets | 8 |
| `Live` | streams | 1024 |
| `Asset` | pictures on `a.`, `assets.`, `b.` and `osu.` `/ss/` | 64 |

A route declares its class with `[AdmissionPolicy(Class = ...)]` (the most specific declaration wins), and a route that
declares none is `Interactive`. The image middleware admits every picture as `Asset`.

Under overload the least valuable work goes first. One threshold, 0.9 by default, applies to every class. The load is
the larger of two measures: the CPU or memory use the runtime sampler reports at each sample, and the fullest of the
must-serve classes (`Interactive`, `Upload`, `Live`, `Poll`), as running requests over the cap. The must-serve classes
are shed only by the sampler's signal and are otherwise held at their cap. `Listing`, `Scores` and `Asset` are shed by
the larger measure, so a rush of listings or pictures gives way before gameplay is touched. Health is `shedding` from the
threshold and `healthy` below it.

Every allowance, cap and threshold is a server setting (`rateLimits`, including `rateLimits.admission`), changed through
`PATCH /v1/settings/rateLimits` or the console. A change applies to the next request without a restart. A window and a
cap must be positive, and the threshold is above 0 and at most 1.

## Design

```mermaid
flowchart LR
    R[Request] --> C{Load and cap of the class}
    C -- Deny --> D[Host reports the denial in its protocol]
    C -- Allow --> A[Resolve the Session]
    A --> U{Allowance of the user}
    U -- Deny --> D
    U -- Allow --> M[Message to the module]
```

The Gateway checks the server's capacity before the user's allowance, so an overloaded server refuses work without
spending anyone's allowance. A request that is denied on the allowance gives its slot back at once.

The Gateway reads a snapshot of the settings from memory at each request and never the database. The rate limiter is a
sliding window per key, so memory is constant per key and an idle key drops by itself. The Gateway references only the
Application projects it needs to read a session and its privileges; it only reads a session and never changes one. No
Application project references the Gateway.

The Gateway also counts denials by class and reason, which [Diagnostics](../diagnostics/diagnostics.md) shows.

## Invariants

- A denial is decided before any business logic runs, and it is the same whether or not the target exists.
- Every entry point declares an admission policy. An entry point that declares none is `Interactive`.
- Pictures are middleware and not routes; they meet only the `Asset` capacity.
- Bans and restrictions are not Gateway concerns.

## Related code

- [`Admission.cs`](../../../src/Basil.Gateway/Admission/Admission.cs): admission, classes, health and rules
- [`GatewayLimits.cs`](../../../src/Basil.Gateway/Limits/GatewayLimits.cs), [`WorkClass.cs`](../../../src/Basil.Gateway/Limits/WorkClass.cs): limits and work classes
- [`RateLimiter.cs`](../../../src/Basil.Gateway/RateLimiting/RateLimiter.cs), [`LoginAttemptGuard.cs`](../../../src/Basil.Gateway/RateLimiting/LoginAttemptGuard.cs), [`SignInGate.cs`](../../../src/Basil.Gateway/RateLimiting/SignInGate.cs): the limiter and the sign-in guard
- [`SettingsGatewayLimits.cs`](../../../src/Basil/Configuration/SettingsGatewayLimits.cs): the snapshot of the stored settings
- [`ServerSettings.cs`](../../../src/Basil.Application.Shared/Settings/ServerSettings.cs): the settings and their defaults
- [`AdmissionRefusals.cs`](../../../src/Basil.Host.Shared/Errors/AdmissionRefusals.cs): status, code and retry delay of a denial
- [`RestAdmission.cs`](../../../src/Basil.Host.Rest/Http/RestAdmission.cs), [`StableAdmission.cs`](../../../src/Basil.Host.Stable/Support/StableAdmission.cs), [`IrcListener.cs`](../../../src/Basil.Host.Irc/Transport/IrcListener.cs): where each host asks
