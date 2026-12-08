# Design application code

Audience: Developers

Use this page when you add or change a type in `Basil.Domain`, a `Basil.Application.<Module>` project or a
`Basil.Infrastructure.<Module>` project, and you need to know where it goes and what shape it takes. It states the rules a
review applies. The reasons are in [Architecture](../../explanation/development/architecture.md), and the names of the
projects are in [Project graph](../../reference/development/project-graph.md).

## Decide the layer

Ask what the member needs. If it touches only the state of one object, with no repository, event, timer, connection or
live object of another module, it is a synchronous Domain operation. If it needs another object, a connection, a lock or
a timer, it is Application. If it needs a third-party library, a database or the file system, its implementation is
Infrastructure and its contract is Application.

A Domain operation answers with the outcome enum of its object plus the data its event needs, and it includes the
consequences inside the object. Application keeps a `State` of the Domain type, takes the lock, calls the operation,
publishes the event and does the cross-object step. It never re-derives a rule that Domain already answers.

Domain holds no `Lock`, `Volatile` or `Interlocked` and no timer. A collection that is also read outside the owner's lock
is a concurrent one (`ConcurrentSet`), and a concurrent collection never replaces the lock where a check and a change must
happen together. A state that can be derived is derived: a room is closed when its match has `EndedAt`. A rule that depends
on the passage of time is derived from the stored moment when something looks at it (`Session.StatusAt(now)`), and the
operation that finds it applies the consequence. No timer decides what a rule says. A background pass may only batch
writes or clear old data.

## Put the type in its folder

Application is sliced by module first, then by folder, and the namespace is the project plus the folder
(`Basil.Application.Chat.Objects`). A module creates only the folders it needs.

| Folder | Holds |
| --- | --- |
| `Objects/` | Live objects, their parts, the `…Context` records they take their collaborators from, the outcome enum of each object, and the records of their events (`Objects/Events/`). Coordination between objects lives here and publishes the events. |
| `Registry/` | What keeps live objects in RAM and hands them out (`UserRegistry`, `Lobby`, the channel registries), and the operations on what it holds. |
| `Capabilities/` | The `Scoped*` views, and only those. |
| `Logic/` | Object-free coordination that needs no live object, such as account checks, beatmapset indexing and score recording. It may use the module's repository and storage ports, takes and returns records and plain results, and never creates, receives or publishes an object or an event. |
| `Ports/` | Ports to external computation, and the data they exchange. |
| `Services/` | Contracts of the services the system provides (`IAnticheatReporter`). |
| `Persistence/` | Repository ports, their query records, and plain data that both layers name in public signatures. |
| `Storage/` | File-storage ports. |
| `Messages/` | The Mediator requests the module answers and the values they name. |

The Infrastructure project mirrors this. `Handlers/` holds the Mediator handlers, one `internal` class per message type.
`Services/` holds the implementations of the contracts in `Services/`. `Workers/` holds background loops and hosted
services. `Persistence/` and `Storage/` hold the implementations of the ports of the same name, `Adapters/` holds what
needs an external library, and `Metrics/` holds the module's OpenTelemetry meter. Infrastructure has no `Logic/`. It is
third-party services for Application, so Application holds no handler and no background run.

A folder that would share its name with a type in it is plural (`src/Basil.Domain/Multiplayer/Report/Rounds/Round.cs`), so
code never writes `Round.Round`. A small type used by one type lives in that type's file.

### Ports and services

A capability with business meaning whose implementation needs external libraries is a public interface in `Ports/`, with
the data it exchanges, implemented by the module's Infrastructure project (`IBeatmapAnalyser`, `IBeatmapCalculator`,
`IBeatmapsetReader`, `IBeatmapAssets`, `IScreenshotInspector`). Pure plumbing, such as logging, metrics, the SSE hub, the
update check and the response envelope, gets no contract.

A service in `Services/` is an explicit system-facing operation that has a contract and an implementation. A helper that
serves one layer is not a service. A service never wraps a plain read or write. A system-facing service returns its result
without publishing, with one exception: `IAnticheatReporter` is the single producer of anticheat events. An object calls
`Logic/` directly, and a port exists only where the implementation needs a third-party library.

## Give behaviour to the object that owns it

Every concept with state, invariants and privileges is an Application object. It owns its state, keeps its invariants and
offers its behaviour, and its state changes only inside its own behaviour. Its persistent value is a Domain record named
`XRecord` with the plain value `XData`, and the object wraps it. A part is reached through its owner (`room.Slots[3]`),
never through an outside object that takes the owner as a parameter.

The acted-on object owns the interaction. An actor only calls an action. The relation is stored on the object acted on
(`Channel.Members`, `Room.Slots`), its scope exposes the operation, and the event belongs to that object's category
(`ChannelMemberJoined` is a `ChannelEvent`). A session keeps no `Channels` set and has no `Join(Channel)` method, and
nothing emits events on its behalf. "Which channels is X in?" is a query over channels and not state on X.

An operation with a caller whose privileges it must check is behaviour of the object it changes, reached through
`ScopeTo`. An operation with no caller, such as the server's own work, a handler's reaction or startup, or one that
coordinates several objects (login, import, score submission) is behaviour of the object that owns the identity, the
collection or the actor.

### Scoped capabilities

`x.ScopeTo(actor)` returns `ScopedX`, a `readonly struct` valid for one request. It snapshots the actor's effective
privileges once, exposes the owner and its parts through forwarding getters (`room.ScopeTo(actor).Slots`), and states each
requirement through `ScopedPrivileges.Lacks(held, required)`, where `true` means something required is missing. A `[Flags]`
enum is met when every required bit is held, and any other enum is met when the held value is at least the required one.
A behaviour returns `Denied` before it takes the object's lock. An implementation never compares privileges itself, and a
caller never passes an actor or privileges into a call.

`ScopedRoom` holds the room roles `RoomPrivileges` computed once from creator, referee, host and player roles and the global
privileges. A refusal by role is `Denied`, the same outcome as a lack of account privileges, so it does not say which role
is missing. An outcome named after a role (`RoomTargetResult.NotReferee`) states a fact about a target and is not a
privilege check.

A scope is a snapshot, so a behaviour that awaits between its check and its change re-checks the state and roles the wait
could have changed (`IsOpen`, a block, the caller's role, a closed room) before it changes anything. A referee removed while
waiting for the gate must not act. A public method that skips the check, such as `Lobby.Unwatch`, `Server.SayAsync` or
`Room.ReceiveScore`, says in its XML summary that the server itself calls it. A chat command, an API route or any entry
point that acts for a user never calls one.

Before an authorization decision, never look the target up. A command or route that answers "no such X" before it checks
the privilege to manage X tells an unauthorized caller which names exist. Check the privilege first, so the refusal is
identical whether or not the target exists.

### Anti-patterns to reject

Review rejects five shapes. A God Actor gathers every behaviour, so every former service ends up as `Server.X`.
Service-centric procedural design has a service take an object and do its behaviour for it. Privilege plumbing passes
privileges through many layers and methods. Exposing mutable state lets callers change internals past the invariants. Fake
scoping makes `ScopeTo` a wrapper while behaviour and checks stay in a central service.

Review also rejects an action without a real `actor`, authority decided by connection kind, a privilege finer than a
`UserPrivileges` flag, a privilege derived instead of stored, a privilege that implies another, and a delegation of any
kind. A bot message never goes through a privilege check, and a bot command never runs with the bot's privileges. It runs
with the typist's.

## Outcomes and errors

A behaviour that can be refused returns the outcome enum of its object (`RoomActionResult`, `ChannelJoinResult`,
`UserActionResult`), or a tuple such as `(UserActionResult Outcome, T? Data)`. Every outcome enum has `Denied = 0`, which
never says which privilege was lacking and which a default value cannot confuse with success, and `Ok = 1`. The other
members start at 2 and include `NotFound`. An operation on something that does not exist answers `NotFound`, never `Ok`.
There is no shared result wrapper and no member named `NotAuthorized`, `Restricted`, `NoPermission` or `NotPermitted`.

A Domain outcome enum holds only the reasons of that one object. A reason that needs another object, a connection or the
lobby belongs to an Application enum, one per category of operation (`LobbyResult`, `RoomJoinResult`, `RoomInviteResult`,
`RoomTargetResult`, `SessionAuthResult`, `ChannelJoinResult`), converted from the Domain result with an explicit `switch`.
Operations that share their reasons share the enum, and an enum is never a flattened copy of the Domain one.

A business refusal is an outcome and is never thrown. A business error, such as a malformed name, a window that ends before
it starts or mods that do not fit the mode, is an exception defined in Domain (a rule of one object) or Application (a rule
that needs several), never the BCL `ArgumentException`, so a host can tell it from a programming fault. The exceptions of
one module share a file, and the name states the broken rule (`InvalidBannerWindowException`). An exception carries a code,
a kind and the business values, and no text for a client, because the wording belongs to each surface. A programming fault
stays a BCL exception.

## Wire objects together

An object takes its collaborators through a `…Context` record of ports (clock, event publisher, repositories, the ports of
the objects it works with). The context and the object's constructor are `internal`, and the module's
`Add<Module>Application()` builds them in factory lambdas, because the container sees only public constructors. A service
class that the container creates by itself needs a `public` constructor even when the class is `internal`. A root object
that two others need is reached through a deferred port (`Func<T>` or `Lazy<T>`) to avoid a construction cycle. A port is
implemented by whoever owns the other object (`Lobby` implements `IRoomLobbyPort`).

Factory lambdas hide dependencies from `ValidateOnBuild`, and a cycle shows up as a hang and not as an error. After a change
to a constructor, a context or a `DependencyInjection.cs`, call `AddBasil()`, build the provider with `ValidateOnBuild`,
resolve every registration with the external storage ports stubbed, check that every event handler is registered, and do it
against a deadline. No test runs this check, so run it by hand.

The project that defines an options type binds it in `Add<Module>...(IConfiguration)`, keeping every key path. The
composition root binds only the options it defines (server, logging, telemetry, updates), and Application reads no
configuration. Stages of a reference flip use a temporary internal bridge interface in the upper project: move the logic,
keep the call working through the interface, flip the reference, delete the interface. Plain data that two layers both name
in public signatures lives in the lower layer.

## Events and handlers

An object publishes through `IEventPublisher<T>`, which stamps `Timestamp`, queues the delivery and returns. A notification
is never awaited under a lock. Events are `sealed record`s in a category tree (`Event`, `RoomEvent`, `RoomSlotEvent`,
`RoomSlotTeamChanged`), their records live in `Objects/Events/` of the module that owns the object, and one operation
publishes one event with its whole consequence. A handler implements `Mediator.INotificationHandler<TEvent>` for one concrete
event type, lives in `src/Basil.Infrastructure.<Module>/Handlers`, and reacts only by calling the owning object's operation.
Routing an event to a client belongs to the hosts.

Two operations are peers when neither object owns the other and neither's rule depends on the other, such as scores and
rooms. The acting operation publishes an event and the peer's handler reacts (`ScoreSubmitted`, `ScoreHandler`,
`Room.ReceiveScore`). An object calls another directly only for a clear ownership relation or to keep a rule that must hold
within the same operation.

A lane awaits its handlers one after another, so a handler that may wait queues the work on a bounded queue of its own, with
a cap per user and a timeout per item, and returns. A dropped item is logged. A consequence reaches everyone, online or not:
removing a referee removes an offline referee from the open rooms too, and every path that grants the same authority applies
the same gate.

An owner manages its own kind and reacts to other kinds only through events. The session registry opens and closes
connections and announces `SessionOpened` and `SessionClosed`, and its work ends there. Leaving rooms and parting channels
when a connection closes is done by Infrastructure handlers that call the owning object. Cleanup operations must be safe to
run again. A background job is declared by the object as one run (`SessionRegistry.EndSilentAsync()`), and Infrastructure
owns the loop, the trigger and the period.

## Name things

A Domain record is `XRecord` with `XData`, the Application object is `X`, and the object that holds the live ones is
`XRegistry`. There is no `*Session` suffix and no suffix such as `Definition`. A record and its object never share a name,
and the live type and its rule type may share a name only across the Application and Domain namespaces. A contract name
does not reveal its mechanism: `ScanAsync`, not `ScanFileAsync`, and `IBeatmapsetStorage.OpenAsync`, not
`ReadFromDiskAsync`. A byte storage is `I{Owner}{Thing}Storage` (`IUserAvatarStorage`), and words such as `Image`,
`Background`, `Archive` and a redundant `Server` stay out of names. Name a contract after the object it acts on.

Event names are `{Group}{Subject}{PastTenseVerb}`, written once when the subject is the group (`ChannelOpened`,
`UserSilenced`) and `{Parent}{Child}` for a subject that belongs to another (`RoomSlotTeamChanged`). Abstract category records
follow the same rule. One concept has one name, as [Terminology](../../reference/development/terminology.md) lists.

A fixed set of flags is a member of its `{Enum}Groups` class (`StableFlagsGroups.CheatSigns`), or of the owning type
(`UserPrivilegesExtensions.Default`), and never a combination member of the enum. A flag enum's named groups are used
whenever they cover the set: room logic writes `RoomPrivileges.Moderators` and `RoomPrivileges.Staff`, never
`Referee | Creator`, and a set no group names is written as an OR (`Player | Moderators`). A per-mode factory is a static
member of its type. A setter only assigns and validates: a Domain setter stores the value and throws when it is invalid, a
runtime setter is `internal set`, and a change with consequences is an operation on the owning object.

Identify runtime objects by reference, not by id. A connection is one login, a `User` instance is one online period, and a
runtime channel is one opening, so cleanup that carries an old object never touches its replacement. Ids are for repository
lookups. Relations are references in `ConcurrentSet<T>`, never `ConcurrentDictionary<T, byte>`. Information that is gone when
the user goes offline stores the session, and the rest stores the `User`. A property a runtime object co-owns with its Domain
object is a forwarding property (`Room.Name => Match.Name`).

An asset is referred to by `ContentReference`, never by `string` or `Uri`. Never write the name or full namespace of a type as
a string literal: use `nameof(...)` for a simple name and `typeof(T).FullName`, `typeof(T).Namespace` or
`typeof(T).Assembly` for a full one, in migrations, snapshots, reflection, logging filters and tests. The exceptions are a
type of another module that this project must not reference, an assembly loaded by name, and names that are stored data
(table names, `__ef_migrations_<module>`).

## Check

- The type sits in the folder of its kind, and the project graph has no new reference outside the module graph.
- Every behaviour that can be refused returns an outcome enum with `Denied = 0` and `Ok = 1`.
- No handler, worker or service implementation is in an Application project.
- No `Scoped*` value is stored, and no host calls `ScopeTo`.
- Nothing awaits under a lock, and nothing publishes by awaiting `mediator.Publish`.
- After a constructor, context or `DependencyInjection.cs` change, the container check was run.
- The diff contains none of the leftovers listed in [Write C#](write-csharp.md#review-checklist).
