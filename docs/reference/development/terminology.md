# Terminology

Audience: Developers

This page lists the terms the documentation and the code use for the same thing, and the names to avoid. Use the term in
the first column everywhere: in pages, XML comments, route descriptions, replies and test names. When a technical
identifier has an official name in the code, use that name and do not invent a new one. Behaviour is explained in the
pages each row links to.

## Product and clients

| Term | Meaning | Avoid |
| --- | --- | --- |
| Basil | This server. | the bancho, the backend, osuBasil in prose |
| BasilBot | The chat entry point of the server, bound to user id 1. See [BasilBot](../../explanation/bot/basilbot.md). | the bot account, the console user |
| osu! stable client | The osu! (stable) game client that players run. | osu!, the game, the client alone when another client is meant |
| osu! (stable) protocol | The wire the osu! stable client speaks. See [osu! stable wire](../servers/osu-stable-wire.md). | bancho protocol |
| osu! lazer | The other osu! client. Basil does not support it. | osu!lazer, lazer client |
| osu!tourney client | The tournament build of the osu! stable client, which signs in as a `StableTourney` session. | tourney, the tournament client |
| API | The HTTP API on the `api.` host. Its reference is generated, see [Generated references](../servers/generated-references.md). | REST API, web API |
| Menu Icon | The clickable image on the osu! main menu. | menu banner (that is a different, dated item), menu logo |

## People and accounts

| Term | Meaning | Avoid |
| --- | --- | --- |
| player | An account that plays, or the `Player` privilege. | user when a player in a room is meant |
| user | An account as the system stores it (`UserRecord`) or as the live `User` object. | member, profile |
| privilege | A flag of `UserPrivileges`. Always `Privilege`, never `Priv`, in code, documentation, tests and new APIs. See [Privileges](../users/privileges.md). | `Priv`, permission, right |
| staff account | An account that holds `Moderator`, `Developer`, `Tournament` or `Owner`. | admin |
| silence | A time-limited ban on chatting, imposed by a moderator. | mute |
| actor | The `Session` that carries a message and on whose privileges a check runs. See [Identity and privileges](../../explanation/users/identity-and-privileges.md). | caller object, requester, principal |
| session | One sign-in on one connection: one token, one row in `sessions`. Its types are `Stable`, `StableTourney`, `Irc` and `Api`. See [Sessions](../../explanation/sessions/sessions.md). | connection, client |
| operator session | The session the console uses, the one entry point that skips privilege checks. | root session, admin session |

## Multiplayer

| Term | Meaning | Avoid |
| --- | --- | --- |
| room | The live multiplayer lobby entry. A room is `Normal` or `Tournament` for its whole life (`RoomKind`). | lobby (the `Lobby` is the registry of rooms), game, multi |
| normal room | A room opened from the osu! client, to play together. It has no creator and no referees, and its host is its manager. | casual room, public room |
| tournament room | A room opened with `!mp make`, `!mp makeprivate` or the API by an account with `Tournament`. | tourney room, match room |
| match | The record of a tournament room and what was played in it, identified by a `MatchId`. A match is not a room. | game, lobby |
| `MatchId` | The number of a tournament room's match, never reused. It names the room on every surface a user sees. | room id for a tournament room |
| `RoomId` | The number of a room on the osu! wire, reused after the room closes. Only a normal room is named by it. | match id for a normal room |
| round | One play of a beatmap in a match. | map, game |
| creator | The account that opened a tournament room. It is remembered on the match and ranks above referees. | owner of the room, admin |
| referee | An account the creator or `Tournament` added to manage a tournament room. | ref in prose, moderator |
| host | The player who holds the osu! client's host controls in a room. In a normal room the host is its manager. | leader |
| manager | Whoever may manage a room, as `Room.Managers` computes. | operator |
| viewer | Someone outside a room who may still read it. | audience, spectator |
| spectator | A player watching another player's play. | viewer |
| slot | One of the 16 places of a room. Slots are numbered 1 to 16 everywhere except on the osu! wire, which numbers from 0. | seat in prose, 0-based slot |
| match report | The record of a tournament match that survives the room. | match history |

## Beatmaps and scores

| Term | Meaning | Avoid |
| --- | --- | --- |
| beatmap | One difficulty, identified by the MD5 of its `.osu`. | map in prose, difficulty |
| beatmapset | A group of beatmaps stored as one `.osz` archive. | mapset, set, song |
| star rating | The difficulty value of a beatmap for a mode and a mod combination. | stars, SR |
| pp | Performance points, calculated by the server and display-only. A score's pp is `null` until calculated. | PP, performance |
| score | One submitted play, a record of its player. | result |
| `ContentReference` | The canonical reference to an asset, either a relative path under `Data/` or an absolute http/https address. | path, uri |

## Code vocabulary

| Term | Meaning | Avoid |
| --- | --- | --- |
| module | One slice of the business: a pair `Basil.Application.<Module>` and `Basil.Infrastructure.<Module>`. See [Project graph](project-graph.md). | feature, service, component |
| Domain record | The stored value of an object, named `XRecord`, with its plain value `XData`. | model, entity, DTO |
| object | An Application type that owns state, invariants and behaviour (`User`, `Session`, `Room`). | entity, aggregate |
| registry | What keeps live objects in RAM, named `XRegistry`. | cache, manager |
| repository | The port to durable records, `IXxxRepository`. | DAO, store as a type name |
| storage | The port to files, `I{Owner}{Thing}Storage`. | file service |
| capability | A `Scoped*` readonly struct: an object's behaviour as one session may use it. | cap, wrapper, proxy |
| outcome | The enum an operation answers when it can be refused. `Denied = 0`, `Ok = 1`. | result code, error code (that is the API's wire code) |
| business refusal | A valid request the rules do not allow, answered as an outcome. | failure, error |
| business error | Data that breaks a domain rule, thrown as an exception defined in Domain or Application. | validation error |
| message | A Mediator request that carries the actor. | command object, DTO |
| event | A record published through `IEventPublisher<T>`, named `{Group}{Subject}{PastTenseVerb}`. | notification when the record is meant |
| lane | A category of events with its own reader: `Chat`, `Presence`, `Multiplayer`, `General`. | queue, channel |
| host | One of `Basil.Host.Stable`, `.Irc`, `.Rest`, `.Cli`: a transport project. In a room, see the host above. | server, controller |
| Gateway | The admission guard, `Basil.Gateway`. | rate limiter, middleware |
| work class | The kind of work a request declares to the Gateway: `Interactive`, `Listing`, `Upload`, `Live`, `Asset`, `Poll`, `Scores`. | tier |

## Names for the same concept

One concept has one name in every model, parameter, event and API. The moment something happened is `Timestamp`. A span
is `StartedAt` and `EndedAt`, and a future window is `StartsAt` and `EndsAt`. A stored record's lifecycle is `CreatedAt`,
`UpdatedAt` and `DeletedAt`. The caller of an operation is `actor`. Do not introduce `OccurredAt`, `When`, `Since` or
`LoginTime`.

## Related pages

- [Architecture](../../explanation/development/architecture.md)
- [Design application code](../../how-to/development/design-application-code.md)
- [Write documentation](../../how-to/development/write-documentation.md)
