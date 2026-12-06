# Connect an IRC client

Audience: Operators

Use this page to connect an ordinary IRC client, a bot or a bouncer to Basil's chat. An IRC user reads the same
channels as the osu! client, talks to the same players, and gives the same BasilBot commands. The commands and
capabilities the IRC server answers are in the generated IRC reference at `/docs/irc/` on your server
([Generated references](../../reference/servers/generated-references.md)); this page covers the connection itself.

## What every client needs

Four values are enough for any client.

| Setting | Value |
| --- | --- |
| Server | `irc.<domain>`, with the domain of the osu! server |
| Port | `6697`, with TLS on |
| Nickname | The account's username, with spaces written as `_`; case does not matter |
| Password | The account's password, as the server password or as SASL `PLAIN` |

Most clients take the password in the server password field, with the username as the nickname. A client with SASL
chooses `PLAIN` and sends the username as the login. The nickname cannot be changed after you sign in.

The connection is TLS only. A client that can speak only plain IRC on port `6667` cannot connect, because nginx ends TLS
for Basil and plain IRC is not published. The client must trust the server's certificate, and `irc.<domain>` must resolve
to the server like the other names of Basil. For a LAN server with the shipped `basil.local` certificate, give the player
the file `docker/nginx/certs/basil.local.crt` from the repository, and add `irc.basil.local` to the hosts file as
[Connect the osu! client](../../tutorials/servers/connect-osu-client.md) shows. A server with a certificate from a public
authority needs neither.

An account holds one IRC session at a time. While another IRC connection of the account is in use, a new sign-in is
refused; once that connection has been silent for 10 seconds, the new sign-in takes its place. A wrong password, a
nickname that is not the account's, an account that is already connected and a lockout after too many failures are all
answered with the numeric `464` and the connection is closed.

## Example: Irssi

This adds a network that signs in with SASL and trusts the shipped certificate. Replace `yourname` with the username,
with spaces written as `_`, and `yourpassword` with the password.

```text
/network add -sasl_mechanism PLAIN -sasl_username yourname -sasl_password yourpassword Basil
/server add -network Basil -tls -tls_cafile ~/basil.local.crt -auto irc.basil.local 6697
/connect Basil
```

`/save` keeps both. Drop `-tls_cafile` for a certificate from a public authority.

## Example: WeeChat

```text
/server add basil irc.basil.local/6697 -tls -autoconnect
/set irc.server.basil.nicks "yourname"
/set irc.server.basil.sasl_mechanism plain
/set irc.server.basil.sasl_username "yourname"
/set irc.server.basil.sasl_password "yourpassword"
```

With the self-signed certificate, WeeChat refuses the connection until it trusts it. Copy `basil.local.crt` to `tls/CAs.pem`
in WeeChat's configuration folder and run `/tls reload`, or pin the certificate by its fingerprint:

```bash
openssl x509 -in basil.local.crt -noout -fingerprint -sha256
```

Write the fingerprint without colons into `/set irc.server.basil.tls_fingerprint "<fingerprint>"`, then run `/connect basil`.
Other clients, such as HexChat, mIRC or Textual, take the same four values.

## Using chat over IRC

The channels the server marks as automatic are joined for you, and you can join the others you may read. The channel of a
tournament room is `#mp_<match id>`, and you can join it when you are its creator, one of its referees, a player in it, or
hold `Tournament`; anyone may read a public room. The channel of an ordinary room is internal and never resolves on IRC,
and there are no `#spec_` channels.

BasilBot answers private messages and commands in channels, with your own privileges, as in the osu! client. Send
`/msg BasilBot !help` to see the commands, and read [Use BasilBot](../bot/use-basilbot.md) for how they work. Channels,
topics and modes are managed with BasilBot's `!channel` command or through the API. `TOPIC`, `MODE`, `KICK` and `INVITE`
are answered `482`.

The server keeps no chat history, and a private message to someone who is offline is dropped. A silenced account gets `404`
when it writes.

## Check

The client shows the welcome and the auto-joined channels, and your nickname is in `#osu`. At the console, `status`
counts the connection among the IRC connections, and the Sessions tab lists it as an `Irc` session.
