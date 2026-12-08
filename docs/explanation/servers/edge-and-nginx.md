# Edge and nginx

Audience: Operators

In every Basil deployment an nginx server stands between the Internet and Basil. This page explains what that nginx does,
which host names and ports it serves, which limits it applies, and what Basil trusts from it. Read it before you change the
nginx configuration, put another proxy in front of it, or wonder why a request was refused before Basil saw it. The design
behind the split, written for developers, is in [Edge](edge.md).

## Why Basil has an edge

Some rules are about the network: who the peer is, how fast it sends, how large a body it announces, how many connections it
holds open. Others are about the user: who signed in, what they may do, how much of the server's capacity their kind of work
may take. Basil decides the second kind. nginx decides the first, because it is built for it and because it sees the
network before Basil does. The split means Basil carries no certificate and no per-address rule, and you can tune the edge
without touching the server.

## What nginx does

The Compose stack runs the official `nginx` image with the files in `docker/nginx/`: `nginx.conf` (the server), `proxy.conf`
(what every forwarded request shares), `real-ip.conf` (where the client address comes from) and `certs/` (the shipped
certificate). Only nginx publishes ports; Basil's own HTTP port `8080` and IRC port `6667` are reachable inside the Compose
network only.

| Port | Serves |
| --- | --- |
| `80` | Redirects every request to HTTPS. |
| `443` | The HTTP hosts of the server, over TLS. |
| `6697` | IRC, over TLS, passed on to Basil as plain TCP. |

nginx answers every host name below the domain on port `443`, and Basil picks what to do by the first label of the name:
`c`, `ce`, `c4`, `c5` and `c6` for the osu! client's bancho connection, `osu` for its web endpoints, `a` for avatars, `b` for
beatmap thumbnails and previews, `assets` for menu images and covers, and `api` for the HTTP API, the documentation and
`/health`. IRC clients connect to `irc.<domain>`. All of these names must resolve to the server and be covered by the
certificate; [Configure HTTPS](../../how-to/servers/configure-https.md) lists them.

### TLS

nginx holds the certificate and the key, ends TLS for the HTTP hosts and for IRC, and speaks TLS 1.2 and 1.3. The osu!
client insists on HTTPS, and IRC is offered over TLS only. HSTS is off in the shipped file, because its certificate is
self-signed, and is one commented line away.

### Limits per address

nginx knows the address of every peer, so every per-address limit is its job. A request or connection over a limit is
refused with status `429`, and Basil never sees it.

| Limit | Applies to | Value |
| --- | --- | --- |
| Request rate | the `api`, `a`, `assets` and `b` hosts, per address | 20 per second, with a burst of 40 |
| Sign-in and registration | `/v1/auth/login` and `/users`, per address | 5 per minute, with a burst of 5 |
| Open connections | HTTP, per address | 200 |
| Open connections | IRC, per address | 100 |

The bancho hosts have a connection limit and no request rate on purpose: the osu! client polls them many times a second,
and the poll is limited per session inside Basil instead. Players behind one shared address, such as a school or an event
network, share these limits, so raise them in `docker/nginx/nginx.conf` for a tournament venue.

### Sizes and timeouts

nginx refuses a request whose declared `Content-Length` is above the ceiling of its route, before Basil reads a byte. The
default ceiling is 1 MB. The routes that take uploads raise it: 100 MB for beatmapset archives, 10 MB for screenshots, score
submissions and menu images, and 5 MB for avatars. Basil applies the exact limits of each kind of upload from its own
settings (the `uploads` category), so the numbers in nginx are only the outer wall and must stay at or above them. A client
has 10 seconds to send its headers and 30 seconds between reads of its body.

Live streams, which are the Server-Sent Events of rooms, matches, diagnostics and spectating, are passed through without
buffering and with an hour-long read timeout. IRC connections may stay silent for as long as Basil allows, so the proxy
timeout of the IRC port is a little above it.

### Stored files

Basil still checks whether a caller may read a file, but nginx sends the bytes. Basil answers with a header that names an
internal nginx location, `/_files/Data/` or `/_files/Cache/`, and nginx streams the file from the `Data` and `Cache`
folders, which it mounts read-only. This lets nginx serve ranges and large files efficiently. A file that is not in those
folders, such as the default avatar shipped inside the program, Basil sends itself. If you run Basil without nginx, leave
`Basil:Server:Files:AccelPrefix` empty and Basil sends every file.

## What Basil trusts from nginx

nginx tells Basil who the client is by headers: the address in `X-Real-IP`, the scheme in `X-Forwarded-Proto`, and the
country in `CF-IPCountry` when it knows one. Basil believes these only from addresses listed in
`Basil:Server:TrustedProxies`, which the Compose file sets to the Compose network. From any other peer it deletes them, so
a client that reached Basil without going through nginx cannot name its own address. If you add another proxy in front of
nginx, or run nginx on another machine, add its address range to `TrustedProxies`.

IRC carries the client address in a PROXY protocol header, which nginx writes first. Basil reads it only from a trusted
peer and closes without a reply any IRC connection that does not begin with a valid header. This is why a client cannot
reach Basil's IRC port directly, and why a connection that nginx accepts and Basil drops at once points at
`TrustedProxies`.

## Behind Cloudflare

Cloudflare can sit in front of nginx for the HTTP hosts. nginx then reads the real address from the header Cloudflare
sets, and only for requests that arrive from Cloudflare's published ranges, using the alternative real-ip file in
`docker/nginx/cloudflare.conf`. IRC cannot go through Cloudflare, so the `irc.<domain>` record stays DNS only.

## Design

A request to an HTTP host passes nginx, which checks the per-address limits and the declared size, then goes to Basil,
which decides by the first label of the host name which transport answers. An IRC connection passes the `stream` block of
nginx, which ends TLS and prepends the PROXY header, and the IRC host reads that header before anything else. The
operator tunes the edge by editing the files in `docker/nginx/` and recreating the `nginx` container, with no change to the
server.

## Invariants

- Basil terminates no TLS and holds no certificate.
- Every per-address limit is nginx's. Basil's limits are per signed-in user, per account or for the capacity of the server.
- A forwarded address, country or scheme is believed only from `Basil:Server:TrustedProxies`.
- Only nginx's ports are published, and Basil's HTTP and IRC ports are reachable inside the deployment network only.
- A change to the edge never needs a change to Basil, except an address to add to `TrustedProxies`.

## Related code

- [`docker/nginx/nginx.conf`](../../../docker/nginx/nginx.conf), [`proxy.conf`](../../../docker/nginx/proxy.conf),
  [`real-ip.conf`](../../../docker/nginx/real-ip.conf), [`cloudflare.conf`](../../../docker/nginx/cloudflare.conf): the edge
- [`docker-compose.yml`](../../../docker-compose.yml): the stack and the settings it passes to Basil
- [`TrustedProxiesMiddleware.cs`](../../../src/Basil/Http/TrustedProxiesMiddleware.cs): trusting the nginx peer
- [Edge](edge.md), [Gateway](gateway.md) and [Hosts](hosts.md): the developer view
