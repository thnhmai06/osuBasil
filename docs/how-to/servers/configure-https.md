# Configure HTTPS

Audience: Operators

Use this page to put your own certificate on a Basil server, to renew it, to run behind Cloudflare, and to generate a
certificate for a private network. Basil holds no certificate and speaks no TLS: nginx ends it for the HTTP hosts on port
`443` and for IRC on port `6697`. Why the server is built that way is in
[Edge and nginx](../../explanation/servers/edge-and-nginx.md).

## What the certificate must cover

The osu! stable client requires HTTPS, so the certificate must name the domain and every host name below it that the
server answers on:

```text
<domain>
c.<domain>
ce.<domain>
c4.<domain>
c5.<domain>
c6.<domain>
osu.<domain>
b.<domain>
a.<domain>
api.<domain>
assets.<domain>
irc.<domain>
```

The names must be Subject Alternative Names. A certificate for `localhost` or for the main domain alone does not work. A
wildcard certificate for `<domain>` and `*.<domain>` from a public authority covers all of them, and the players need to
install nothing.

A self-signed certificate must also declare `basicConstraints` with `CA:TRUE`, because the trust store of a Linux client
only accepts certificate authorities. Every client of a server with a self-signed certificate has to trust it by hand.

## Use your own certificate

nginx reads two files, `/etc/nginx/certs/basil.local.crt` and `/etc/nginx/certs/basil.local.key`, for both the HTTP hosts
and IRC. They are the shipped certificate for `basil.local`, whose private key is public, so replace them before the
server is reachable from the Internet.

1. Put your certificate chain (the certificate first, then the intermediates) and its private key on the server. The key
   must not be protected by a passphrase.
2. Mount them over the two paths. A file named `docker-compose.override.yml` next to `docker-compose.yml` is read
   automatically and keeps the checkout clean for updates:

   ```yaml
   services:
     nginx:
       volumes:
         - /path/to/fullchain.pem:/etc/nginx/certs/basil.local.crt:ro
         - /path/to/privkey.pem:/etc/nginx/certs/basil.local.key:ro
   ```

3. Recreate nginx.

   ```bash
   docker compose up -d nginx
   ```

Basil needs no change and no restart, because the certificate is nginx's. The shipped `server_name` lines in
`docker/nginx/nginx.conf` name `basil.local`, but both server blocks are the default servers of their ports, so nginx
answers whatever name arrives and the certificate is what has to match your domain.

Once a trusted certificate is in place, turn on HSTS by removing the `#` from the `Strict-Transport-Security` line in
`docker/nginx/nginx.conf` and recreating nginx. It is off by default because the shipped certificate is self-signed.

## Renew the certificate

Basil has no ACME client, so you obtain and renew the certificate yourself, with certbot or any other tool. When the
files at the mounted paths change, make nginx read them again without a restart:

```bash
docker compose exec nginx nginx -s reload
```

Run it from your renewal tool's post-renewal hook. Clients connected over IRC stay connected; new connections get the new
certificate.

## IRC over TLS

IRC is TLS only, on port `6697`. nginx ends the TLS with the same certificate, which therefore has to cover
`irc.<domain>`, and passes plain TCP to Basil's internal port behind a PROXY protocol header that carries the real client
address. Basil closes every IRC connection that does not open with that header from a trusted proxy, so there is no plain
path from outside even if the internal port were published by mistake. A tool that can only speak plain IRC cannot
connect. [Connect an IRC client](../chat/connect-irc-client.md) is the page for the players.

## Behind Cloudflare

Cloudflare can proxy the HTTP records of the server. By default nginx takes the client address from the peer, which
behind Cloudflare would be a Cloudflare address. To read the real address and the country instead, mount
`docker/nginx/cloudflare.conf` over the real-ip file:

```yaml
services:
  nginx:
    volumes:
      - ./docker/nginx/cloudflare.conf:/etc/nginx/real-ip.conf:ro
```

nginx then takes the address from `CF-Connecting-IP` for requests that come from the Cloudflare ranges listed in the file
and passes the country from `CF-IPCountry` on to Basil. Compare the ranges with the list at
`https://www.cloudflare.com/ips/` from time to time and update the file when Cloudflare changes them.

Keep the `irc.<domain>` record DNS only (grey cloud), because Cloudflare does not carry IRC and the IRC clients connect to
nginx directly. For the same reason a Cloudflare Origin CA certificate cannot serve IRC, since IRC clients do not trust it.

## Make a certificate for a private network

For a server that only a LAN reaches, a self-signed certificate is enough. Replace `basil.local` with your domain and run
this where OpenSSL is installed:

```bash
domain="basil.local"

openssl req -new -x509 -days 365 -nodes \
  -out basil-cert.pem \
  -keyout basil-key.pem \
  -subj "/CN=$domain" \
  -addext "basicConstraints=critical,CA:TRUE" \
  -addext "subjectAltName=DNS:$domain,DNS:c.$domain,DNS:ce.$domain,DNS:c4.$domain,DNS:c5.$domain,DNS:c6.$domain,DNS:osu.$domain,DNS:b.$domain,DNS:a.$domain,DNS:api.$domain,DNS:assets.$domain,DNS:irc.$domain"
```

Mount `basil-cert.pem` and `basil-key.pem` as described above, then trust the certificate on every client machine:

```bash
# Debian and Ubuntu
sudo cp basil-cert.pem /usr/local/share/ca-certificates/basil.crt
sudo update-ca-certificates

# Arch
sudo cp basil-cert.pem /etc/ca-certificates/trust-source/anchors/basil.crt
sudo update-ca-trust extract

# macOS
security add-trusted-cert -d -r trustRoot -k ~/Library/Keychains/login.keychain basil-cert.pem
```

```powershell
# Windows, in an administrator PowerShell
Import-Certificate -FilePath "basil-cert.pem" -CertStoreLocation "cert:\LocalMachine\Root"
```

[Connect the osu! client](../../tutorials/servers/connect-osu-client.md) covers the rest of the client setup.

## Check

From a machine that trusts the certificate, `curl https://api.<domain>/health` answers without a certificate warning, and
the IRC port accepts a TLS handshake:

```bash
openssl s_client -connect irc.<domain>:6697 -servername irc.<domain> </dev/null
```

The output shows the certificate chain and the names it covers. If nginx does not start after a change, `docker compose
logs nginx` names the cause, most often a file that is missing or unreadable, a key that does not match the certificate,
or a key with a passphrase. If a client reports a certificate error, check that the certificate holds the exact host name
the client uses, that the name resolves to this server, that the client trusts the certificate, and that it has not
expired. [Troubleshoot](troubleshoot.md) has the rest.
