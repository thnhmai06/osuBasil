# Design patterns

Audience: Developers

This page lists the design patterns Basil applies, in alphabetical order within each part, with the source that describes
each one and a file that shows it. *Partial* means that the code matches only part of the published definition.

The sources are the [Azure cloud design patterns](https://learn.microsoft.com/azure/architecture/patterns/) (Azure),
*Design Patterns* by Gamma et al. (GoF), *Domain-Driven Design* by Evans (DDD), *Patterns of Enterprise Application
Architecture* by Fowler (PoEAA), *Enterprise Integration Patterns* by Hohpe and Woolf (EIP),
[Hexagonal architecture](https://alistair.cockburn.us/hexagonal-architecture/) and the
[object-capability model](https://en.wikipedia.org/wiki/Object-capability_model). Others are *Effective Java* by Bloch,
*Release It!* by Nygard, and common concurrency idioms.

## Edge

| Pattern | Source | Where | Fit |
| --- | --- | --- | --- |
| Anti-Corruption Layer | DDD | [`WireMap.cs`](../../../src/Basil.Host.Stable/Support/WireMap.cs) | Full |
| Backends for Frontends | Azure | [`DependencyInjection.cs`](../../../src/Basil/DependencyInjection.cs) (one host per kind of client) | Full |
| Bulkhead | Azure | [`Admission.cs`](../../../src/Basil.Gateway/Admission/Admission.cs) | Full |
| Chain of Responsibility | GoF | [`RestAdmission.cs`](../../../src/Basil.Host.Rest/Http/RestAdmission.cs) | Full |
| Command | GoF | [`CommandDef.cs`](../../../src/Basil.Host.Cli/Commands/CommandDef.cs) | Full |
| Composition Root | Dependency injection | [`DependencyInjection.cs`](../../../src/Basil/DependencyInjection.cs) | Full |
| Decorator | GoF | [`GuardedUploadStream.cs`](../../../src/Basil.Host.Shared/Http/GuardedUploadStream.cs) | Full |
| Envelope Wrapper | EIP | [`Api.cs`](../../../src/Basil.Host.Rest/Http/Api.cs) | Full |
| Gatekeeper | Azure | [`docker-compose.yml`](../../../docker-compose.yml), [`proxy.conf`](../../../docker/nginx/proxy.conf) | Partial: no separate trust zone |
| Gateway Offloading | Azure | [`nginx.conf`](../../../docker/nginx/nginx.conf) | Full |
| Gateway Routing | Azure | [`nginx.conf`](../../../docker/nginx/nginx.conf), [`RestHost.cs`](../../../src/Basil.Host.Rest/RestHost.cs) | Full |
| Health Endpoint Monitoring | Azure | [`RestHost.cs`](../../../src/Basil.Host.Rest/RestHost.cs), [`Dockerfile`](../../../Dockerfile) | Full |
| Message Dispatcher | EIP | [`PacketDispatcher.cs`](../../../src/Basil.Host.Stable/Packets/PacketDispatcher.cs) | Full |
| Polling Consumer | EIP | [`Outbox.cs`](../../../src/Basil.Host.Stable/Support/Outbox.cs) | Full |
| Ports and Adapters | Hexagonal | [`DependencyInjection.cs`](../../../src/Basil/DependencyInjection.cs) | Full |
| Publisher-Subscriber (SSE) | Azure | [`SseHub.cs`](../../../src/Basil.Host.Rest/Sse/SseHub.cs) | Full |
| Rate Limiting | Azure | [`nginx.conf`](../../../docker/nginx/nginx.conf), [`RateLimiter.cs`](../../../src/Basil.Gateway/RateLimiting/RateLimiter.cs) | Full |
| Static Content Hosting | Azure | [`StoredFile.cs`](../../../src/Basil.Host.Shared/Http/StoredFile.cs) | Partial: local nginx, no cloud storage |
| Throttling | Azure | [`Admission.cs`](../../../src/Basil.Gateway/Admission/Admission.cs) | Full |

## Core

| Pattern | Source | Where | Fit |
| --- | --- | --- | --- |
| Adapter | GoF | [`OsuBeatmapCalculator.cs`](../../../src/Basil.Infrastructure.Rulesets/Adapters/OsuBeatmapCalculator.cs) | Full |
| Atomic file replace | Idiom | [`FileBeatmapsetStorage.cs`](../../../src/Basil.Infrastructure.Beatmaps/Storage/FileBeatmapsetStorage.cs) | Full |
| Cache-Aside | Azure | [`CacheAside.cs`](../../../src/Basil.Infrastructure.Shared/Registry/CacheAside.cs) | Full |
| Competing Consumers | Azure | [`CalculationWorker.cs`](../../../src/Basil.Infrastructure.Rulesets/Workers/CalculationWorker.cs) | Full |
| CQRS | Azure | [`Messages`](../../../src/Basil.Application.Beatmaps/Messages/) | Partial: one data store |
| Data Mapper | PoEAA | [`EfUserRepository.cs`](../../../src/Basil.Infrastructure.Users/Persistence/EfUserRepository.cs) | Full |
| Domain Model and Aggregate | PoEAA, DDD | [`Room.cs`](../../../src/Basil.Domain/Multiplayer/Room/Room.cs) | Full |
| External Configuration Store | Azure | [`EfSettingsRepository.cs`](../../../src/Basil.Infrastructure.Shared/Persistence/EfSettingsRepository.cs) | Full |
| Identity Map | PoEAA | [`UserRegistry.cs`](../../../src/Basil.Application.Users/Registry/UserRegistry.cs) | Full |
| Mediator | GoF | [`DependencyInjection.cs`](../../../src/Basil/DependencyInjection.cs) | Full |
| Object-capability and Protection Proxy | Object-capability model, GoF | [`User.cs`](../../../src/Basil.Application.Users/Objects/User.cs) | Full |
| Per-key lock | Concurrency | [`FileBeatmapsetStorage.cs`](../../../src/Basil.Infrastructure.Beatmaps/Storage/FileBeatmapsetStorage.cs) | Full |
| Pipeline behavior | EIP | [`MessageMeasurement.cs`](../../../src/Basil.Infrastructure.Diagnostics/Pipeline/MessageMeasurement.cs) | Full |
| Producer-Consumer | Concurrency | [`CommandWorker.cs`](../../../src/Basil.Infrastructure.Bot/Workers/CommandWorker.cs) | Full |
| Publisher-Subscriber | Azure | [`EventPublisher.cs`](../../../src/Basil.Infrastructure.Shared/Events/EventPublisher.cs) | Full |
| Query Object | PoEAA | [`BeatmapQuery.cs`](../../../src/Basil.Application.Beatmaps/Persistence/BeatmapQuery.cs) | Full |
| Queue-Based Load Leveling | Azure | [`EventQueue.cs`](../../../src/Basil.Infrastructure.Shared/Events/EventQueue.cs) | Partial: in process, not durable |
| Repository | PoEAA | [`IUserRepository.cs`](../../../src/Basil.Application.Users/Persistence/IUserRepository.cs), [`EfUserRepository.cs`](../../../src/Basil.Infrastructure.Users/Persistence/EfUserRepository.cs) | Full |
| Result type | Functional error handling | [`RoomActionResult.cs`](../../../src/Basil.Domain/Multiplayer/Room/RoomActionResult.cs) | Full |
| Retry | Azure | [`DatabaseSession.cs`](../../../src/Basil.Infrastructure.Shared/Persistence/DatabaseSession.cs) | Full |
| Sequential Convoy | Azure | [`EventQueue.cs`](../../../src/Basil.Infrastructure.Shared/Events/EventQueue.cs), [`EventLane.cs`](../../../src/Basil.Application.Shared/Events/EventLane.cs) | Full |
| Single-flight | Concurrency | [`SingleFlight.cs`](../../../src/Basil.Infrastructure.Shared/Registry/SingleFlight.cs) | Full |
| Static Factory Method | Effective Java | [`BeatmapMetadata.cs`](../../../src/Basil.Domain/Beatmaps/BeatmapMetadata.cs) | Full |
| Timeout | Release It! | [`CalculationWorker.cs`](../../../src/Basil.Infrastructure.Rulesets/Workers/CalculationWorker.cs) | Full |
| Unit of Work | PoEAA | [`DatabaseSession.cs`](../../../src/Basil.Infrastructure.Shared/Persistence/DatabaseSession.cs) | Full |
| Valet Key | Azure | [`User.cs`](../../../src/Basil.Application.Users/Objects/User.cs) | Partial: in process, no token |
| Value Object | DDD | [`OsuVersion.cs`](../../../src/Basil.Domain/Client/OsuVersion.cs) | Full |

## Whole system

| Pattern | Source | Where | Fit |
| --- | --- | --- | --- |
| Bounded Context | DDD | [`ModuleMigration.cs`](../../../src/Basil.Infrastructure.Shared/Persistence/ModuleMigration.cs) | Partial: one shared database |
| Choreography | Azure | [`EventPublisher.cs`](../../../src/Basil.Infrastructure.Shared/Events/EventPublisher.cs) | Partial: in process |
| Clean Architecture and Dependency Inversion | Clean Architecture | [`IUserRepository.cs`](../../../src/Basil.Application.Users/Persistence/IUserRepository.cs) | Full |
| Compute Resource Consolidation | Azure | [`DependencyInjection.cs`](../../../src/Basil/DependencyInjection.cs) | Full |
| Domain Event | DDD | [`Event.cs`](../../../src/Basil.Application.Shared/Events/Event.cs) | Full |
| Graceful shutdown | Cloud-native practice | [`ShutdownSequence.cs`](../../../src/Basil/Lifetime/ShutdownSequence.cs) | Full |
| Modular Monolith | Modular monolith | [`Basil.slnx`](../../../Basil.slnx) | Full |
| Trusted proxy | Reverse proxy practice | [`TrustedProxiesMiddleware.cs`](../../../src/Basil/Http/TrustedProxiesMiddleware.cs) | Full |
