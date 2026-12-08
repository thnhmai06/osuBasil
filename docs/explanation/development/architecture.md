# Architecture

Audience: Developers

This page explains how Basil is cut into projects, why it is cut that way, and which rules keep it that way. Read it
before a change that crosses a layer or a module. The projects and their references are listed in
[Project graph](../../reference/development/project-graph.md), and the folder rules inside a module are in
[Design application code](../../how-to/development/design-application-code.md).

## Why Basil is a layered monolith split by module

Basil is one deployable process. A tournament server needs rooms, chat, scores and sessions to change together in
memory, and one process lets a room announce a state change and a chat channel react to it without a network between
them. The cost of a single process is that everything can reach everything unless the structure stops it, so the
structure does the stopping.

The code is cut twice. By layer, Domain is the system at rest, Application is the running system and its contracts, and
Infrastructure implements the contracts. By module, each slice of the business (users, sessions, beatmaps, multiplayer,
chat and so on) owns its objects end to end and may use only the modules below it in a fixed graph. Around that core sit
projects that hold no business rule: Protocol, the hosts, the Gateway and the composition root.

## What each part does

Each part has one job, and the job decides where a line of code goes.

Domain is the core: the durable models and the rules of one object on its own, such as its validity, its state, its
invariants and every transition that touches only that object. Application receives requests through its contracts and
processes them: it holds the live objects, the registries, the Mediator messages and the coordination that needs several
objects, a lock or a timer. Infrastructure provides third-party services to Application: the database, files, adapters
to external libraries, workers and thin Mediator handlers. Protocol defines the languages the outside world does not
provide itself (the osu! wire and IRC). A host translates the wire into the messages of the system and back, and holds no
logic. The Gateway guards each request and does nothing else. The composition root `Basil` is the way to run the
system.

Read as a network, the parts form two zones. The core (Domain, Application and Infrastructure) only does the business.
The edge (nginx, the Gateway, the hosts and Protocol) takes traffic in, guards it and translates it, so the core never
learns which protocol a caller speaks. `Basil` belongs to neither: it is the board the others plug into.

When a rule needs data the core does not receive, the message carries that data in. The rule never moves out to a host.
A rule the core cannot check at all is not a rule of the system.

## The contract

### Dependencies point down

Domain references only `Basil.Shared`. A module's Application project references Domain, `Basil.Application.Shared` and
the Application projects of the modules it uses. A module's Infrastructure project references its own Application
project and the shared projects, and never another module. Only the hosts and the composition root see more.

The modules form a graph with no cycle. Rulesets and Content sit at the bottom, Users and Beatmaps above them, and Bot
sits at the top. Between them, Sessions builds on Users, Scores and Multiplayer build on Sessions and Beatmaps, and Chat
builds on Multiplayer. The exact references are in [Project graph](../../reference/development/project-graph.md). Nothing enforces the graph by a test:
the compiler enforces what a project reference allows, and review enforces the rest.

The graph decides who may call whom, not when to call. What must be true within the same operation, or belongs to the
caller, is a direct call. What follows from a change is an event, and events are also the only way between two modules
that do not depend on each other ([Design application code](../../how-to/development/design-application-code.md)).

### Domain owns every business rule

Every business operation of one object lives in Domain: the state, the invariants and every transition, including the
consequences inside the same object. A kick that vacates the slot, hands the host on and ends the round is one Domain
operation, and a mode change that strips invalid mods from every slot is another. Domain is synchronous. It holds no
lock, no timer, no repository, no event and no live object of another module, so a seat holds a `UserRecord`, never a
`Session`.

A type belongs to Domain only when it is stored or is a rule that stays true offline. A type that only means something
while the server runs, such as session state, presence, spectator frames or the state of a room in play, belongs to the
Application project of the module that owns it. A row that carries data to the database is an Infrastructure type, never
a Domain model.

An operation reports what happened as the outcome enum of its object plus the data its event needs, such as the round
progress a kick caused, so Application never derives a rule again. The live type and its rule type share a name and are
told apart by namespace: `Basil.Application.Multiplayer.Objects.Rooms.Room` holds a `State`, which is a
`Basil.Domain.Multiplayer.Room.Room`.

### What Application does

Application offers the contracts to the outside (messages, `Scoped*` capabilities, views, events) and does the work that
needs several objects or the runtime: the object's lock, the map to live sessions, the lobby, timers and publishing. It
creates no database connection, no file stream and no Infrastructure type. It declares a contract, and an outer project
implements it. Application reads no configuration.

Application code is arranged in four levels, and a level uses only the levels below it. A service is a system operation
with a contract (log in, import a beatmapset, report a flag). A port is a capability whose implementation needs external
computation or libraries. Below the ports sit the three stores, then the objects. A call across levels is a direct call
through dependency injection. A call between peers goes through Mediator: a command or query is sent, a notification is
published. The stores are explained in [Persistence](persistence.md).

### Messages and handlers

A message is a Mediator request, a `record` in the owning module's Application project, that carries the caller's
`Session` as its actor. A login carries none, because it creates the session. Mediator maps each request type to exactly
one handler, so a host never names a handler. A command changes state and answers the outcome enum of the object it acts
on, and a query reads and answers a view or `null`. A message addresses things by identity and not by a transport's
spelling: chat uses a `ChatTarget` (a channel name, a room id, a user id), never an IRC `#name` or an osu! alias, and the
host translates its own spelling.

A handler is the Mediator listener for one message type. It is thin, `internal`, one class per message type, and lives in
`src/Basil.Infrastructure.<Module>/Handlers`. It scopes the object to the message's actor and calls its behaviour. A handler
that translates a notification into a wire lives in the host that owns that wire.

### Capabilities

Runtime state has owners, and behaviour stays with the state it changes. The caller gets the runtime object and then a
capability for its session:

```csharp
channel.ScopeTo(actor).Join();
room.ScopeTo(actor).Members.JoinAsync(password);
```

A capability is a `readonly struct` valid for one request. It snapshots the actor's effective privileges once, checks
them through `ScopedPrivileges.Lacks`, and calls the owner's `internal` raw mutators. It is never stored in a field or
property. Work with no caller, such as startup, event handlers and announcements, calls the object directly. Hosts never
call `ScopeTo`; they send a message and the handler scopes the object. The privilege model behind this is in
[Identity and privileges](../users/identity-and-privileges.md).

### Outcomes and errors

A behaviour that can be refused returns the outcome enum of the object that owns it, or a tuple of the outcome and the
data. Every outcome enum has `Denied = 0`, `Ok = 1` and its other members from 2. `Denied` never says which privilege
was lacking. A business refusal, a valid request the rules do not allow, is an outcome. A business error, data that
breaks a rule of the domain, is an exception defined in Domain or Application. A broken precondition stays a BCL
exception. A host turns an outcome or a business error into the answer its protocol expects, in one place per surface.

### Events

An object publishes an event while it holds its own lock, so notifications are never awaited under a lock. The object
enqueues the event on the shared event queue and returns at once. A dispatcher in `Basil.Infrastructure.Shared` then
calls the Mediator handlers outside the lock, in order. No code calls `await mediator.Publish(...)` at the place where it
emits. One operation publishes one event that carries its whole consequence.

The queue has one reader per lane, a category of events declared with `[EventLane]` on the base record of the category, so
a handler that waits holds up only its own lane.

| Lane | Events |
| --- | --- |
| `Chat` | `ChannelEvent`: channels, their members and messages |
| `Presence` | `SessionEvent` (spectators included) and `UserEvent`: who is connected, their status and standing |
| `Multiplayer` | `RoomEvent`, `LobbyEvent` and `ScoreEvent` |
| `General` | everything else: beatmaps, rulesets, anticheat, diagnostics |

Inside a lane, events are delivered one at a time in the order they were published. Across lanes no order is promised, so
a handler never relies on an event of one lane arriving before or after an event of another. What needs order shares a
lane. A failing handler is logged and the others still run. A handler that may wait queues its work on a bounded queue of
its own and returns.

A host that must answer with the effect of what it just handled, as the osu! poll does, opens a scope with
`IPublishedEvents.Track()` around the dispatch and awaits `DeliveredAsync(limit)`. It completes when the events published
from that flow have been delivered or when the limit passes.

```mermaid
sequenceDiagram
    participant C as Client
    participant H as Host
    participant M as Mediator
    participant X as Handler
    participant O as Object
    participant Q as Event queue
    C->>H: packet, IRC line or HTTP request
    H->>M: Send(message carrying the Session)
    M->>X: the one handler of that message type
    X->>O: ScopeTo(actor), call behaviour
    O-->>X: outcome
    O->>Q: enqueue event under the object's lock
    X-->>H: result
    Q-->>H: dispatcher publishes the notification outside the lock
    H-->>C: packets, lines or response
```

### The room lock

`Room` is mutable shared state. An operation that reads and then mutates a room is a synchronous method of the
Application `Room`. It holds the room's own `Lock` across the call to the Domain rule and publishes inside it. The Domain
`Room` holds no lock. A closed room, one whose match has `EndedAt`, answers `RoomClosed`. `ScopedRoom` only checks
permissions and calls the operation. There is one synchronization mechanism per piece of state, nobody awaits under the
room lock, and no operation holds two room locks. [Multiplayer](../multiplayer/multiplayer.md) describes the model.

## Design

### Protocol, hosts and the Gateway

`Basil.Protocol.Game.Stable` and `Basil.Protocol.Irc` are the vocabulary and grammar of each wire. They are C# models of
primitives and they neither validate nor give meaning. The Stable protocol project references Domain because the game
enums carry the client's numbering; the IRC protocol project references nothing. Only the transports that speak a protocol
reference it. If a wire format changes, only Protocol and its host change, and a packet layout is a wire contract that
needs a protocol test. A Domain enum value is never renumbered for a client: what the wire numbers differently stays a
Protocol enum that the host maps.

A host translates inbound and outbound and holds no business, permission or state rule, no repository and no storage.
[Hosts](../servers/hosts.md) describes what each of the four does and how a request becomes a message with an actor.
`Basil.Gateway` answers `Allow` or `Deny` for each request from rate, concurrency and load, and may use Application
services and capabilities to guard per object. It only guards. [Gateway](../servers/gateway.md) describes the allowances,
and [Edge](../servers/edge.md) the split with nginx, which holds every per-address limit and TLS.

### The composition root

`Basil` builds the container, calls `AddMediator` once so that the generated code finds every handler, binds the options
it defines (server, logging, telemetry, updates), chooses Kestrel and its plain-HTTP endpoint, and runs the start-up and
shutdown sequences. Each module registers itself through `Add<Module>Application()` and `Add<Module>Infrastructure()`, and
the root calls `AddBasil()`. The project that defines an options type binds it, so a module binds its own settings. Because
the generated Mediator code names every handler, each Infrastructure project grants `InternalsVisibleTo` to `Basil`, to
`Basil.Infrastructure.Persistence` and to its test projects, and a module's Application project grants it to `Basil`, to its
Infrastructure project and to the tests of both. Nothing else is made visible.

### The osu! rulesets

Star ratings, pp and beatmapset reading use osu!'s own libraries, which are ordinary runtime dependencies: one ruleset
version per Basil version, nothing to install. Only the Rulesets and Beatmaps Infrastructure projects compile against them.
The packages carry far more than the calculation loads, so `Basil.csproj` lists the osu! files to keep (`OsuRuntimeFile`)
and drops every other file of a package that Basil reaches only through a `ppy.*` package. A later osu! version that
loads an assembly missing from the list fails at run time, so after a `ppy.*` version change, import a beatmapset of each
mode and recalculate a score of each on the published image.

### Streaming

Data reaches its consumer directly. A database read is bounded, loaded, its connection released, and only then sent to a
client. An upload is written into its storage's temporary file, validated and moved atomically into place. Application
never buffers a payload in a `MemoryStream` or a `byte[]` copy, and large payloads never pass through a cache. The
details are in [Persistence](persistence.md#uploads-and-streaming).

## Invariants

- Dependencies point down, and a module's Infrastructure project never references another module.
- Domain depends on nothing but `Basil.Shared`, holds no lock, and holds every business operation of one object.
- Application exposes contracts and coordinates objects, locks, timers and publishing. It holds no handler and no
  background run.
- The acted-on object stores a relation and emits its event.
- A notification is never awaited under a lock. Objects enqueue, a dispatcher publishes.
- A capability lives for one request, and a host never calls `ScopeTo`.
- Only the Sessions module creates a `Session`, and every business message carries one.
- Every request is admitted by the Gateway before a module sees it. An entry point that declares no policy is
  `Interactive`.
- pp is display-only. It never decides a ranking, a leaderboard order, a standing or a match win condition.
- An optional feature that fails logs the failure and turns itself off. It never stops the server.
- Configuration that depends on the deployment, above all a secret, comes from an environment variable and never from
  `appsettings.json`.
- User-visible reply strings are declared once, in the type that owns them.

## Related code

- [`src/Basil.Domain/`](../../../src/Basil.Domain/): the rules of one object on its own
- [`src/Basil.Application.Shared/`](../../../src/Basil.Application.Shared/): actors, privileges, paging, settings, event contracts
- [`EventDispatcher.cs`](../../../src/Basil.Infrastructure.Shared/Workers/EventDispatcher.cs): delivery of the event queue
- [`Room.cs`](../../../src/Basil.Application.Multiplayer/Objects/Rooms/Room.cs): the object that owns the room lock
- [`DependencyInjection.cs`](../../../src/Basil/DependencyInjection.cs): `AddBasil()` and the Mediator registration
- [`Basil.csproj`](../../../src/Basil/Basil.csproj): the osu! runtime file list
- [`tests/Basil.Tests.Shared.Clients/`](../../../tests/Basil.Tests.Shared.Clients/): simulated clients that reach Basil only over the network
