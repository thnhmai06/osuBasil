# Chat

Audience: Developers

This page explains how chat works in Basil: the kinds of channel, who may join, read and write in each, how silence,
blocks and friends-only settings change that, and what the osu! client and an IRC client each see. Read it before you
touch channels, messages or a transport's chat handling. The silence itself is described in
[Identity and privileges](../users/identity-and-privileges.md); BasilBot, which lives in chat, is in
[BasilBot](../bot/basilbot.md).

## Why

Chat reaches Basil over two transports that differ a lot: the osu! client speaks packets and has its own ideas about
channels (`#multiplayer`, `#spectator`, private message tabs), while IRC speaks lines and numerics. If each transport owned
its rules, a silenced player could still talk on one of them and a private room would leak on the other. Basil keeps one
channel model in Application. A transport turns a line or a packet into a message to a channel and writes out what the
channel publishes; every rule about who may do what sits in the channel.

## Channels

A channel is a set of connected sessions plus the rule for who may read and who may write. There are four kinds.

| Kind | Name | Who reads | Who writes |
| --- | --- | --- | --- |
| General | Stored name such as `#osu` | Users whose privileges include the channel's read mask | Users whose privileges include its write mask |
| Room | `#mp_<match id>` for a tournament room, `#mp_r<room number>` for a normal room | Whoever may view the room | Whoever may chat in the room |
| Spectator | `#spec_<host user id>` | The spectated osu! client and its spectators | The same people |
| Private message | The recipient's own name, without `#` | Connections of the recipient (not a tourney client) | Anyone who passes the checks below |

A general channel is stored and edited by a `Moderator`. Its read and write masks are sets of privileges, an empty mask
lets everyone through, and a set mask needs every bit it names. A channel can join its users automatically when they sign
in, and can be unlisted, which hides it from everyone except a `Moderator`. A server starts with three: `#osu` (everyone,
automatic), `#announce` (everyone reads, `Moderator` writes, automatic) and `#lobby` (everyone, joined by choice).
Changing a channel's masks removes the members who can no longer read it, and deleting it removes everyone.

The room channels follow [Multiplayer](../multiplayer/multiplayer.md). A tournament room's channel is named by its match
id, which is also what an IRC user types; a normal room's channel is internal and only the osu! client reaches it, as
`#multiplayer`, so it is never joinable from IRC. When a player leaves a room they leave the channel too, except the
creator and the referees, who stay while the room lives. A room that turns private removes the members who can no longer
read it. The spectator channel is joined by the spectated player and by each osu! spectator as they arrive; it does not exist on
IRC, and an HTTP API spectator takes no part in it.

### The ends of a channel

An API session is no chat presence: it holds a token, never a channel membership. A session that signs in again replaces
its older sibling of the same type in a channel only when the older one is gone. Every channel event belongs to the
channel, never to a user, so a user's several sessions are one member from the others' point of view. Joining announces
the first session of a user, and a user who goes offline is announced once to everyone who shared a channel with them,
however many channels that was.

## Posting

A post is a message to one channel. The rules apply in this order, and the first that fails answers.

1. The channel is closed or unknown: the post is refused as not found or closed.
2. The sender lacks `Player` as an effective privilege: `Denied`.
3. In a channel other than a private message, the sender is not a member: `NotMember`.
4. The sender is silenced: `Silenced`.
5. The channel does not let the sender write: `AccessDenied`.
6. For a private message, the recipient's settings and silence apply, below.

The text must not be empty, and may hold no control character other than tab and line breaks; either breaks a rule of the
domain and is an error, not an outcome. A text longer than 2000 characters is cut and the message is marked as cut. The osu! host cuts a message from the game
client to 450 characters before it gets here, and an IRC line is bounded by its own length. A
message can be a notice or an action (what `/me` sends). Chat keeps no history: a message is delivered to who is in the
channel when it is posted and then forgotten.

### Silence

A silence stops chat and nothing else. A silenced account cannot post to any channel or private message, and others cannot
send it private messages. The osu! client is told the silence started, so its own chat box greys out; IRC gets the numeric
`404` with the text of `IrcReply.Silenced`. Silence is judged against the clock when a message arrives, so nothing needs to
end it.

### Private messages

A private message is posted to the recipient's own channel, which exists while the recipient is online. A message to an
offline user is not kept. A sender who is not a `Moderator` is refused with `Blocked` when the recipient blocks the sender,
or when the recipient accepts messages from friends only and the sender is not a friend. A `Moderator` can message anyone.
A silenced recipient refuses with `TargetSilenced`, except BasilBot, which is never silenced. A recipient with an away
message answers the sender with it, once per message and never to a notice. A tournament client has no private message
channel at all.

The osu! client shows `Blocked` as the message that the other player's DMs are blocked, and `TargetSilenced` as its own
notice that the target is silenced. IRC answers `404` with `IrcReply.DmBlocked` or `IrcReply.TargetSilenced`.

## What each transport sees

The osu! client names a channel by what it types. `#multiplayer` means its own room and `#spectator` means the channel of
the player it spectates or of its own spectators; a name that begins with `#mp_` and a number is a tournament room, and any
other name is a general channel. The client lists the general channels it may read and the tournament rooms it takes part
in. The client leaves the room and spectator channels by itself, together with the match or the host.

IRC works the same way underneath with its own names. A user joins a general channel or a tournament room channel the room
lets them read, and writes under the same rules. `#spec_` names do not exist on IRC, a normal room's channel name never
resolves, and a nick names a private message. A user can only message a nick that is online. The HTTP API manages general
channels and announcements but never sends or receives chat.

BasilBot is an account like any other with one `Stable` and one `Irc` session that no client presents. Its replies are
messages from it, with no actor, and are therefore never read as commands again. See [BasilBot](../bot/basilbot.md).

## Invariants

- Only a general channel is stored; every other channel exists while its owner does.
- An API session never joins a channel.
- A silenced account posts nowhere, whatever the channel allows.
- Whoever lacks `Player` posts nowhere.
- A `Moderator` passes blocks and friends-only settings; nobody else does.
- A transport never decides who may read or write; the channel does.
- Chat keeps no history and a private message to an offline user is dropped.

## Related code

- [`Channel.cs`](../../../src/Basil.Application.Chat/Objects/Channel.cs): joining, parting and the posting rules
- [`GeneralChannel.cs`](../../../src/Basil.Application.Chat/Objects/GeneralChannel.cs): the stored channel and its masks
- [`RoomChannel.cs`](../../../src/Basil.Application.Chat/Objects/RoomChannel.cs): the channel of a room
- [`PmChannel.cs`](../../../src/Basil.Application.Chat/Objects/PmChannel.cs): private messages
- [`SpectatorChannel.cs`](../../../src/Basil.Application.Chat/Objects/SpectatorChannel.cs): the channel of a spectated player
- [`ScopedChannel.cs`](../../../src/Basil.Application.Chat/Capabilities/ScopedChannel.cs): the capability to join, part and post
- [`ChannelDirectory.cs`](../../../src/Basil.Application.Chat/Registry/ChannelDirectory.cs): finding and listing channels
- [`ChannelJoinResult.cs`](../../../src/Basil.Application.Chat/Objects/ChannelJoinResult.cs): the outcomes
- [`Message.cs`](../../../src/Basil.Domain/Chat/Message.cs): message validity and length
- [`RoomChannelRules.cs`](../../../src/Basil.Domain/Chat/RoomChannelRules.cs): room channel names
- [`GeneralChannelRecord.cs`](../../../src/Basil.Domain/Chat/GeneralChannelRecord.cs): channel names and masks
- [`PacketHandlers.Chat.cs`](../../../src/Basil.Host.Stable/Packets/PacketHandlers.Chat.cs): the osu! client's side
- [`IrcCommands.Messaging.cs`](../../../src/Basil.Host.Irc/Commands/IrcCommands.Messaging.cs): the IRC side
