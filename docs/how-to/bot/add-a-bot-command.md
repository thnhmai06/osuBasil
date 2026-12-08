# Add a bot command

Audience: Developers

Use this page when BasilBot needs a new chat command, or an existing command needs a new reply. BasilBot is a server
feature: a command is an entry point that acts on objects through the typist's own session, and the bot only replies. How
the bot works is in [BasilBot](../../explanation/bot/basilbot.md). Check that the command is in scope in
[What Basil is](../../explanation/servers/what-basil-is.md) first, because a bancho.py command is not in scope merely because
it exists upstream.

## Where commands live

The command catalog is `src/Basil.Application.Bot/Commands/CommandCatalog.cs`. It lists each command with its path, its usage
and the `BotReply` member that summarizes it, and the same catalog feeds `!help`, `!mp help` and the generated
BasilBot reference at `/docs/bot/`. The handlers are in `src/Basil.Infrastructure.Bot/Handlers/Commands/`: `ChatCommands`
reads the line, tokenizes it with `CommandLine`, and routes the first word to `MpCommands`, `ChannelCommands`,
`SilenceCommands` or one of its own handlers. One message is one command, and a line is not split on `;` or `&&`.

The prefix a command starts with is the setting `bot.commandPrefix`, which an operator can change at once, so no command
code writes `!` itself. A private message to BasilBot is a command with or without the prefix.

## Add the command

1. Add a `BotReply` member for each text the command says, with its default wording and argument names in the `[Reply]`
   attribute: a usage line, a success, and each refusal that has a reply of its own. Add one more member for the one-line
   summary shown by `!help`. All user-visible text is a member of `BotReply`, never a literal in a handler.
   [Write documentation](../development/write-documentation.md#replies-users-read) has the rules for replies.
2. Add the command to `CommandCatalog.All` with its path, its usage and the summary member. This one entry puts it into
   `!help` and into `/docs/bot/`.
3. Add the handler method. Take a `CommandContext`, which carries the typist's `Session` as `Actor`, the channel, and the
   `Reply` helpers. Check the arguments and answer the usage reply when they are wrong, then send a message that carries
   `context.Actor` through `ISender`, or call the object through `object.ScopeTo(context.Actor)`. Answer from the outcome.
4. Route the first word to the handler in `ChatCommands.ExecuteSingleAsync`, or the second word in the `!mp` handler for a
   room command.
5. Map a refusal to a reply. A room operation's outcome maps through `MpReplies`, which turns a `RoomActionResult` or
   `LobbyResult` into a `BotReply` member. A new outcome member needs its mapping there.

A key that is missing from `Data/Localizations/bot.json` falls back to the default wording of its member, so the new reply
works without editing the shipped file.

## Rules for every command

- The command runs with the typist's privileges, never the bot's. A bot message never goes through a privilege check of its
  own, and the check is the object's `ScopeTo(actor)`. The console is the only entry point that skips checks, and a chat
  command typed at the console still uses the typist's privileges.
- A reply to a refusal with `Denied` does not name the privileges that were lacking. It may name the role that can act.
- Authorize before you look up. A command that resolves a name before it knows the typist may act tells an unauthorized
  caller which names exist. The silence command shows the order: check the arguments, check the typist, then resolve the
  name. A refusal is identical whether or not the target exists.
- A command runs on the bounded queue of `CommandWorker`, not inside the event lane, so it may wait for a lookup. The queue
  holds 256 commands, at most 4 per user, and cancels a command after 30 seconds. A dropped or cancelled command is logged.
  A notification handler of the bot is still quick, and slow work goes to the same queue.
- A room countdown belongs to BasilBot, not to the room. The countdown messages start and cancel it, and the room's events
  cancel it. A reaction to a room, round or anticheat event, such as an announcement, is a handler in
  `src/Basil.Infrastructure.Bot/Handlers/` that implements `INotificationHandler<TEvent>` for one event type.
- A command that acts on a room uses the room's own operation through `room.ScopeTo(by)`. It never re-implements a rule.
- A slot is numbered 1 to 16 in the command, the same as everywhere except on the osu! wire.

## Check

- Build the solution and open `/docs/bot/` on the `api.` host. The new command appears with its usage and its summary, and
  `!help` in the osu! client lists it.
- Type the command as a player without the privilege and as one with it. The first gets the refusal reply and the second
  gets the success reply. Type it with wrong arguments and get the usage reply.
- A test references the `BotReply` members and asserts the reply key or the rendered pattern, never today's English text,
  and checks `Denied` for a typist without the privilege (see [Write tests](../development/write-tests.md)).
