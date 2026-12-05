# IRC wire

Audience: Developers

This page lists the parts of the IRC server that the generated IRC guide does not cover: the transport behind nginx, the
registration rules, the `005` tokens, what each capability does, the line limits, the channel rules, presence and the
timers. The commands, their one-line summaries, the capability names and a connection example are in the generated IRC
guide at `/docs/irc/`, and this page does not repeat them. Where this page and an IRC specification
([Modern IRC](https://modern.ircdocs.horse/), [IRCv3](https://ircv3.net/irc/)) differ, this page is the contract. The
values come from `Basil.Host.Irc` and `Basil.Protocol.Irc`, and the design is in [Hosts](../../explanation/servers/hosts.md).

## Transport

Clients connect to `irc.<domain>:6697` over TLS. nginx ends TLS and hands Basil plain TCP on `Basil:Server:Irc:Port`
(internal, `6667` by default, never published) behind a PROXY protocol version 1 header that carries the real client
address. Basil closes, without a reply, every connection that does not come from a trusted proxy
(`Basil:Server:TrustedProxies`) and open with a valid header within five seconds. There is no IRCv3 `sts` and no SASL
`EXTERNAL`. See [Edge](../../explanation/servers/edge.md).

## Identity

A nickname is the account's user name with spaces written as `_`. It cannot be changed: `NICK` after registration is
answered `462`. Nicknames compare case-insensitively with ASCII case folding (`CASEMAPPING=ascii`). The mask of every
user is `nick!nick@<domain>`, and the real address of a client appears in no line, not in `WHO`, `WHOIS`, `USERHOST`,
`NAMES` or a prefix. The credential is the account password. Each sign-in opens a new IRC session that lives as long as
its socket, and a user may hold an osu! connection and several IRC connections at once.

## Registration

Registration completes when `NICK`, `USER` (with its four parameters), a credential and the end of the capability
negotiation are all present; a negotiation that never started counts as ended. Before that, every command except `CAP`,
`PASS`, `NICK`, `USER`, `AUTHENTICATE`, `PING`, `PONG` and `QUIT` is answered `451`.

| Credential | Rule |
| --- | --- |
| `PASS <password>` | `NICK` names the account, compared case-insensitively, and the password must be its password. |
| SASL `PLAIN` | `authcid` is the user name and the password is the account password. After a wrong pair the answer is `904`. When `NICK` differs from the account's nickname, the server sends a `NICK` line to rename the client before the welcome. |

A registration that ends without a valid credential, with a wrong password, an unknown or deleted account, a locked-out
account, or an account that already has an IRC session in use, is answered `464` and the connection is closed with
`ERROR`. An account holds one IRC session at a time: once that session has been silent for 10 seconds, a new sign-in ends
it and takes its place. The login-failure limits of the [Gateway](../../explanation/servers/gateway.md) apply.

On success the server sends `001` to `004`, `005` and the message of the day when one is set (`375`, `372` lines, `376`),
then the client receives `JOIN`, topic and `NAMES` for each channel set to auto-join. The `MOTD` command answers `422`
when no message is set. After registration `PASS`, `USER` and a second `NICK` are `462`, and a second `AUTHENTICATE` is
`907`. `AUTHENTICATE *` aborts with `906`.

`005` announces `CASEMAPPING=ascii`, `CHANTYPES=#`, `PREFIX=(ov)@+`, `CHANMODES=,,,`, `NETWORK=Basil`, `NICKLEN=15`,
`MODES=1`, `MAXTARGETS=1` and `LINELEN=512`.

## Capabilities

`CAP LS 302` shows `sasl=PLAIN`; a lower version shows the bare name. `CAP REQ` accepts every offered capability, and a
name prefixed with `-` turns one off. A request with any unknown capability is refused as a whole with `NAK`. `invite-notify`,
`batch`, `labeled-response` and `chathistory` are not offered.

| Capability | Behaviour |
| --- | --- |
| `cap-notify` | accepted with `CAP LS 302` |
| `sasl` | `AUTHENTICATE PLAIN`, then the base64 of `authzid NUL authcid NUL password` in chunks of at most 400 characters; `900` and `903` on success, `904` on failure |
| `server-time` | relayed messages carry `time=` in UTC with millisecond precision |
| `message-tags` | clients may send tags; the server relays none of them and has no `TAGMSG` |
| `account-tag` | relayed messages carry `account=<user name>` |
| `account-notify` | accepted; an account never changes during a connection, so `ACCOUNT` is never sent |
| `away-notify` | `AWAY` from an IRC client is relayed to the IRC clients that share a channel; an away message set from the osu! client is not relayed |
| `extended-join` | `JOIN` carries the account and the real name |
| `multi-prefix` | `NAMES` and `WHO` list every status prefix of a member, not only the highest |
| `userhost-in-names` | `NAMES` lists `nick!user@host` |
| `echo-message` | the sender receives its own `PRIVMSG` and `NOTICE` back |
| `standard-replies` | an error the server raises on its own, such as flood control, is a `FAIL` line and otherwise a `NOTICE` |

## Lines and messages

A line may carry up to 8191 bytes of tags and 512 bytes of body. A longer line, or a body over 512 bytes, is answered
`417` and dropped, so a chat message from IRC is bounded by the line; the osu! client's own limit of 450 characters does
not apply here. A message may
hold line breaks that a line cannot, so every message the server delivers (chat, BasilBot replies, away replies) is split
at line breaks into one `PRIVMSG` or `NOTICE` per non-empty line, and a line longer than 400 bytes is split further
without cutting a character. A client that does not read what it is sent is disconnected once more than 4096 lines or about a million
characters wait for it.

Answers to a message to a channel or a nickname:

| Situation | Answer |
| --- | --- |
| the message is accepted | nothing extra |
| the channel is closed or does not exist, or the target is a `#spec_` channel | `403` |
| the nickname is unknown | `401` |
| no recipient, or empty text | `411`, `412` |
| the sender is not in the channel, may not write in it, is blocked by the target, is silenced, or the target is silenced | `404` with a text that names the reason |
| the sender has no `Player` privilege | `404`, "You are not allowed to chat" |
| the chat rate limit is used up | `FAIL PRIVMSG RATE_LIMITED` with `standard-replies`, otherwise a `NOTICE`; the message is dropped |
| the system refuses the text, for instance for control characters | `400` |

A private message to a user whose away message is set also gives the sender `301`.

## Channels

| Channel | IRC name | Rules |
| --- | --- | --- |
| General | the configured name, such as `#osu` | read and write access come from the privileges set on the channel |
| Room | `#mp_<match id>` | tournament rooms only; opens and closes with the room |
| Spectator | `#spec_<user id>` | never joinable from IRC: `473` on `JOIN` |
| Private message | the nickname, no `#` | a message to a nickname goes to the private-message channel of that user, shared by every connection of the user |

A normal room's channel is internal and cannot be joined from IRC. `JOIN` of an unknown or closed channel is `403`, of a
channel the connection may not read `473`, and joining a channel the connection is already in does nothing. `PART` from a
channel the connection is not in is `442`. The status prefix `@` marks the manager role of a channel and `+` the speaker
role, computed per channel and never granted by IRC; `NAMES` and `WHO` show only the highest unless `multi-prefix` is on.
Who holds each role is in [Chat](../../explanation/chat/chat.md).

Nothing is managed through IRC. `KICK` and `INVITE` are `482` (`403` for an unknown channel), `TOPIC #c :text` and any
`MODE` change or list query other than `MODE #c` and `MODE #c b` are `482`, `MODE <own nick>` answers `221 +`, another
nickname `502`, and `TOPIC #c` answers `331` or `332` for a channel the client is in. There are no user modes and
nobody is made an operator. Channels are managed through the HTTP API or by messaging BasilBot.

## Presence

A channel member in the system is a connection, so a user with an osu! connection and an IRC connection is two members of
`#osu`. IRC clients see the user, not the connection:

```text
a connection joins a channel
  the user already has another connection in it   no line for other clients
  otherwise                                        JOIN to the channel's IRC members

a connection leaves a channel
  the user keeps another connection in it          nothing
  the user is still online elsewhere               PART to the channel's IRC members
  the user went offline                            nothing here, one QUIT instead

a user goes offline
  one QUIT to every IRC client that shared a channel with the user
```

A client never receives both `PART` and `QUIT` for one disconnect. A connection that the system removes from a channel
(the channel closed, or its read privileges were raised) receives a `KICK` from the server. The joining connection always
receives its own `JOIN`, the topic and `NAMES`.

## Timers and limits

| What | Value |
| --- | --- |
| PROXY header | within 5 seconds of the connection, else closed silently |
| Registration | 60 seconds after the connection opens, and every two minutes after, the server checks the connection: it closes one that has not registered and sends `PING` to one that has |
| Silence | any received line counts as activity; a session silent for 300 seconds expires and its socket closes |
| Replacement | a new sign-in replaces an IRC session of the same account silent for 10 seconds |
| nginx | `proxy_timeout` stays above the 300 seconds of silence |
| Line rate | each line counts against the user's actions allowance; over it, the client gets a `NOTICE` and the connection is closed. A line refused for load gets a `NOTICE` and is dropped |

The server keeps no chat history, so there is no `chathistory`.

On shutdown the server refuses new connections, sends every client a `NOTICE`, then `ERROR :Closing Link: <domain> (Server
shutting down)`, and closes the socket. The wording of every reply is in `Data/Localizations/irc.json`.
