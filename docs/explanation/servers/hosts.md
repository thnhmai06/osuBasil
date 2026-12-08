# Hosts

Audience: Developers

A host is the part of Basil that speaks one transport. Basil has four: `Basil.Host.Stable` for the osu! (stable) client,
`Basil.Host.Irc` for IRC clients, `Basil.Host.Rest` for the HTTP API and the picture hosts, and `Basil.Host.Cli` for the
terminal dashboard and the console commands. This page explains what a host does and, as important, what it never does,
and how the composition root `Basil` puts the hosts together.

## Why hosts only translate

The transports differ in everything except the business. If each one decided who may do what, a rule would have to be
written four times and would drift. So the rules live in the Application and Domain, and a host only translates between
its wire and the messages of the system. A change to a wire format then touches one Protocol project and one host, and a
change to a rule touches neither.

## What a host does

Inbound, a host reads a packet, line or request, uses its Protocol project to turn it into a strongly typed message,
checks only that the wire is well formed (a number is a number, a required field is present, a number the client sent is
a known enum value), and sends the message through Mediator. Outbound, it listens to the notifications of the system and
writes its wire. It holds no business, permission or state rule, no repository and no storage. A host never calls
`ScopeTo`, never references an Infrastructure project, and never references another host. Rest and Cli never reference
`Basil.Protocol.Game.Stable`.

A host does not choose a handler. It chooses a message type from the wire (a route, a packet id, an IRC command), and
Mediator maps each message type to exactly one handler in an Infrastructure project, which stays `internal`. Every read
a host needs is a query message. A read that depends on the caller carries the caller's `Session`, and a public read
(pictures, beatmap downloads, the menu, scores, a public profile) carries no actor. The checks that admit a request, such
as upload limits and allowed origins, send `ReadSettings`. A message names an account or a stored thing by id, so the
answer to "does it exist" comes only after the module has checked the caller's privileges.

### Whose request

Every message carries the `Session` of the caller as its actor, and the object that receives it checks the privileges
(see [Identity and privileges](../users/identity-and-privileges.md)). Only the Sessions module creates a `Session`, so a
host cannot forge one. On Rest the bearer token resolves to a session; a request without a valid token is answered `401`
before any business message exists. On Stable the poll carries the `osu-token`, and a token that names no open session
is answered with the `RestartServer` packet. On IRC the socket keeps the session after registration. The console runs as
the `OperatorSession`, the one entry point that skips privilege checks; a chat command still uses the typist's
privileges.

### Gateway and Protocol

A host asks the [Gateway](gateway.md) before it handles a request and releases the admission when the request ends, then
reports a denial in its own protocol. The Cli host does not reference the Gateway. Protocol gives no business meaning and
does not validate: the Stable host checks a number against a known value (`WireMap`) before Application sees it. What the
client's wire has no Domain twin for stays a Protocol enum mapped by the host.

## The four hosts

The Stable host answers on the bancho hosts `c`, `ce`, `c4`, `c5` and `c6` and on `osu`. A poll with no `osu-token` is a
sign-in; any other poll resumes the session, dispatches the packets one by one, and answers with the packets queued for
that connection. Notifications are turned into packets by the delivery handlers in `Delivery/`, which queue them in an
outbox per connection, so nothing a handler does assumes another player receives a packet within the current request.
Before it drains the outbox the poll waits at most 200 ms for the deliveries its own packets caused, so a client sees the
result of its action in the same answer. The `osu` host carries the web endpoints of the client. The packets and the
routes are in [osu! stable wire](../../reference/servers/osu-stable-wire.md).

The Irc host is a TCP listener rather than a route. It accepts a connection only after a PROXY header from a trusted proxy,
reads lines with `Basil.Protocol.Irc`, keeps the session after registration, and writes each client's lines from one
writer queue so lines of different events never interleave. One delivery handler per event type turns chat events into
lines. The one exception is `away-notify`: changing the away message publishes no event, so the `AWAY` command relays
it. See [IRC wire](../../reference/servers/irc-wire.md).

The Rest host answers on `api` and serves the pictures of `a`, `b`, `assets` and `osu` (`/ss/`). Everything except sign-in is
under `/v1` and needs a token. It also serves `/health`, the documentation pages under `/docs`, the live streams through
[one hub](sse.md), and the aliases `/v1/me` and `/v1/sessions`. The picture middleware runs before routing and only
routes: it sends a message and writes the file that comes back (see [Assets](assets.md)). The `RestPipeline` turns what
no handler answers into the [response envelope](../../reference/servers/response-envelope.md).

The Cli host shows the terminal dashboard and runs the console commands. A command typed in the dashboard, a command run
from the shell, and the matching API route all end in the same Application operation, so the console is one more way
to use the system and not a second implementation of it. The shell reaches a running server through a local socket in
the `Temp/` folder.

## The composition root

The project `Basil` is the way to run the system: it builds the dependency injection container, calls `AddMediator`
once so that the generated code finds every handler (which is why each Infrastructure project grants it access to its
internal handlers), binds the options it defines, chooses Kestrel and its plain-HTTP endpoint, starts the IRC listener
and the hosted services, owns logging, and runs the start-up and graceful shutdown sequences. Requests pass the request
log, the metrics and the trusted-proxy check, then the picture middleware, the Stable branch and the Rest branch, each
chosen by the first label of the host name: `api`, `a`, `b`, `osu`, `c`, `ce`, `c4`, `c5`, `c6` and `assets`. It holds no
business rule, no recovery logic and no admission policy, and no host or gateway knows it exists. The project that
defines an options type binds it, and Application reads no configuration.

## Invariants

- A host translates and routes; it holds no business, permission or state rule.
- Every message carries the `Session` of its caller, and only the Sessions module creates one.
- A host references the Host.Shared project, its Protocol project, the Gateway and Application projects, never an
  Infrastructure project and never another host.
- A refusal is an outcome of the object that owns the rule; the host turns it into the answer its protocol expects.

## Related code

- [`StableRoutes.cs`](../../../src/Basil.Host.Stable/Routes/StableRoutes.cs), [`PacketDispatcher.cs`](../../../src/Basil.Host.Stable/Packets/PacketDispatcher.cs), [`Outbox.cs`](../../../src/Basil.Host.Stable/Support/Outbox.cs): the Stable pipeline
- [`IrcListener.cs`](../../../src/Basil.Host.Irc/Transport/IrcListener.cs), [`IrcCommands.cs`](../../../src/Basil.Host.Irc/Commands/IrcCommands.cs): the IRC listener and commands
- [`RestHost.cs`](../../../src/Basil.Host.Rest/RestHost.cs), [`RestPipeline.cs`](../../../src/Basil.Host.Rest/Http/RestPipeline.cs): the Rest host
- [`CliHost.cs`](../../../src/Basil.Host.Cli/CliHost.cs), [`CommandCatalog.cs`](../../../src/Basil.Host.Cli/Commands/CommandCatalog.cs): the console
- [`HostApplication.cs`](../../../src/Basil/Lifetime/HostApplication.cs), [`DependencyInjection.cs`](../../../src/Basil/DependencyInjection.cs): the composition root
- [Architecture](../development/architecture.md) and [Project graph](../../reference/development/project-graph.md): where the hosts sit
