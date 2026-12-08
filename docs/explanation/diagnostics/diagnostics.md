# Diagnostics

Audience: Developers

Diagnostics is how a running Basil server reports on itself: what the process, the runtime, the protocols and each module
are doing right now. This page explains why it exists, which categories it measures, who may read them and how a sample
is gathered and delivered. The streaming routes are in the generated HTTP reference at `/docs/api/`; this page does not
repeat them.

## Why

Basil is a private tournament server run by a few people, often on one machine, without an application performance
monitoring product behind it. When a match stutters or a client is refused, the operator or developer needs to ask the
process directly: is the CPU busy, are the garbage collector pauses long, is the database slow, is the event queue
backing up, how many clients are connected. Diagnostics answers those questions from inside, with numbers the server
already keeps, and works the same with or without any outside tooling. It is not a general metrics platform: it keeps no
history, draws no graphs and sends no alerts.

## What it measures

A sample is a set of categories. Each category is a small object of counts and durations since the server started or over
the last interval.

| Category | What it describes |
| --- | --- |
| `process` | CPU use, memory, handles and threads of the process |
| `gc` | Heap size, generations, collections and pause time, allocation rate |
| `threadpool` | Worker threads, pending work and completed work per second |
| `runtime` | Framework and operating system, build, uptime, processors, dropped log lines |
| `exceptions` | Exceptions per second, a total and the most recent ones |
| `http` | Requests handled per host name of the server, with their durations |
| `stable`, `irc` | The osu! polls and IRC lines handled, with durations |
| `application` | Counts the Application layer keeps, such as open rooms, channels and live streams |
| `sessions`, `connections` | Signed-in clients and their connections |
| `database` | Commands run and failed, recent latency, and connection pool use when it can be read |
| `events` | Events published, waiting and failed handlers |

Which modules add to which category is up to the modules: a module with no live state reports nothing. Every label is
bounded, so a busy server cannot grow a sample without limit. `database` carries a `connectionsMeasured` flag that says
whether the pool numbers are real or absent.

## Who may read and act

Everything here needs the `Developer` privilege, and a refusal is `Denied`. The console skips the check like every other
console action.

Besides reading, a developer can run three maintenance actions: collect garbage, clear the cache directory (files that
are rebuilt on demand, answering with how many were deleted) and reset the exception tally. Collecting garbage is allowed
once every 30 seconds when asked over HTTP, so a script cannot hold the server in a collection.

## How a sample is gathered

```text
module handlers --counts--> intake <--durations-- meters of hosts and the Mediator pipeline
                              |
                              +--> HTTP stream, console dashboard (one sample a second)
```

A reader asks the intake for a sample. The intake raises a `CollectDiagnostics` notification that each module's handler
answers with the counts it keeps in a category, merges them with what the runtime sampler measured, and returns the
categories in a fixed order. The runtime sampler remembers its last measurement for half a second, so readers that ask
within that time share one. The same measurement tells the Gateway how loaded the server is, which the Gateway uses to
shed work (see [Gateway](../servers/gateway.md)).

Durations come from instruments that the hosts and the Mediator publish (an HTTP request, an osu! poll, an IRC line, the
time a message takes to handle), and the sampler reads them as they are published. A module's Infrastructure project owns
its own meter and its `CollectDiagnostics` handler, so a new module adds its numbers without touching this one. The
database and event numbers come from the shared Infrastructure.

A stream shows the full sample as its first event and then the newest sample each second, shared by every stream on the
same category through the one hub described in [Server-Sent Events](../servers/sse.md). A stream that asks for an unknown
category is refused. A worker also takes a sample every second whether or not anyone watches, because each sample
measures the CPU and memory load the [Gateway](../servers/gateway.md) sheds by.

### Outside tooling

OpenTelemetry export is optional. When the `OpenTelemetry` options name an endpoint and enable metrics or traces, the
server exports every `Basil.*` meter and the standard ASP.NET and runtime instruments; with no endpoint nothing is
exported and diagnostics still works.

## Invariants

- Readers that ask within half a second share one measurement.
- Diagnostics needs `Developer` and holds no history.
- A module adds its numbers by answering `CollectDiagnostics`; the diagnostics module knows no module.
- A maintenance action runs only for a `Developer`, and garbage collection is rate limited over HTTP.
- Telemetry export is optional.

## Related code

- [`DiagnosticsSample.cs`](../../../src/Basil.Application.Diagnostics/Services/DiagnosticsSample.cs): the categories
- [`ScopedDiagnostics.cs`](../../../src/Basil.Application.Diagnostics/Capabilities/ScopedDiagnostics.cs): who may read and act
- [`CollectDiagnostics.cs`](../../../src/Basil.Application.Shared/Diagnostics/CollectDiagnostics.cs): how a module contributes
- [`DiagnosticsIntake.cs`](../../../src/Basil.Infrastructure.Diagnostics/Services/DiagnosticsIntake.cs): gathering a sample
- [`RuntimeSampler.cs`](../../../src/Basil.Infrastructure.Diagnostics/Services/RuntimeSampler.cs): process, runtime and protocol measurements
- [`DiagnosticsSampler.cs`](../../../src/Basil.Infrastructure.Diagnostics/Workers/DiagnosticsSampler.cs): the sample every second
- [`MessageMeasurement.cs`](../../../src/Basil.Infrastructure.Diagnostics/Pipeline/MessageMeasurement.cs): time per Mediator message
- [`DiagnosticsMetrics.cs`](../../../src/Basil.Application.Diagnostics/Services/DiagnosticsMetrics.cs): instrument names the hosts publish
- [`DiagnosticsRoutes.cs`](../../../src/Basil.Host.Rest/Sse/DiagnosticsRoutes.cs): the HTTP surface
- [`TelemetrySetup.cs`](../../../src/Basil/Logging/TelemetrySetup.cs): optional OpenTelemetry export
