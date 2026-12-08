# Server-Sent Events

Audience: Developers

Basil pushes one-way, observable state to HTTP clients with Server-Sent Events. There is no WebSocket route: the API
manages state, it does not carry chat, and a client that wants to watch something opens a stream. The contract of each
stream, with its events and data, is in the generated HTTP reference (`/docs/api/`); this page explains the design
behind it.

## Why one hub

Every live route has the same shape. A root owns some state (a room, a match, a player, the server), several clients
watch it, and the state changes independently of them. One pipeline per route would repeat bundling, back pressure,
connection limits and shutdown. `SseHub` is that one pipeline, so a new live route only says what its root is, what its
first snapshot holds and which events feed it.

## The contract

A live resource has one route, the route of the resource itself. There is no `/live` twin and no route that answers JSON
or SSE by content negotiation, and the reference marks the route as a stream. A resource that is not live, such as a
finished match, sends its snapshot and the connection closes.

| Route | Streams |
| --- | --- |
| `GET /v1/rooms/{id}` | a tournament room, then the room after each change; ends with a `closed` item when the room closes |
| `GET /v1/matches/{id}` | the match report, then its events as they happen |
| `GET /v1/users/{id}/spectate` | a player's play, as an osu! spectator sees it |
| `GET /v1/diagnostics` and `/{category}` | live server measurements |

Every stream route needs a token, and a viewer sees only what the same visibility rules of the JSON API allow. A normal
room has no match and no stream: both its room and match routes answer `404`.

The first event of every stream is `snapshot`, the full current state. Later events are named: `bundle` by default, and
`replay` and `activity` on the spectate stream. The `data` of a later event is a JSON array of everything the root
collected under that name during the last second, so data is up to about one second old. A second with nothing to send
produces an SSE comment (`: keep-alive`) and not an empty bundle. Every frame carries `retry: 3000`, and an `id:` line
when the events carry one. The server never resumes from `Last-Event-ID`; a client that reconnects gets a fresh snapshot,
and ids only let it spot a gap or deduplicate.

A match stream sends its full report first, then the changes of the running match: a round (sent whole each time it
changes), a score, a person joining, leaving or removed, a referee or host change, a setting change. It ends with a
`closed` entry when the match closes. An ended match never changes, so its stream is the snapshot and then ends;
reconnecting with the `Last-Event-ID` of its last entry answers `204`, which stops a browser from reconnecting.

A spectate stream follows the player as an osu! client spectating them would: the player's client sees a spectator,
the player included, because the client sends replay frames only while it is watched. The caller needs the Player privilege, and a block by the player does not stop it. The stream only
watches and joins no chat channel. It stays on the player it was opened on, whatever the caller's own game client does,
one connection may hold several streams, and the stream ends when the player goes offline or the spectator stops.

Failures before the stream starts (an unknown or invisible match or room, an offline player, a missing token, too many
streams) are normal enveloped JSON responses. Once the stream has started, an error closes it. The number of open streams
per user is limited by the streams allowances of the user's privileges, and a stream over it answers `429` in the
envelope ([Gateway](gateway.md)).

On shutdown the server first stops accepting streams, so a new one answers `503` with `Retry-After: 5`. Every open stream
then receives one final event at once, not on the next tick, and ends:

```text
event: server
data: {"state":"shuttingDown"}
```

## Design

```text
state changes --> the root collects events
                    |
                    v
   once a second: group by event name, serialize once
                    |
                    v
   every stream of the root gets the same bytes
```

A root is keyed by a string such as `room:5`, `match:12`, `spectate:8` or `diagnostics:all`. The first stream creates it
and the last stream to leave removes it with its buffer. The hub bundles and serializes on a one-second timer driven by
`TimeProvider`. Each tick drains the root's buffer, writes one frame per event name in the order the names first
appeared, and offers the same byte array to every stream. A frame's `id` is the last id of its events. The snapshot of a
root is built once per tick and shared by the streams that open within it. The diagnostics roots are the one kind that
asks a source for a sample on each tick instead of waiting for events.

Streams are fed by the events of the object they follow (room, match, spectated session), never by re-reading the object
on a timer. A state change publishes its event while the object holds its lock, so a subscriber never sees an older
state after a newer one.

Each stream has a queue of eight ready chunks. A stream whose queue stays full for three ticks in a row is closed instead
of slowing the root for everyone else, and the client reconnects for a fresh snapshot. A stream whose session has closed
ends at the next tick. Every chunk written counts as activity for the user's API session.

## Invariants

- Every live route uses the one hub; there is no second streaming mechanism.
- The first event of a stream is a complete snapshot, and later bundles are relative to it.
- A bundle is serialized once and shared by every stream of its root.
- A root exists while it has a stream and disappears with its last stream.
- A slow stream is cut off and never delays the root or other streams.
- No stream carries chat history or any replayable history; the server stores none.

## Related code

- [`SseHub.cs`](../../../src/Basil.Host.Rest/Sse/SseHub.cs): roots, bundling, queues, shutdown announcement
- [`SseResult.cs`](../../../src/Basil.Host.Rest/Sse/SseResult.cs): writing one stream and releasing it
- [`MatchRoutes.cs`](../../../src/Basil.Host.Rest/Sse/MatchRoutes.cs), [`SpectateRoutes.cs`](../../../src/Basil.Host.Rest/Sse/SpectateRoutes.cs), [`DiagnosticsRoutes.cs`](../../../src/Basil.Host.Rest/Sse/DiagnosticsRoutes.cs), [`RoomRoutes.cs`](../../../src/Basil.Host.Rest/Routes/RoomRoutes.cs): the live roots
- [`RoomLiveFeeds.cs`](../../../src/Basil.Host.Rest/Sse/RoomLiveFeeds.cs), [`MatchLiveFeeds.cs`](../../../src/Basil.Host.Rest/Sse/MatchLiveFeeds.cs): the events that feed room and match streams
- [`RestPipeline.cs`](../../../src/Basil.Host.Rest/Http/RestPipeline.cs): the `503` while stopping
- [`ApiOverview.md`](../../../src/Basil.Host.Rest/Http/ApiOverview.md): the client-facing stream rules
- [Multiplayer](../multiplayer/multiplayer.md): the room and match state the streams follow
