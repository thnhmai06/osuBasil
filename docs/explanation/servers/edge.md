# Edge

Audience: Developers

Basil never faces the network directly. In every deployment nginx stands in front of it, and Basil serves plain HTTP and
plain IRC on an internal network. This page says which rules belong to nginx and which to Basil, how Basil learns the
real address of a client, and the order in which an upload is judged. The operator's view of the same stack is
[Edge and nginx](edge-and-nginx.md); certificates are in [Configure HTTPS](../../how-to/servers/configure-https.md).

## Why a separate edge

Each layer should do only what the layers inside it cannot know. nginx sees the network: addresses, TLS, the size a
body declares and how fast a peer sends it. Basil sees the user: who signed in, what they may do and how much server
capacity their kind of work may take. Splitting the two means Basil holds no certificate, no per-address rule and no
code whose only purpose is to shield the process from the Internet, and an operator can tune the edge without touching
the server.

## Who does what

| Layer | Does | Does not |
| --- | --- | --- |
| Cloudflare (optional, HTTP only) | DDoS and WAF protection, hides the server address, supplies the client address and country when nginx is configured for it | carry IRC |
| nginx | TLS for every subdomain and for IRC on `6697`; the real client address; per-address request and connection limits; the body size each upload route may declare; header and body timeouts; serves stored files with ranges; no buffering on streams | judge a user, a privilege or the content of a body |
| Composition root `Basil` | Kestrel on plain HTTP and the IRC listener on plain TCP; trusts forwarded information only from listed proxies; a default request body ceiling as a backstop | admission policy, business rules |
| [Gateway](gateway.md) | allows or denies a request by user allowance, server capacity and load | per-address rules |
| [Hosts](hosts.md) | translate the wire into messages and back; hand a stored file to nginx; wrap an unread upload body | business, permission or state rules |
| Application, Domain, Infrastructure | the business, including the check of an upload's content and its write to storage | transport, addresses, TLS |

The per-address request limit of nginx covers the `api`, `a`, `assets` and `b` hosts only. The osu! client polls the
bancho hosts many times a second, so those hosts have a connection limit and no request rate, and the poll is limited
per session by the Gateway instead.

## How a request travels

```text
client --TLS--> nginx --HTTP, or IRC after a PROXY header--> Basil root --> host <--> Gateway
                  |                                                         |
                  +-- reads Data/ and Cache/ read-only                      +--> Mediator --> Application
```

An API call crosses nginx, the root, the Rest host (token to `Session`, then the Gateway), becomes a message and
returns as an envelope. An osu! poll stays open through nginx; the Stable host resolves the `osu-token`. An IRC line
crosses the `stream` block of nginx, which ends TLS and writes the PROXY header; the Irc host reads it once, then parses
lines, asks the Gateway and sends messages.

## The client address

nginx sets `X-Real-IP` to the peer address (behind Cloudflare, to the address Cloudflare reports), `X-Forwarded-Proto`
to the scheme and `CF-IPCountry` to the country when it knows one. Basil believes these headers only when the TCP peer
is in `Basil:Server:TrustedProxies`, which takes addresses and CIDR ranges. For any other peer it deletes every `CF-*`
and `X-Forwarded-*` header, `X-Real-IP` and `X-Country-Code` before the request goes on, so a client that reaches Basil
by a path that skips nginx cannot name its own address. For a trusted peer the scheme of the request becomes the one in
`X-Forwarded-Proto`, so every absolute URL Basil builds uses the scheme the client used.

IRC carries the address in a PROXY protocol version 1 header that nginx writes first. Basil reads it only from a trusted
peer and closes without a reply every connection that does not start with a valid header within five seconds. No
plaintext path from the outside reaches IRC even if its port is published by mistake, which is why IRC is TLS only, on
`6697`. See [IRC wire](../../reference/servers/irc-wire.md).

## Stored files

nginx serves stored files (images, `.osz` archives, beatmap files, audio, video, replays) because it streams them with
ranges better than Basil does. Basil still looks the file up and checks the right to read it. It then answers with the
headers and an `X-Accel-Redirect` that names an internal nginx location, and nginx streams the bytes from the `Data/`
and `Cache/` volumes it mounts read-only. A file that is not on those volumes, such as the default avatar shipped inside
the program, is served by Basil. With `Basil:Server:Files:AccelPrefix` empty, as in a development run without nginx,
Basil serves every file itself.

## Uploads

An upload is judged before its bytes are taken, in this order:

1. nginx refuses a declared `Content-Length` above the route's ceiling and times out a slow body. The Gateway admits the
   request and spends the declared bytes against the user's hourly upload allowance.
2. The host sets the request's body ceiling to the limit of that kind of upload plus a small allowance for the form
   fields, and a minimum data rate. A request that declares no length, or more than the ceiling, is refused without
   reading the body.
3. The owning Application object authorizes the action before the body is read. The operation checks again, because a
   privilege can change during the upload.
4. The host reads the form as a stream through a guard that counts the bytes and checks the first bytes against the
   expected kind (a ZIP archive, an image). A wrong signature, too many bytes or a slow sender cuts the connection. The
   module then validates the content, and its storage writes the bytes once into a temporary file and moves it into
   place atomically.

A refused upload is logged with the caller, address, route, reason and declared size, and nothing is kept. The osu!
client's own uploads (a screenshot, a score with its replay) carry their credentials in the form and cannot be changed,
so Basil takes them only from an address that has an open osu! session and still checks the form credentials.

## Live streams

A stream turns off proxy buffering (`X-Accel-Buffering: no`) and writes something every second, a bundle or a
comment, so it stays under the idle timeouts of nginx and Cloudflare. nginx keeps its IRC `proxy_timeout` above the 300
seconds an IRC session may stay silent. See [Server-Sent Events](sse.md).

## Invariants

- Basil terminates no TLS and holds no certificate.
- Every per-address limit is nginx's. Basil's limits are per signed-in user, per account or for server capacity.
- A forwarded address, country or scheme is believed only from `Basil:Server:TrustedProxies`.
- Only nginx's ports are published; Basil's HTTP and IRC ports are reachable inside the deployment network only.
- The content of an upload is checked by the owning module from one stream, and no part of an uploaded name becomes a
  path.

## Related code

- [`docker/nginx/`](../../../docker/nginx/): the nginx configuration and the default certificate
- [`docker-compose.yml`](../../../docker-compose.yml): the stack and the settings it passes to Basil
- [`TrustedProxiesMiddleware.cs`](../../../src/Basil/Http/TrustedProxiesMiddleware.cs): trusting the nginx peer
- [`KestrelSetup.cs`](../../../src/Basil/Configuration/KestrelSetup.cs): the default body ceiling
- [`ClientAddress.cs`](../../../src/Basil.Host.Shared/Http/ClientAddress.cs): the client address and country
- [`StoredFile.cs`](../../../src/Basil.Host.Shared/Http/StoredFile.cs): handing a stored file to nginx
- [`UploadRequest.cs`](../../../src/Basil.Host.Shared/Http/UploadRequest.cs), [`UploadForm.cs`](../../../src/Basil.Host.Shared/Http/UploadForm.cs),
  [`GuardedUploadStream.cs`](../../../src/Basil.Host.Shared/Http/GuardedUploadStream.cs): the guarded upload read
- [`IrcListener.cs`](../../../src/Basil.Host.Irc/Transport/IrcListener.cs): the PROXY header on IRC
