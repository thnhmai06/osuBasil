# Generated references

Audience: Operators

A running server writes the reference of three of its surfaces itself, so the reference always matches the version you run.
This page says what each one contains and where to find it. The Markdown pages of this documentation do not copy them: they
explain why and how, and the generated pages say exactly what a route or a command accepts.

## Where they are

Every running server publishes them on its `api.` host, and the same pages are published on
[GitHub Pages](https://thnhmai06.github.io/osuBasil/). The address
`https://api.<domain>/docs/` lists the three references, and `https://api.<domain>/` redirects to it. None of them needs a
sign-in.

| Reference | Address | Contains |
| --- | --- | --- |
| HTTP API | `/docs/api/` | Every route under `/v1` as an interactive reference: its summary, description, parameters, request and response shapes, the answers it can give with their error codes, and whether it needs a token. It opens with an introduction that explains signing in, the token, and the envelope every JSON answer has. The machine-readable OpenAPI document is at `/openapi/v1.json`. |
| BasilBot commands | `/docs/bot/` | The chat commands of BasilBot. It is written from the command catalog of the running server, so it lists the commands that exist in this version. |
| IRC server | `/docs/irc/` | How an IRC client connects (TLS on port `6697`), how it signs in, the capabilities it can ask for, and the commands the IRC server supports. |

The GitHub Pages copy follows the `main` branch and shows `your-domain` in place of the example domain, so it can differ
from the version you run. Prefer the pages of your own server.

## What has no generated reference

The routes that the osu! stable client calls on the `c`, `ce`, `c4`, `c5`, `c6`, `osu`, `a`, `b` and `assets` hosts are not
in the HTTP reference, because they follow the client's fixed protocol and not Basil's own API. They are described in
[osu! stable wire](osu-stable-wire.md). The console commands are in [Console commands](console-commands.md), and the
settings in [Configuration](configuration.md).

## Related

[Build an API client](../../how-to/servers/build-an-api-client.md) uses the HTTP reference to write a tool that signs in
and calls the API. [Use BasilBot](../../how-to/bot/use-basilbot.md) and
[Connect an IRC client](../../how-to/chat/connect-irc-client.md) are the guides for the other two.
