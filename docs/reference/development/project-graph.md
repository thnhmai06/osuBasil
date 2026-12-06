# Project graph

Audience: Developers

This page lists every project of the solution, its folder and the projects it references. The values come from the
`ProjectReference` items of the `.csproj` files and from `Basil.slnx`. Why the graph looks like this is explained in
[Architecture](../../explanation/development/architecture.md). Every project is a folder at the repository root named
after the project. The project file and the namespace keep the full name, so `Basil.Application.Users/` holds
`Basil.Application.Users.csproj` and the namespace `Basil.Application.Users.Persistence`. All projects target `net11.0`.

## Foundation and shared projects

| Project | References |
| --- | --- |
| `Basil.Shared` | nothing |
| `Basil.Domain` | `Basil.Shared` |
| `Basil.Application.Shared` | `Basil.Domain` |
| `Basil.Infrastructure.Shared` | `Basil.Domain`, `Basil.Application.Shared` |

## Application projects

A module's Application project always references `Basil.Domain` and `Basil.Application.Shared`. The table lists the
module Application projects it adds.

| Project | Adds |
| --- | --- |
| `Basil.Application.Rulesets` | nothing |
| `Basil.Application.Content` | nothing |
| `Basil.Application.Beatmaps` | Rulesets |
| `Basil.Application.Users` | Content |
| `Basil.Application.Sessions` | Users |
| `Basil.Application.Anticheat` | Sessions, Users |
| `Basil.Application.Diagnostics` | Sessions, Users |
| `Basil.Application.Scores` | Sessions, Users, Beatmaps, Rulesets |
| `Basil.Application.Multiplayer` | Sessions, Users, Beatmaps, Scores |
| `Basil.Application.Chat` | Sessions, Users, Multiplayer |
| `Basil.Application.Servers` | Sessions, Beatmaps, Content, Users, Anticheat, Scores, Multiplayer, Chat |
| `Basil.Application.Bot` | Anticheat, Beatmaps, Chat, Multiplayer, Scores, Servers, Sessions, Users |

A reference that is not listed is reached only through another one, never directly. `Basil.Application.Multiplayer` for
example does not reference Content, and `Basil.Application.Servers` references neither Rulesets nor Diagnostics.

## Infrastructure projects

Every module Infrastructure project references `Basil.Domain`, `Basil.Application.Shared`,
`Basil.Infrastructure.Shared` and its own Application project, and nothing else. This holds for Anticheat, Beatmaps, Bot,
Chat, Content, Diagnostics, Multiplayer, Rulesets, Scores, Servers, Sessions and Users. A module Infrastructure project
never references another module.

`Basil.Infrastructure.Persistence` is the exception to the shape. It references `Basil.Infrastructure.Shared` and the
Infrastructure projects of Users, Sessions, Beatmaps, Content, Chat, Multiplayer and Scores, because those hold the
`DbContext` types that have tables. Only `Basil` references it.

## Protocol, Gateway and hosts

| Project | References |
| --- | --- |
| `Basil.Protocol.Irc` | nothing |
| `Basil.Protocol.Game.Stable` | `Basil.Domain` |
| `Basil.Gateway` | `Basil.Application.Shared`, `Basil.Application.Sessions`, `Basil.Domain` |
| `Basil.Host.Shared` | `Basil.Gateway`, `Basil.Application.Shared`, and the Application projects of Beatmaps, Chat, Content, Multiplayer, Scores, Servers, Sessions, Users |
| `Basil.Host.Stable` | `Basil.Host.Shared`, `Basil.Gateway`, `Basil.Protocol.Game.Stable`, and the Application projects of Anticheat, Sessions, Beatmaps, Chat, Content, Diagnostics, Multiplayer, Scores, Servers, Users |
| `Basil.Host.Irc` | `Basil.Host.Shared`, `Basil.Gateway`, `Basil.Protocol.Irc`, and the Application projects of Chat, Content, Diagnostics, Multiplayer, Servers, Sessions, Users |
| `Basil.Host.Rest` | `Basil.Host.Shared`, `Basil.Gateway`, and the Application projects of Anticheat, Sessions, Beatmaps, Chat, Content, Diagnostics, Multiplayer, Scores, Servers, Users |
| `Basil.Host.Cli` | `Basil.Host.Shared` and the Application projects of Anticheat, Sessions, Beatmaps, Chat, Content, Diagnostics, Multiplayer, Scores, Servers, Users |

The host rules that the references show: a host references `Basil.Host.Shared`, never an Infrastructure project and
never another host. `Basil.Host.Rest` and `Basil.Host.Cli` never reference `Basil.Protocol.Game.Stable`.
`Basil.Host.Cli` does not reference the Gateway. Only the transports that speak a protocol reference it, and neither
Application nor Infrastructure ever does. No host calls `ScopeTo` and none holds a repository or a storage.

## The composition root

`Basil` references `Basil.Domain`, `Basil.Application.Shared` and `Basil.Infrastructure.Shared`, the four transports
(`Basil.Host.Stable`, `.Irc`, `.Rest`, `.Cli`), the Application and Infrastructure projects of every module including Bot
and Diagnostics, and `Basil.Infrastructure.Persistence`. Nothing references `Basil` except the test projects.

## Test projects

Unit and integration tests mirror the source tree under `tests/`, and a test project is named `Basil.<Name>.Tests`. The
solution lists them in the folders `/Tests/Unit/`, `/Tests/Integration/` and `/Tests/System/`.

| Project | Folder | References |
| --- | --- | --- |
| `Basil.Shared.Tests` | `tests/Shared/` | `Basil.Shared` |
| `Basil.Domain.Tests` | `tests/Domain/` | `Basil.Domain` |
| `Basil.Protocol.Irc.Tests` | `tests/Protocol/Irc/` | `Basil.Protocol.Irc` |
| `Basil.Protocol.Game.Stable.Tests` | `tests/Protocol/Game.Stable/` | `Basil.Protocol.Game.Stable` |
| `Basil.Infrastructure.Persistence.Tests` | `tests/Infrastructure/Persistence/` | `Basil.Infrastructure.Persistence`, `Basil.Tests.Support` |
| `Basil.Host.Rest.Tests` | `tests/Hosts/Rest/` | `Basil`, `Basil.Tests.Support` |
| `Basil.Tests` | `tests/Basil/` | `Basil`, `Basil.Tests.Shared.Clients`, `Basil.Tests.Support` |
| `Basil.Tests.Support` | `tests/Support/` | a plain library with the shared fixtures; it is not a test project |

Four more projects sit flat at the repository root under the `/Tests/` solution folder. They are an outside black-box
client of Basil that reaches the server only over the network, and no production project references them.

| Project | References |
| --- | --- |
| `Basil.Tests.Shared.Clients` | `Basil.Protocol.Game.Stable`, `Basil.Protocol.Irc` (no NBomber dependency) |
| `Basil.Tests.Shared.Workload` | `Basil.Tests.Shared.Clients` |
| `Basil.Tests.Shared.Environment` | `Basil.Tests.Shared.Clients` |
| `Basil.Tests.LoadTests` | `Basil.Tests.Shared.Workload`, `Basil.Tests.Shared.Environment`; an NBomber executable that `dotnet test` never runs |

## Inside a module

A module's Application project uses the folders `Objects/`, `Registry/`, `Capabilities/`, `Logic/`, `Ports/`,
`Services/`, `Persistence/`, `Storage/` and `Messages/`, and creates only the ones it needs. Its Infrastructure project
mirrors them with `Handlers/`, `Services/`, `Workers/`, `Adapters/`, `Persistence/`, `Storage/` and `Metrics/`. What each
folder holds is in [Design application code](../../how-to/development/design-application-code.md).

Each Application project registers itself with `Add<Module>Application()` and each Infrastructure project with
`Add<Module>Infrastructure()`, which is its only public surface. A module's Application project grants
`InternalsVisibleTo` to `Basil`, to its own Infrastructure project and to the test projects of both. A module's
Infrastructure project grants it to `Basil`, to `Basil.Infrastructure.Persistence`, whose migrations name its row types,
and to the same test projects.

## Related code

- [`Basil.slnx`](../../../Basil.slnx): the solution and its folders
- [`Directory.Build.props`](../../../Directory.Build.props): the shared build properties
- [`Directory.Packages.props`](../../../Directory.Packages.props): the package versions
- [`tests/Directory.Build.props`](../../../tests/Directory.Build.props): what makes a `*.Tests` project an xUnit v3 project
