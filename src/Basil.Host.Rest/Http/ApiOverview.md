The HTTP API of Basil. Every route is under `/v1`. Each route below lists the answers it can give, error codes included.

## Authentication

A call acts for the signed-in user and may do what that user's privileges allow. Sign in with `POST /v1/auth/login`; the answer carries a token, shown only there. Send it with every call:

```http
Authorization: Bearer <token>
```

Every route needs a token except the sign-in, which is marked **Public**. `GET /v1/auth/session` tells which user the token belongs to, and `POST /v1/auth/logout` ends the session. `/v1/me` and `/v1/sessions` redirect with `307` to the same route under your own user.

```bash
TOKEN=$(curl -s https://api.example.com/v1/auth/login -H "Content-Type: application/json" \
  -d '{"username":"admin","password":"change-me"}' | python3 -c 'import json,sys; print(json.load(sys.stdin)["data"]["token"])')
curl -s https://api.example.com/v1/channels -H "Authorization: Bearer $TOKEN"
```

## Envelope

Every JSON answer, success or failure, has the same shape:

```json
{
  "success": true,
  "code": 200,
  "message": "Retrieval successful",
  "data": { "id": 123, "name": "PlayerOne" },
  "meta": null,
  "errors": null,
  "timestamp": "2026-01-01T00:00:00Z"
}
```

| Field | Meaning |
| --- | --- |
| `success` | `true` when `code` is below `400`. |
| `code` | The HTTP status of the answer. |
| `message` | A sentence for people; do not branch on it. |
| `data` | What the route returns; `null` when it returns nothing. |
| `meta` | Paging of a list; `null` otherwise. |
| `errors` | `{ "code": "..." }` on a failure; `null` otherwise. |
| `timestamp` | When the server answered. |

An action that returns nothing answers `200` with `data: null`. A created resource answers `201`, and work accepted to finish later answers `202`. Files, images and streams are not wrapped.

## Errors

A failure carries a stable camelCase code in `errors.code`. Branch on the status and that code, never on `message`.

```json
{
  "success": false,
  "code": 409,
  "message": "That user is not in the room.",
  "data": null,
  "meta": null,
  "errors": { "code": "notInRoom" },
  "timestamp": "2026-01-01T00:00:00Z"
}
```

Each route lists every code it can answer, by status, with an example. The statuses mean:

| Status | Meaning |
| --- | --- |
| `400` | A parameter or the body cannot be read. |
| `401` | The token is missing, expired or revoked, or the sign-in is wrong. |
| `403` | The caller lacks a privilege or a role (`privilegeDenied`; the answer does not say which), or the rules refuse the caller. |
| `404` | The thing does not exist, or the caller may not see it. |
| `409` | The state of the system does not allow it now. |
| `410` | The room or channel is closed. |
| `413` | The body is larger than the route allows. |
| `422` | The input breaks a rule; `message` names the field when one is at fault. |
| `429` | Too many requests or open streams; wait the seconds in `Retry-After`. |
| `500` | An unexpected failure; the answer carries no detail. |
| `503` | The server is busy or stopping; wait the seconds in `Retry-After`. |

## Values

- Numbers are JSON numbers; a number sent as a string is refused.
- An enum is a camelCase string, for example `"status": "loved"`.
- A set of flags (privileges, mods) is an array of names, for example `["player", "supporter"]`, in answers and requests.
- A country is a lowercase two-letter code, for example `"vn"`.
- A reference to a user, beatmap or other object carries what is needed to show it, not only its id.
- `PUT` replaces and needs every required field; `PATCH` changes only the fields sent.

## Paging

A list takes `offset` (default `0`) and `limit` (default `25`, at most `100`). Its `meta` is `{ "offset", "limit", "hasNext" }`; `hasNext` says whether more items follow. The total is not reported.

## Live streams

Routes marked **Stream** answer with Server-Sent Events (`text/event-stream`). Each route lists its events.

```text
event: snapshot
retry: 3000
data: {...}

event: bundle
id: 12
retry: 3000
data: [{...}, {...}]
```

- The first event is the full current state. After it, at most one event a second carries what changed in that second, oldest first; apply the items in order. Data is up to about one second old.
- A second with no change sends the comment `: keep-alive`.
- `id` appears only where the items have one. It is a position in this connection, not a lasting sequence.
- `retry: 3000` asks a disconnected client to wait three seconds before it reconnects.
- A client that falls behind is disconnected; reconnect to get a fresh first event.
- When the server stops, every stream gets a last `server` event, `{"state":"shuttingDown"}`, and ends.
- A refusal before the stream starts is a normal JSON answer.

There is no WebSocket and no chat stream.

## Guides

The chat commands of BasilBot and the IRC server are described at [`/docs/`](/docs/).
