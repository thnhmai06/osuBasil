# AGENTS.md

This file tells coding agents how to work in this repository. `CLAUDE.md` only imports it. Agents are developers: the
rules of the code live in the documentation under `docs/`, which people and agents read alike, and this file only says
how to work and which page to read before touching each area.

## What this is

Basil is a lightweight [osu!](https://osu.ppy.sh/) (stable) server built for multiplayer and tournaments. It provides
accounts, sessions, privileges, rooms, chat, scores, beatmaps and BasilBot; tournament tools and overlays are clients
built on top of it. It started from [bancho.py](https://github.com/osuAkatsuki/bancho.py) but is deliberately smaller:
read [What Basil is](docs/explanation/servers/what-basil-is.md) before you port or add anything, and surface a conflict
with its scope before you write code.

## Working rules

### 1. Think before coding

Do not assume and do not hide uncertainty. State the important assumptions, name the readings when a request has
several, prefer the simpler solution and say what it costs, and ask when a requirement is really ambiguous. Do not
invent requirements.

### 2. Simplicity first

Write the smallest change that satisfies the request: no speculative feature, unused abstraction, configuration nobody
asked for, future-proofing or error handling for impossible states.

### 3. Surgical changes

Change only what the task needs. Keep existing behaviour unless the task changes it, match the surrounding style, and do
not refactor, reformat or delete unrelated code. Remove an import, member or file only when your own change made it
unused. Every changed line traces back to the task.

### 4. Goal-driven execution

Define how you will know the change works before you make it ("fix the bug" means a regression test that fails first),
and verify the result. "The code looks right" is not verification.

## Read before you touch

| Before you touch | Read |
| --- | --- |
| Anything that crosses a layer or a module | [Architecture](docs/explanation/development/architecture.md), [Project graph](docs/reference/development/project-graph.md) |
| `src/Basil.Domain/`, `src/Basil.Application.<Module>/` | [Design application code](docs/how-to/development/design-application-code.md) |
| Users, sessions, privileges, silence, BasilBot | [Identity and privileges](docs/explanation/users/identity-and-privileges.md), [Sessions](docs/explanation/sessions/sessions.md) |
| Rooms, `!mp` authorization, match reports | [Multiplayer](docs/explanation/multiplayer/multiplayer.md) |
| Channels and messages | [Chat](docs/explanation/chat/chat.md) |
| A repository, a storage, a migration, `Basil.Infrastructure.*` | [Persistence](docs/explanation/development/persistence.md), [Add persistence](docs/how-to/development/add-persistence.md) |
| An `api.` route | [Add an endpoint](docs/how-to/development/add-an-endpoint.md), [Response envelope](docs/reference/servers/response-envelope.md) |
| A BasilBot command or reply | [BasilBot](docs/explanation/bot/basilbot.md), [Add a bot command](docs/how-to/bot/add-a-bot-command.md) |
| A host, the Gateway or nginx | [Hosts](docs/explanation/servers/hosts.md), [Gateway](docs/explanation/servers/gateway.md), [Edge](docs/explanation/servers/edge.md) |
| osu! or IRC wire code | [osu! stable wire](docs/reference/servers/osu-stable-wire.md), [IRC wire](docs/reference/servers/irc-wire.md) |
| Any C# | [Write C#](docs/how-to/development/write-csharp.md) |
| Tests | [Write tests](docs/how-to/development/write-tests.md) |
| Docs, XML comments, route summaries, user-visible replies | [Write documentation](docs/how-to/development/write-documentation.md) |
| Issues, branches, commits, pull requests | [Work with issues](docs/how-to/development/work-with-issues.md) |

[`docs/index.md`](docs/index.md) lists every page. When the code you change is described on a page, update that page in
the same change.

## Commands

```bash
dotnet restore
dotnet build Basil.slnx -c Release --nologo -v q
dotnet run --project src/Basil
```

The xUnit projects live under `tests/`, mirroring the source folders. Run each affected project on its own and never pass
the solution to `dotnet test`:

```bash
dotnet test tests/<Layer>/<Module> -c Release --no-build --nologo -v q
dotnet test tests/<Layer>/<Module> --filter "FullyQualifiedName~<TestClassName>"
```

Projects that need PostgreSQL start a container; set `DOCKER_HOST` when the daemon is not on the default socket.
`Basil.Tests.LoadTests` is an NBomber executable, not a test project.

A change to a constructor, a context or a `DependencyInjection.cs` also needs the container check: call `AddBasil()`,
build the provider with `ValidateOnBuild`, resolve every registration (factory lambdas included) and check that every
event handler is registered, against a deadline, because a dependency cycle shows up as a hang. No test runs this check
yet; do it by hand or in review.

## Delegating work

Whoever delegates owns the result. Run parallel agents in separate git worktrees, two at a time at most, give each the
exact files it may touch, and merge their commits yourself. Read every diff a delegated agent produced before you accept
it, and check it against the final checklist below.

## Final checklist

Before calling a code change finished:

1. The smallest relevant tests pass, then every affected test project, then a Release build of the solution.
2. The module graph and the host rules of [Project graph](docs/reference/development/project-graph.md) still hold.
3. The page that describes the changed behaviour is updated.
4. The diff holds nothing unrelated: no reflowed lines, changed final newline, renamed parameter outside the task,
   whole-tree `git add` or stray tabs in XML docs.
5. Every new or changed Application member follows [Design application code](docs/how-to/development/design-application-code.md).
   Reject in particular:
   - behaviour on the actor instead of the object acted on (`User.Channels`, `User.Join(Channel)`), a session that
     emits events, rules or timers on runtime models and registries;
   - a handler that waits or serves several message types;
   - an internal helper that only wraps a repository read, or that takes, returns or creates a live object or publishes
     an event (the `IAnticheatReporter` service is the one exception);
   - a contract name that reveals its mechanism, or a reference outside the module graph;
   - an action without a real actor, authority decided by the kind of connection, a privilege finer than a
     `UserPrivileges` flag, a privilege derived instead of stored or implying another, any delegation;
   - the five anti-patterns: God Actor, service-centric procedural design, privilege plumbing, exposed mutable state,
     fake scoping;
   - a bot message that goes through a privilege check, or a bot command that runs with the bot's privileges instead of
     the typist's.
6. Nothing agents tend to leave behind: `.ConfigureAwait(false)`, a constructor made `internal` on a class the container
   creates, a member nothing calls any more, a wait between a privilege check and the change it guards, a `switch`
   statement rewritten as a nullable switch expression plus an `if`, a consequence that skips offline users or one of
   several paths.

## Issues and domain modeling

Issues live in GitHub Issues for [`thnhmai06/osuBasil`](https://github.com/thnhmai06/osuBasil); see
[Work with issues](docs/how-to/development/work-with-issues.md). Domain-modeling work uses `CONTEXT.md`, created lazily
by the `/domain-modeling` workflow.
