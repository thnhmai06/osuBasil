# BasilBot

Audience: Developers

BasilBot is the voice of the server in chat: it answers commands, announces what happens in rooms and runs room
countdowns. This page explains what it is, how a command runs with the authority of whoever typed it, where its wording
comes from, and how announcements and countdowns work. The commands themselves are listed by a running server at
`/docs/bot/` and are not repeated here; operators use them through [Use BasilBot](../../how-to/bot/use-basilbot.md), and a
developer adds one with [Add a bot command](../../how-to/bot/add-a-bot-command.md).

## Why

A tournament needs a referee's tools inside the chat window the referee already has open, and the players in a room need
to hear that a round ended or a countdown reached zero. Putting those in a separate tool would mean a second sign-in, a
second set of permissions and one more thing to run. BasilBot makes chat itself the entry point: a command typed in a room
channel is a request to the server from the person who typed it, with that person's privileges.

## What it is

BasilBot is a fixed account (user id 1) with one `Stable` and one `Irc` session that no client presents; the account is
described in [Identity and privileges](../users/identity-and-privileges.md). Its messages are posted without an actor, which
is how the bot recognizes and ignores its own words. The module sits at the top of the module graph: it uses the others and
nothing uses it.

BasilBot never owns authority. It does not hold a room, it is not a referee, and nothing it does is allowed because it is
the bot. Chat commands, announcements and countdowns are in scope because they are the way chat reaches the server (see
[What Basil is](../servers/what-basil-is.md)); features that need more are clients built on the HTTP API.

## How a command runs

A message is a command when it starts with the prefix of the setting `bot.commandPrefix` (`!` by default), or when it is a
private message to BasilBot, which needs no prefix. An operator changes the prefix at once in the settings. A notice is
never a command. Ordinary chatter is ignored without cost.

One chat message is one command. The text after the prefix is split into words, a pair of double quotes keeps spaces in one
word, and `\"` and `\\` are escapes. There is no `;` or `&&`: the whole message is one invocation, so a second command
needs a second message.

A command is queued for the one command worker, which runs them in order, drops a user's new command when four of theirs
are waiting or the queue of 256 is full, and cancels a command that takes longer than 30 seconds. That keeps one noisy
channel from holding every other room's commands back.

### With the typist's privileges

The command runs on the session of the person who typed it, and every operation it performs goes through the same
capability a transport would use, such as `room.ScopeTo(typist)`. The bot adds no rule of its own and holds no privilege
for itself. A referee who types `!mp kick` is allowed because a referee may kick; a spectator who types it is `Denied`. A
`Moderator` silences with `!silence` for the same reason an HTTP call would be allowed. The reply to a refusal does not say
which privilege is missing.

Two details follow from this. The authority check comes before anything the command names is looked up, so a refused
typist learns nothing about whether the user or room they named exists. A room command acts on the room whose channel it
was typed in, so it needs a room channel (`#multiplayer` in the osu! client, `#mp_<match id>` elsewhere); only the commands
that open or enter a room (`!mp make`, `!mp makeprivate`, `!mp join`) work outside one, and they refuse inside a room
channel. The one exception to "the typist's privileges" is the console: the operator speaks as BasilBot there, and its
messages run as commands with the console's authority, the one entry point that skips privilege checks.

A command answers where it was typed, or privately, to the typist's connections, when the answer would be noise or holds
a secret: the creation reply of a tournament room carries its password and goes only to the typist.

## Replies

Everything BasilBot says is a member of the enum `BotReply`, each with a default wording and the names of its arguments.
`MpReplies` maps the outcome of an `!mp` command onto a member. The code reads a reply through `IReplies<BotReply>` and
never writes a literal into a handler, which keeps the wording a contract: changing a reply is a deliberate change of the
member and of the tests that name it.

An operator rewords the replies in `Data/Localizations/bot.json`. The server writes the file with every default when it is
missing and reads it again when it changes. A value is an ICU message with named arguments. A key the server does not know,
a value that is not text and a text that cannot be filled in are logged and skipped, and the default is used for that reply
alone. [Reword replies](../../how-to/bot/reword-replies.md) walks through it. IRC owns its own replies the same way
(`IrcReply`, `irc.json`).

## Announcements

The bot speaks in a room channel when something happens that the players should hear. It says that a round ended and how
long it waits for scores, that the scores arrived or whose are missing, that a round was aborted, that a round started with
nobody to play it, and that a closing room has a new player. A closing warning goes to the room and, privately, to the
creator and referees who are online. The announcement of a decided round is made only for a round that was announced as
ended, so a round nobody finished stays silent. A suspicious score is announced as described in
[Anticheat](../anticheat/anticheat.md).

Announcements are reactions to the events a room publishes (see [Multiplayer](../multiplayer/multiplayer.md)); they never
change a room.

## Countdowns

A countdown is a timer the bot runs for a room. `!mp timer` runs one that only announces its end, `!mp start` with seconds
runs one that starts the round when it reaches zero, and `!mp aborttimer` cancels either. A countdown lasts from 1 second
to 1 hour. The bot announces it when it starts and at 60, 30, 10 and 5 seconds before the end, and a round-starting one
also at each of the last four seconds.

A room has one countdown: starting another replaces it and says so. A round-starting countdown starts the round with the
session of whoever started it, so the same rules apply when it fires as when they typed the command: if that session is
gone, the countdown is cancelled instead. Any of these ends a countdown: the abort command, a round starting or being
aborted, the room closing, or a settings change that alters what the round plays, which cancels only a round-starting one.

## Invariants

- The bot adds no authority: a command is allowed exactly when the typist would be allowed.
- One message is one command.
- The bot's own messages are never read as commands.
- The authority check precedes any lookup of what the command names.
- Every word the bot says is a `BotReply`, and a bad entry in `bot.json` never silences a reply.
- A room has at most one countdown.

## Related code

- [`ChatHandler.cs`](../../../src/Basil.Infrastructure.Bot/Handlers/ChatHandler.cs): which messages are commands
- [`ChatCommands.cs`](../../../src/Basil.Infrastructure.Bot/Handlers/Commands/ChatCommands.cs): the prefix and the command dispatch
- [`CommandLine.cs`](../../../src/Basil.Infrastructure.Bot/Handlers/Commands/CommandLine.cs): splitting one command into words
- [`MpCommands.cs`](../../../src/Basil.Infrastructure.Bot/Handlers/Commands/Mp/MpCommands.cs): room commands and their authority check
- [`CommandWorker.cs`](../../../src/Basil.Infrastructure.Bot/Workers/CommandWorker.cs): the command queue
- [`CommandCatalog.cs`](../../../src/Basil.Application.Bot/Commands/CommandCatalog.cs): the command list behind help and `/docs/bot/`
- [`BotReply.cs`](../../../src/Basil.Application.Bot/Replies/BotReply.cs): every reply with its default wording
- [`MpReplies.cs`](../../../src/Basil.Application.Bot/Commands/MpReplies.cs): outcomes to replies
- [`ReplyCatalog.cs`](../../../src/Basil.Infrastructure.Shared/Replies/ReplyCatalog.cs): reading the localization file
- [`RoomCountdowns.cs`](../../../src/Basil.Infrastructure.Bot/Workers/RoomCountdowns.cs): countdown timers
- [`RoomCountdown.cs`](../../../src/Basil.Application.Bot/Objects/RoomCountdown.cs): countdown limits
- [`RoomAnnouncements.cs`](../../../src/Basil.Infrastructure.Bot/Services/RoomAnnouncements.cs): speaking in a room
- [`BasilBot.cs`](../../../src/Basil.Domain/Users/BasilBot.cs): the reserved id
