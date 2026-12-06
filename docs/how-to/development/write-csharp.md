# Write C#

Audience: Developers

Use this page when you write or review C# in Basil. It holds the style rules that the compiler and `.editorconfig` do not
enforce. Formatting and analyzer rules come from the repository-level `.editorconfig`, and where a type goes and how
objects are shaped is in [Design application code](design-application-code.md).

## Work in small, verified steps

Think before coding. State the important assumptions, and when several readings of a request are plausible, name them.
Implement the smallest solution that satisfies the request, with no speculative feature, unused abstraction, extra
configuration or error handling for a state that cannot happen. Change only what the task requires: keep existing behaviour
unless the task changes it, match the surrounding style, and do not refactor, reformat or rewrite comments next to your
change. Remove an import, variable or member only when your own change made it unnecessary.

Define a concrete success criterion first. For a validation, write the tests for the invalid input and make them pass. For a
bug, reproduce it with a regression test and make it pass. For a refactor, verify the behaviour before and after. "The code
looks right" is not a result.

## Code style

- Write object-oriented code. An operation goes through the object that owns the state it changes
  (`DataStorage.SaveAsync`, `RoomState.IsManagedBy`), not through a static helper that is handed the state.
- A type that is a collection implements the matching BCL interface (`DataStorage : IReadOnlyDictionary<string, FileInfo>`).
  A business value with a text form is a value type that implements `IParsable<T>` and `IFormattable`
  (`ContentReference`).
- Use primary constructors, property patterns (`room is { InProgress: false, Beatmap: not null }`) and one guard for
  conditions that return the same result. Write no redundant casts and no `? true : false`. A member that uses no instance
  state is `static`.
- A discarded-task lambda is `_ => action()`, not `_ => _ = action()`.
- Every stored time is UTC: `DateTimeOffset.UtcNow`, `TimeProvider.GetUtcNow()` and `timestamptz` columns. Only the
  presentation converts to a local time. Never `DateTime.Now` or `DateTimeOffset.Now`.
- Use `Privilege`, never `Priv`, in new code and public models.
- Keep API record properties typed as their enum types. Do not replace an enum with `int` or `string` to influence
  serialization.
- Never write `.ConfigureAwait(false)`. A server has no synchronization context, and review rejects it in any project.
- Only reads take a `CancellationToken`, named `ct`. A write takes none, unless the business defines a cancel that restores
  the previous state, and an operation that stores an upload passes its token to the storage only. A private or internal
  method whose callers hold a token takes it. Do not change a public signature just to carry a token.
- Never write the name or full namespace of a type as a string literal. Use `nameof(...)`, `typeof(T).FullName`,
  `typeof(T).Namespace` or `typeof(T).Assembly`.

### Collections are exposed, not copied

Never materialize a collection only to hand it out (`[.. _channels.Values]`, `.ToList()`, `.ToArray()` on a return). Return
the collection through an interface it implements (`IReadOnlyDictionary<string, GeneralChannel> All => _channels`), or an
`IEnumerable<T>` for a sequence computed on the fly. Copy only where the code needs a snapshot: to change the collection
while walking it, or to read it outside the lock that guards it. `ConcurrentDictionary.Values` and `.Keys` are such a copy,
so a registry exposes the dictionary and not its `Values`.

A collection that is both read and changed is exposed twice, without methods that only forward to it: a public read-only
interface and an `internal` read-write one named `Mutable{X}` (`public IReadOnlySet<User> Banned`,
`internal ISet<User> MutableBanned`). A method stays only when it carries a rule of its own. Expose the most derived
interface the value has (`IReadOnlyDictionary`, `IReadOnlySet`, `IReadOnlyCollection`), unless the extra property belongs to
the implementation and not to the contract: a storage that walks files returns `IEnumerable<T>`, even when it sorts them.

### Reply strings

User-visible chat text is declared once. BasilBot and IRC replies are members of `BotReply` and `IrcReply` with their default
wording, and the osu! client's texts are the constants `StableReplies` and `OsuWebReplies`. Never write a user-visible string
inside a handler. Changing a wording is a contract change, so update the member and its tests on purpose.

## Read the IDE's suggestions

After a change, run Rider's `lint_files` or `get_file_problems` with warnings and suggestions on, and treat what it says as a
review comment. The IDE finds candidates and you decide each case. Act on these:

- When a call has an async overload, use it and pass the token in scope (`Use 'await using'`, `CancelAsync`,
  `WithCancellation` on an async stream).
- A `foreach` that only filters, maps, finds, counts or aggregates becomes a query when it reads as a sentence. Keep the loop
  when it awaits, mutates in order or has side effects. Never write a `ForEach` extension.
- Prefer `return x switch { … }`, then a switch expression assigned to a variable, then a classic `switch` statement, then an
  `if` chain. Use property, relational and `or`/`and`/`not` patterns when they replace repeated tests of one value. Keep a
  plain `if` for one or two unrelated tests. Do not turn a `switch` statement into a nullable-result switch expression
  followed by an `if` just to silence a hint.
- Fix the small ones: unused `using`, collection expressions, redundant type arguments, a local function placed before the
  `return`, `with` for record copies, a variable that hides an outer one, and a log argument that is expensive when the level
  is disabled.

Ignore the allocation hints (object, closure, delegate, boxing), `Property can be made init-only` on types that a serializer
fills, `never used` reports on reflection-filled DTOs, and style hints that contradict the formatter. Do not remove a
deserialization setter on the IDE's word alone. An inspection that finds a real mistake twice becomes a rule.

## Document the code

Every public type and member has a `///` comment that states responsibility and observable behaviour, never implementation.
[Write documentation](write-documentation.md) holds the rules for XML comments and for route summaries.

## Review checklist

A change that was written by a person or by a delegated agent is reviewed against the design rules in
[Design application code](design-application-code.md) and against what agents tend to leave behind:

- `.ConfigureAwait(false)` in new code.
- A changed final newline or reflowed lines nobody asked for, and a renamed parameter outside the task.
- Stray tabs in XML documentation.
- A constructor made `internal` on a class the container creates.
- A member that nothing calls any more.
- A wait between a privilege check and the change it guards, and a handler that waits.
- A `switch` statement rewritten as a nullable-result switch expression plus an `if`.
- A whole-tree `git add` that sweeps in files nobody asked for.
- A consequence that skips offline users or one of several paths.

Review the diff and not the summary of the change, and read the code against the contract and the failure modes. A passing
suite proves only the cases it covers. Run the agents that write code in separate git worktrees, two at a time at most, and
give each explicit files, the target state, what it must not change, the command that verifies it and a deadline.

## Check

- `dotnet build Basil.slnx -c Release` succeeds without new warnings.
- The affected test projects pass, one at a time (see [Write tests](write-tests.md)).
- A change to the hosts, the shutdown or the configuration was also tried against the real executable: sign in, chat over
  IRC, send `SIGTERM` and check that the exit code is `0`. Tests that host the server in the test process never run
  `Program`, the exit path or the signal handling.
- The service provider is disposed when the host has stopped, so an exit path resolves what it needs before it runs the host.
