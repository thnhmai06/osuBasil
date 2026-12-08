# Use BasilBot

Audience: Operators

Use this page to learn what BasilBot does on your server, where its commands work and what to tell players and staff
about it. The commands, with their syntax and what each one is for, are listed by your running server at `/docs/bot/`
([Generated references](../../reference/servers/generated-references.md)), and `!help` lists them in chat. For why the bot
works the way it does, see [BasilBot](../../explanation/bot/basilbot.md).

## What it does

BasilBot speaks for the server in chat. It is a fixed account that shows as online to the osu! client and to IRC,
and nobody can sign in as it. It answers commands: some are for everyone, such as `!help`, `!roll`, `!where` and `!faq`,
and some belong to staff, such as `!silence` and `!unsilence`, `!channel` for the general channels, and the `!mp`
commands that open and run rooms. It also speaks in a room's channel when something happens that the players should hear:
a round ended, the scores arrived, a countdown reached zero, an empty room will close soon, a play carries a cheat sign.

The bot has no authority of its own. A command runs with the privileges of the person who typed it, the same as when
that person does the thing through the API or the osu! client. A referee who types `!mp kick` is allowed because a
referee may kick; a spectator who types it is refused. A refusal does not say which privilege is missing, and the bot
checks it before it looks up the user or room you named, so a refused person learns nothing about what exists.

## Where commands work

A message is a command when it starts with the command prefix, or when it is a private message to BasilBot, which needs no
prefix. The prefix is the `bot.commandPrefix` setting, `!` by default. Players type commands in any chat channel they can
write in, in the osu! client or in an IRC client, or privately to the bot. A notice is never a command, and
neither are the bot's own messages.

One message is one command. There is no `;` or `&&`, so to run two commands, send two messages. Words are separated by
spaces, and double quotes keep a name with spaces in one word.

A room command acts on the room whose channel you typed it in, so type it in the room's channel: `#multiplayer` in the
osu! client, or `#mp_<match id>` in IRC. There is no remote control of a room from outside. Only `!mp make`, `!mp makeprivate`
and `!mp join` work outside a room's channel, and they are refused inside one. `!mp help` is answered privately anywhere.
When an answer would be noise for the others or holds a secret, the bot answers privately: the reply to `!mp make` carries
the room's password and goes only to the person who typed it.

Commands wait in one queue, in order. A person who already has four waiting gets their new command dropped, a full queue of
256 drops any further command, and a command that takes more than 30 seconds is cancelled. These limits keep one noisy channel from
holding back the matches in other rooms.

## What it does not do

BasilBot has no performance point commands, no `!pool`, no scrim engine, no `!mp force`, no `!alert` or `!addpriv`, no
`!reconnect`, `!changename` or `!apikey`, and no clan commands. Those belong to other servers, or to tools you build on the
HTTP API. Do not read the bot's reply text from a script and expect it to stay the same: a server owner can reword every
reply ([Reword replies](reword-replies.md)). A tool that needs a stable result uses the API.

## Run commands from the console

In the Chat tab of the dashboard, what you send goes out as BasilBot, and the server reads it as a command with the
console's authority, which skips every privilege check. The bot's own announcements are never read as commands.

## Check

Send `!help` to BasilBot in a private message. It answers with the list of commands, and `!mp help` lists the room
commands. If it stays silent, the bot may have dropped the command because the queue was full, or the person was silenced.
