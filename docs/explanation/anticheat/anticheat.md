# Anticheat

Audience: Developers

The anticheat module turns the detection flags an osu! client reports into a notice for the people who run the match.
It decides nothing about the player.

## Why

The osu! client carries its own detection: it flags a speed hack, a failed checksum, a flagged file or library, and
similar signs. bancho.py reads those flags to restrict accounts. Basil is built for tournaments, where the people
running a match want to know a sign was raised during it and decide for themselves. So the module reports and stops
there: no ban, no restriction and no stored verdict.

## What it does

Two osu! web endpoints carry flags. The score submission sends the flags with every play, and the `lastfm.php` check
sends them on their own. Each request reports the player's flags to the module before anything else happens to it, so
a submission that is later refused for another reason still reports.

The module keeps only the flags that point to cheating (`ClientFlagsGroups.CheatSigns`). Flags that only describe the
client's environment, such as an incorrect mod value or an open console window, are dropped. When no cheat sign is
left the module does nothing. Otherwise it publishes `AnticheatPlayerFlagged` with the player's session and the signs,
and answers the caller that the flags were not clean. On the `lastfm.php` check the osu! client is then told `-3`; a score submission
ignores the answer.

BasilBot reads the event and announces it by where the player is, with the wording of the `BotReply` members
`AnnounceAnticheatFlagRoom` and `AnnounceAnticheatFlagPm`:

| The player is in | Who is told | How |
| --- | --- | --- |
| A normal room | Everyone in the room | A public message in the room's channel |
| A tournament room | The creator and the referees who are online | A private message to each |
| No open room | Nobody | |

Moderators receive nothing. The message names the player and the signs; for a tournament room it also names the room.

## Not part of the module

The module takes no action: it does not restrict, silence or disconnect the player, and it stores no flag. It does no
multi-account or hardware detection and keeps no verified state. A play is not rejected because of its flags; whether a
score stands is for the people running the match.

## Design

`IAnticheatReporter` is the single producer of anticheat events. Its one method filters the flags and publishes the
event; it is the explicit exception to the rule that a service does not publish. The `ReportClientFlags` message wraps
it for the host, and the announcer is a Mediator listener in the bot module, so the module itself knows nothing of
rooms or chat. The announcer reads the room of the flagged player when the event arrives.

## Invariants

- Only cheat signs raise an event; a clean report raises none.
- The module has one producer and one consumer.
- A flag never changes an account, a score or a room.
- Moderators are never notified through the module.

## Related code

- [`ClientFlags.cs`](../../../src/Basil.Domain/Client/ClientFlags.cs): the flags and the `CheatSigns` group
- [`IAnticheatReporter.cs`](../../../src/Basil.Application.Anticheat/Services/IAnticheatReporter.cs): the reporter contract
- [`AnticheatReporter.cs`](../../../src/Basil.Infrastructure.Anticheat/Services/AnticheatReporter.cs): filters the flags and publishes
- [`AnticheatEvents.cs`](../../../src/Basil.Application.Anticheat/Objects/Events/AnticheatEvents.cs): `AnticheatPlayerFlagged`
- [`AnticheatAnnouncer.cs`](../../../src/Basil.Infrastructure.Bot/Handlers/AnticheatAnnouncer.cs): who is told and how
- [`OsuWebRoutes.cs`](../../../src/Basil.Host.Stable/Web/OsuWebRoutes.cs): the two endpoints that report flags
