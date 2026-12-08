# osu! stable wire

Audience: Developers

This page lists what the osu! (stable) client sends to Basil and what Basil answers: the host names, the packet framing,
the sign-in, the rules of the poll and every route of the `osu.` host. There is no generated reference for these
endpoints, so this page is their reference. The values come from `Basil.Host.Stable` and `Basil.Protocol.Game.Stable`.
The design of the host is in [Hosts](../../explanation/servers/hosts.md), and the HTTP API for tools is in the generated
reference at `/docs/api/`.

## Hosts

| Host | Serves |
| --- | --- |
| `c.`, `ce.`, `c4.`, `c5.`, `c6.` | the bancho endpoint: `GET /` answers `cho`, `POST /` is the sign-in and the poll |
| `osu.` | the web endpoints below, and screenshots at `/ss/{name}` |
| `a.`, `b.`, `assets.` | avatars, thumbnails and preview clips, and menu images; see [Assets](../../explanation/servers/assets.md) |

Every host is matched on the first label of the host name, and the client reaches all of them through nginx over TLS.
Responses of the bancho hosts have the content type `text/html; charset=UTF-8`.

## Packet framing

A request or response body is zero or more packets, written one after the other:

| Field | Type | Meaning |
| --- | --- | --- |
| Packet id | `uint16` | the packet type |
| Reserved | `uint8` | always `0` |
| Length | `uint32` | the length of the payload in bytes |
| Payload | bytes | the fields of the packet |

An empty response body means no packet was waiting for the connection. The packet ids are the members of
[`ClientPacketType`](../../../src/Basil.Protocol.Game.Stable/Wire/Packets/ClientPacketType.cs) for what the client sends and
[`ServerPacketType`](../../../src/Basil.Protocol.Game.Stable/Wire/Packets/ServerPacketType.cs) for what the server sends;
the layout of each payload is read and written by `PacketReader` and `PacketWriter` in the same project. A packet
layout is a wire contract, and a change to one is covered by the protocol tests.

## Sign-in

A `POST /` without an `osu-token` header is a sign-in. The body is three lines:

```text
<username>
<md5 of the password>
<client version>|<utc offset>|<display city>|<client hash>|<block non-friend messages>
```

The client version is the build string, which names the stream the client belongs to (a tournament client has the
`tourney` stream). The `utc offset` is an integer, `display city` and `block non-friend messages` are `0` or `1`, and the
client hash is five fields separated by `:` (path hash, network adapters, adapters hash, uninstall hash, disk signature
hash) and ending with a `:`. A body that does not have this shape is answered like any failed sign-in.

On success the response has the header `cho-token`, whose value is the session token, and a body with these packets in
order: protocol version (`19`), user id, privileges, the silence length when the account is silenced, the message of the
day when one is set, the friend list, the channel list with its end marker, the main-menu icon, and the presence and stats
of every user online. Packets queued for the session are appended.

On failure the `cho-token` header is `no` and the body is an optional notification packet followed by a user-id packet
whose value is a negative reason. `-1` is used for a wrong or locked-out sign-in and for an account already online or not
allowed to use the tournament client, and `-5` for a body that cannot be read or a server that is stopping. The texts are
constants in `StableReplies`.

## Polling

Every request after sign-in carries the header `osu-token` with the session token. The body is the packets the client
has, and the response holds the packets queued for the connection. A token that names no open session, as after a
restart, is answered with the `Restart` packet (`RestartServer`), which makes the client sign in again.

The packets of a request are handled in order. A body that is malformed ends the handling quietly. A packet type that is
not defined, or that the kind of connection does not handle, is skipped. A handler that throws is logged and the rest of
the batch still runs. A refusal is never an exception: the host answers it with the packet the client expects, or with
nothing.

Before it answers, the poll waits for at most 200 ms for the events its own packets published to be delivered, so a client
sees the result of its action in the same response. Events caused by those events are not awaited, and nothing is awaited
when the poll published nothing. Each connection has an outbox that holds at most 10 000 packets or 4 MiB; a connection
that falls behind further is closed.

A silent session may be replaced by a new sign-in after 10 seconds and expires after 300 seconds. A user has one player
session at a time, and a tournament client may hold several.

## What each kind of connection handles

A player client (`StableSession`) and a tournament client (`TourneySession`) share the logout, stats and presence
requests, the tournament match info and channel join packets, friends, the away message, the direct-message block,
channels, messages and spectating. A tournament client spectates per session, so several tournament clients of one account
watch different players at once, and it ignores `ChangeAction` and `ReceiveUpdates`: its status and presence filter stay
those of the player client. Only the player client sends status, the presence filter, beatmap info, the lobby,
spectator frames and the multiplayer packets.

- A refused host packet (settings, mods, slot lock, host transfer, password, start) and a room name the rules refuse are
  answered with `UpdateMatch`, so the client drops what it changed locally. A refused `CreateMatch` or `JoinMatch` is
  answered with `MatchJoinFail`.
- An invite is the link `[osump://<room id>/<password> <name>]`, with the room's number on the wire. A tournament client receives the password in neither
  `UpdateMatch` nor `MatchStart`.
- `MatchComplete` goes to the players who were in the round and to the observing tournament clients. "Can't spectate"
  goes to the host and all its spectators. A silence sends packet 94 (`UserSilenced`) to every osu! client.
- Slots are numbered 0 to 15 on the wire and 1 to 16 everywhere else. A number the client sends is checked against the
  known values before Application sees it.
- The presence filter (`ReceiveUpdates`, packet 79) has the values `All`, `Friends` and `None`, and defaults to `All`. A
  client receives another user's presence and stats only when its filter includes the user, and always its own.
- The rank in presence and stats is the account's stored rank for the mode the client shows.

## Web endpoints

The `osu.` host serves these routes. A route that needs an account takes a user name and the MD5 of the password in the
query or form (the parameter names are in the table); a wrong pair answers `401`, and failed attempts count against the
sign-in limit. A request over an allowance answers `429` and one refused for load `503`, both with `Retry-After`; the
[Gateway](../../explanation/servers/gateway.md) explains which class each route has.

| Route | Auth | Answers |
| --- | --- | --- |
| `GET /` | none | a redirect to the project page |
| `GET /web/osu-osz2-getscores.php` | `us`, `ha` | the leaderboard of a beatmap: `c` is the beatmap checksum, `m` the mode, `mods` the mods, `v` the list type; class `Scores` |
| `POST /web/osu-submit-modular-selector.php` | form `pass` | the result of a score submission with its charts, or `error: no`; a multipart form with the encrypted score and the replay file `score`; class `Upload` |
| `GET /web/osu-getreplay.php` | `u`, `h` | the replay of the score `c`, as `application/x-osu-replay`, or `404` |
| `POST /web/osu-screenshot.php` | form `u`, `p` | the reference of the stored screenshot, from the file `ss`; class `Upload` |
| `GET /web/osu-getfriends.php` | `u`, `h` | the friend ids, one per line |
| `POST /web/osu-getbeatmapinfo.php` | `u`, `h` | one line per known beatmap of the JSON body `{"Filenames":[...]}` (at most 100), with the player's best grade per mode |
| `GET /web/osu-search.php` | `u`, `h` | an osu!direct listing; class `Listing` |
| `GET /web/osu-search-set.php` | `u`, `h` | the one osu!direct line of the set named by `s`, `b` or `c`, or an empty body; class `Listing` |
| `GET /d/{setId}` | `u`, `h` | the beatmapset as an `.osz` with ranges; a trailing `n` on the id leaves out the video |
| `GET /web/maps/{filename}` | none | the stored `.osu` file of the beatmap; class `Listing` |
| `POST /difficulty-rating` | none | JSON `{"beatmap_id", "mods", "rating"}` with the stars for the mods in the query `b` and `mods`, rounded to two decimals |
| `POST /users` | none | the registration; the form `user[username]`, `user[password]`, and `check` (anything but `0` only checks); `ok`, or a JSON `form_error` with status `400` or `429` |
| `GET /web/osu-getseasonal.php` | none | a JSON array of absolute URLs of the seasonal images |
| `GET /web/lastfm.php` | `us`, `ha` | the client's flag report in `b` (a value starting with `a`); `-3` when the report flags the account, else empty |
| `POST /web/osu-error.php` | none | an empty body; the report is logged when the form comes from an address with an open client |
| `GET /web/osu-getfavourites.php`, `GET /web/osu-addfavourite.php` | `u`, `h` | an empty body: favourites are not stored |
| `GET /web/osu-rate.php` | `u`, `p` | `not ranked` |
| `POST /web/osu-comment.php` | form `u`, `p` | an empty body: comments are not stored |
| `GET /web/bancho_connect.php`, `/web/check-updates.php`, `/web/osu-markasread.php` | none | an empty body |

A score submission and a screenshot are accepted only from an address that has an open osu! session, and the credentials
in the form are still checked ([Edge](../../explanation/servers/edge.md) gives the order an upload is judged).

### Leaderboard

The list type `v` is `0` Local and `1` Top (both the global list), `2` Mods (only scores with the requested mods), `3`
Friends (the player and their friends) and `4` Country. A beatmap the server does not know answers `-1|false`, and a
beatmap whose status has no leaderboard (anything but ranked, approved and loved) answers `<status>|false`. Scores are
ordered by score and never by performance points.

### osu!direct

Any signed-in player may browse and download; the Supporter bit the client receives at sign-in only decides whether the
client shows the browser. `osu-search.php` takes `r` (status), `m` (mode, `-1` for any), `p` (page from 0) and `q` (the
text), and answers 100 sets per page. The first line is the number of results, or `101` when the page is full and more
follow. The status number of a set is the osu!api numbering: pending 0, ranked 1, approved 2, qualified 3, loved 4. Stars
carry two decimals, and every difficulty carries its own mode after `@`.

For `r`, `4` means any status, `0` and `7` ranked, `2` and `5` pending, `3` qualified and `8` loved. The sort tabs the
client sends as `q` (`Newest`, `Top Rated`, `Most Played`) are treated as an empty query.

## Related

- [Hosts](../../explanation/servers/hosts.md): how the Stable host works
- [Sessions](../../explanation/sessions/sessions.md): session types and lifetimes
- [Scores](../../explanation/scores/scores.md): what a submission does
- [`OsuWebRoutes.cs`](../../../src/Basil.Host.Stable/Web/OsuWebRoutes.cs), [`StableRoutes.cs`](../../../src/Basil.Host.Stable/Routes/StableRoutes.cs): the routes
