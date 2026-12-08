# Write tests

Audience: Developers

Use this page when you add or change a test, or when you run the tests of a change. A test in Basil pins a contract that a
player, a client or a tournament tool can observe. It does not pin how the code happens to work.

## What to pin

Apply the Implementation Test to each test: if the implementation were replaced and the observable behaviour stayed
identical, would the test still pass? If not, it is coupled to an implementation detail.

Contracts worth a test are the osu! (stable) packet bytes, IRC wire text and numerics, HTTP status codes, JSON and envelope
shapes, API error codes, user-visible BasilBot replies and multiplayer state transitions. Do not assert log messages, debug
output, internal diagnostic strings, exception messages that never reach a client, or internal call counts and ordering.

Derive the expected value from the specification, never from running the code under test. The sources are
[`AGENTS.md`](../../../AGENTS.md), the osu! rules, the protocol, the behaviour of bancho.py, and the explanation page of the
module. A red test means the code is wrong: report it, and do not edit the test until it is green.

Derive the cases twice. First from the contract: equivalence classes, boundaries, decision tables and state transitions.
Then from the structure: every branch and guard. Use coverage only to find branches that no case reached.

Pin properties of a computed value (valid, finite, monotone under a modifier), not the number. Star rating, difficulty and
length are examples. Pin the exact value only when the value is itself a contract: wire bytes, the accuracy and grade of the
ruleset, the score submission checksum. Use hand-written input and output pairs, never a copy of the formula.

## Rules for each test

- One behaviour per test, one reason for failure, and a failing assertion that names the value it expected and the value it
  saw.
- Go through the public API. A test of an `internal` type belongs to the project that is granted `InternalsVisibleTo`.
- Deterministic. No real-time sleep: advance the `FakeTimeProvider` and wait for the observable effect. No uncontrolled
  randomness, and a generated id is not an expected value. No environment-dependent state and no shared mutable state: each
  test creates its own database and data directories and never touches a real `Data/` directory or a developer database.
- A test that shares a running host with others owns its identities. A limit counted per address or per account is shared
  with every earlier test that is still closing sockets, so give a limit test addresses or accounts nobody else uses.
- A polling loop paces every poll and reads a reply to its last line, because a long list is split over several lines and an
  asynchronous queue delivers after a fixed number of unpaused polls ends.
- A refusal test checks the outcome `Denied` of the object's outcome enum. Every privilege requirement has a test that goes
  red when the requirement is removed: a caller without the privilege gets `Denied` and a caller with it does not.
- Adding a member to an enum means running the whole test project of every area the change touches, not the filtered tests of
  the feature, because a table that lists every outcome only goes red there.
- Add a regression test for every reproducible bug. A flaky test gets its failure message and a root cause, never a longer
  timeout or a retry. Log to a result file (trx) and loop the test until it fails.
- Hand-written expected values in a Domain test cite their source in a comment, as `UserAuthorityTests` cites the user
  stories.

### Contract strings

The wording of a user-visible reply belongs to the operator and to the type that declares it. A test references the member
(`BotReply.BotRollUsage`, an `IrcReply` member, `StableReplies`) and asserts the reply key or the rendered pattern, never a
copy of today's English sentence.

## Where a test goes

One test project mirrors one source project, in the same folders under `tests/`. The project is named
`Basil.<Source>.Tests`, and the folders inside mirror the feature folders of the source project.

| Test project | Folder | Tests |
| --- | --- | --- |
| `Basil.Shared.Tests` | `tests/Shared/` | the primitives of `Basil.Shared` |
| `Basil.Domain.Tests` | `tests/Domain/` | Domain rules and values, with no I/O |
| `Basil.Protocol.Game.Stable.Tests` | `tests/Protocol/Game.Stable/` | packet bytes, written and read from hand-written pairs |
| `Basil.Protocol.Irc.Tests` | `tests/Protocol/Irc/` | IRC message text |
| `Basil.Infrastructure.Persistence.Tests` | `tests/Infrastructure/Persistence/` | repositories and migrations against PostgreSQL |
| `Basil.Host.Rest.Tests` | `tests/Hosts/Rest/` | the real Rest host in process: status, envelope, SSE |
| `Basil.Tests` | `tests/Basil/` | several hosts together through the simulated clients |

A module Application or Infrastructure project gets its own project when it first needs a test, under
`tests/Application/<Module>/` or `tests/Infrastructure/<Module>/`, named `Basil.Application.<Module>.Tests` or
`Basil.Infrastructure.<Module>.Tests`, and listed in `Basil.slnx` under `/Tests/Unit/` or `/Tests/Integration/`. The
Application and Infrastructure projects already grant `InternalsVisibleTo` to those names. A test that runs several hosts
goes under `tests/Hosts/` or `tests/Basil/`.

`tests/Support/` (`Basil.Tests.Support`) is a plain library of shared fixtures, not a test project. It references
`Basil`, `Basil.Tests.Shared.Clients`, Testcontainers for PostgreSQL, WireMock.Net, `Microsoft.AspNetCore.Mvc.Testing`,
and `Microsoft.Extensions.TimeProvider.Testing` so host tests can start the real server in process with a simulated TLS
edge (`BasilHost` and `SimulatedEdgeFront`). Sample content goes in a folder beside the test and never in a real `Data/`.
Every project named `*.Tests` is an xUnit v3 project on Microsoft.Testing.Platform, with `NSubstitute`, `FluentAssertions`,
`Microsoft.Extensions.TimeProvider.Testing` and `coverlet.MTP` already referenced by `tests/Directory.Build.props`.

A host test starts the real server in the test process on random ports, with the real `Basil` composition, a
`FakeTimeProvider`, temporary data directories and a database of its own, and talks to it over the network as a real client
does. Such a test never runs `Program`, the exit path or the signal handling, so a change to those is also tried against the
real executable (see [Write C#](write-csharp.md#check)).

An architecture rule that the compiler cannot enforce, such as the project graph, the host rules or the ban on
`MemoryStream` in Application, needs a positive control when it is written as a test: one assertion that the opposite claim
is detected, so a rule that always passes is itself caught.

## Run tests

Run one project at a time and never pass the solution to `dotnet test`. The projects that start a PostgreSQL container do
not run reliably together, and the continuous integration run follows the same rule.

```bash
dotnet build Basil.slnx -c Release --nologo -v q
dotnet test tests/Domain -c Release --no-build --nologo -v q
dotnet test tests/Domain -c Release --no-build --filter "FullyQualifiedName~UserAuthorityTests"
```

Before you open a pull request, run every test project, one after the other. The CI job finds each `*.Tests.csproj` under
`tests/` and runs it with `dotnet test --no-build --configuration Release`, then fails if any one failed. A project with no
test yet is configured to ignore the exit code 8 (no tests ran), so an empty project passes.

The job uploads the TRX files as the `test-results` artifact and the merged coverage as `coverage`, and writes the coverage
summary on the run page. The NBomber job starts by itself on a pull request marked ready only when the repository variable
`NBOMBER_RUNNER` names the runner of the load test bench.

A project that needs PostgreSQL starts a container through Testcontainers, so Docker must run. When the daemon is not on the
default socket, point the client at it:

```bash
export DOCKER_HOST=unix:///path/to/docker.sock
```

Mutation testing with Stryker.NET covers `Basil.Shared`, `Basil.Domain` and the two Protocol projects. Run
`dotnet tool restore`, then `dotnet stryker` inside the test project folder. The thresholds are 80, 60 and, to fail the
run, 50. The scores and the surviving mutants are recorded in
[M1 mutation testing](../../../tests/Design/M1-mutation-testing.md).

## Load tests

Four projects in `tests/`, under the `/Tests/` solution folder, are a black-box client of the server and are not xUnit tests, so
`dotnet test` never runs them. `Basil.Tests.Shared.Clients` holds simulated osu! stable, osu!web, IRC and REST/SSE clients
and references only the two Protocol projects. `Basil.Tests.Shared.Workload` holds the shared world state and the personas,
`Basil.Tests.Shared.Environment` seeds accounts through the public API and watches the diagnostics stream, and
`Basil.Tests.LoadTests` is the NBomber executable with the Load, Stress, Spike, Soak, Capacity and Scalability suites plus
Smoke, Seed and Control. They reach the server only over the network, and no production project references them. The
stacks that run them are in `docker/loadtests/`.

## Check

- Every new test fails when the behaviour it pins is broken, and passes when it is restored.
- No expected value was copied from the output of the code under test.
- The affected projects pass one at a time, and the whole set passes before the pull request.
- A change to a constructor, a context or a `DependencyInjection.cs` also got the container check of
  [Design application code](design-application-code.md#wire-objects-together).
