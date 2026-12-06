# Reword replies

Audience: Operators

Use this page to change what BasilBot or the IRC server says: a reply that is too curt, a message in your language, or a
house style for a tournament. The words are in two files that you edit, and the server picks up your change without a
restart. The reasons the wording is kept apart from the code are in [BasilBot](../../explanation/bot/basilbot.md).

## Where the files are

The wording is in `Data/Localizations/`: `bot.json` for BasilBot and `irc.json` for the IRC server. With the Docker setup of
[Deploy with Docker](../servers/deploy-with-docker.md) they are `docker-data/Data/Localizations/bot.json` and
`docker-data/Data/Localizations/irc.json`. The server copies each file with every default in it when the file is missing,
and never overwrites one you changed. Next to them are `bot.schema.json` and `irc.schema.json`, which an editor uses to
check your edits. Each reply has a description there that says when the reply is used and names its placeholders.

The texts the osu! client itself shows, such as "User already logged in.", are not in these files and cannot be reworded.

## Change a reply

Each file is a JSON object that maps the name of a reply to its text. Find the reply, change the text and keep the name:

```json
{
	"AnnounceRoundAborted": "The round was aborted by a referee.",
	"MpCreatedMatch": "Room #{room} {name} is open. Channel: {channel}. Invite: osump://{wire}/{password}"
}
```

A text may use placeholders in curly braces, such as `{room}` or `{player}`. A reply accepts only the placeholders its
description in the schema file lists, and you may leave some out, but you cannot add one that the reply does not have.
The format is ICU MessageFormat, so a text can also choose a form by a value. The default of `MpCreatedMatch` adds
` (private)` only when the room is private:

```text
{privacy, select, private { (private)} other {}}
```

In this format an apostrophe is written twice (`''`) and a literal brace needs quoting. The `!help` lines are replies like
any other, for example `BotHelpRoll` and `MpHelpMods`.

Every BasilBot reply may also use `{prefix}`, which BasilBot fills with the `bot.commandPrefix` setting, such as
`Usage: {prefix}mp private [on|off]`. The default wording uses it wherever it names a command, so changing the prefix
changes those replies too. The IRC replies have no `{prefix}`.

## When it takes effect

The server watches both files. About half a second after you save one, it reads it again, and the next reply uses the new
wording. You do not restart anything. A reply you leave out keeps its default, so you can keep only the lines you changed.

A mistake never silences the bot. A file that is not valid JSON is ignored, and the server keeps the last wording it read.
A name the server does not know, a value that is not a string, and a text that cannot be filled in are each skipped on their own,
and that one reply uses its default. The server logs each of them, in the [logs](../../reference/servers/logs.md).

## Check

Trigger the reply and read it. For example, type `!roll` in a channel, or `!mp help` to BasilBot in a private message. If
the old wording still appears, look in the log for a line that says the file or the reply was dropped, and fix the JSON or the
placeholder it names.
