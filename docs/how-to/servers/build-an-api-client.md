# Build an API client

Audience: Operators

Use this page when you write a tool that calls Basil's HTTP API: an overlay, a results bot, a dashboard or a script. It
covers what every tool needs, which is signing in, reading the answers, staying inside the limits and following a room
or a match live. The routes themselves are not repeated here. They are in the generated reference at `/docs/api/` on your
server's `api.` host ([Generated references](../../reference/servers/generated-references.md)), which lists every route with its answers and
errors.

## Give the tool an account

A tool is an ordinary user. There are no API keys, no OAuth and no delegation: the tool signs in with an account of its
own, and it may do what that account's privileges allow and nothing else. Create the account for it, and give it only
the privileges the tool needs, for instance `Tournament` for a tool that opens rooms
([Manage staff privileges](../users/manage-staff-privileges.md)). A command that BasilBot runs for a player runs with the
player's privileges, and a tool that wants the same power signs in as someone who has it.

## Sign in

Every route needs a bearer token except the sign-in. Sign in with the account's name and password and keep the token:

```bash
curl -s https://api.basil.local/v1/auth/login -H "Content-Type: application/json" \
  -d '{"username":"results-bot","password":"<password>"}'
```

The answer's `data` holds `token`, `userId`, `sessionId` and `expiresAt`. The token is shown only here and is never stored
in readable form by the server, so a lost token means signing in again. Send it with every later call:

```http
Authorization: Bearer <token>
```

`GET /v1/auth/session` tells which user a token belongs to, and `POST /v1/auth/logout` ends the session. Every call counts
as activity: a session that has been silent for 8 hours expires, and an open stream keeps it alive. Signing in again opens
a new session without ending the old one, so a tool may hold several. Changing the account's password closes its
sessions. Too many wrong passwords from one address lock the pair of address and account out for a while.

## Read the answers

Every JSON answer has the same envelope: `success`, `code`, `message`, `data`, `meta`, `errors` and `timestamp`. The
`code` is the HTTP status. A route that returns nothing answers `200` with `data: null`, a created resource answers `201`
and work accepted for later answers `202`. Files, images and streams are not wrapped. A list takes `offset` and `limit`
(25 by default, 100 at most), and its `meta` has `offset`, `limit` and `hasNext`. The total is never reported.

Values keep one form everywhere. Numbers are numbers, an enum is a camelCase string, a set of flags such as privileges is
an array of names, and a country is a lowercase two-letter code. `PUT` replaces and needs every required field, and `PATCH`
changes only the fields it sends.

A failure carries a stable camelCase code in `errors.code`. Branch on the status and that code and never on `message`,
which is a sentence for people. A refusal for a missing privilege is `403` `privilegeDenied` and does not say which
privilege is missing. `401` means the token is missing, expired or revoked; `404` means the thing does not exist or the
caller may not see it; `409` means the state does not allow it now; `422` means the input breaks a rule. Each route lists
its own codes in the reference.

## Stay inside the limits

Each account has allowances per minute for changes, for reads, for uploads and for open streams, and a `Tournament`
account has larger ones than a `Player`. The allowances and what they cover are in
[Gateway](../../explanation/servers/gateway.md), and their values are the `rateLimits` settings in
[Configuration](../../reference/servers/configuration.md). A call over its allowance answers `429` with the code
`rateLimited`. A server that is overloaded or has too much of one kind of work answers `503` with the code `busy`. Both
carry a `Retry-After` header with the seconds to wait, and a client that obeys it recovers on its own. A stopping server
answers `503` `shuttingDown` with `Retry-After: 5`.

Back off on `429` and `503`, spread polling out, and prefer a stream to polling a room or a match.

## Follow a room or a match

`GET /v1/rooms/{id}` and `GET /v1/matches/{id}` answer with Server-Sent Events (`text/event-stream`) while the room is
open. Both need a token and show only what the same account could read as JSON. A normal room has no match and no
stream, so both routes answer `404`.

```bash
curl -N https://api.basil.local/v1/rooms/12 -H "Authorization: Bearer $TOKEN"
```

The first event is `snapshot`, the full current state. After it, at most one event a second carries what changed in that
second, oldest first, in an array: apply the items in order. A second with nothing to report sends the comment
`: keep-alive`. Every frame carries `retry: 3000`, which asks a disconnected client to wait three seconds before it
reconnects. An `id` appears only where the items have one and is a position in this connection, not a lasting sequence.
The server never resumes a stream, so a reconnect starts with a new snapshot.

A client that reads too slowly is disconnected, and should reconnect. When the server stops, every stream gets a last
`server` event whose data is `{"state":"shuttingDown"}` and ends. An account may keep only so many streams open at once,
and a stream over the limit answers `429` before it starts. A finished match sends its snapshot and closes. There is no
WebSocket, and there is no chat stream: chat is not available over the API, and a tool that needs it signs in over IRC
([Connect an IRC client](../chat/connect-irc-client.md)).

The reasons for the design are in [Server-Sent Events](../../explanation/servers/sse.md).

## Check

A call to `GET /v1/auth/session` with the token answers `200` and names the account. `GET /health` on the same host
answers without a token and tells whether the server is `healthy` or `shedding`. A test loop that goes over an
allowance gets `429` with the `Retry-After` header your client must honour.
