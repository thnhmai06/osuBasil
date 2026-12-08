# Add persistence

Audience: Developers

Use this page when a module must keep a new kind of record in PostgreSQL, a new kind of file on disk, or a new column or
table. The model behind the steps is in [Persistence](../../explanation/development/persistence.md), and the module
folders are in [Design application code](design-application-code.md). Before you add a persistence model, check that the
feature is in scope in [What Basil is](../../explanation/servers/what-basil-is.md).

## Add a repository

1. Declare the contract in the module's `src/Basil.Application.<Module>/Persistence/` as `IXxxRepository`, one per model. A
   relation between two models that is stored on its own gets its own repository and not a column on either.
2. Use the standard verbs and no others. `CreateAsync(XData)` returns `X` and the store assigns the identity, and
   `UpdateAsync(X)` updates a record created that way. `CreateOrUpdateAsync(X)` is only for a record keyed by what it is
   about (credentials by user, stats by user and mode). Reads are `GetAsync(id)` and `GetByYAsync(y)` for a unique key. A
   search is `ListAsync(XQuery, PageRequest)` and returns a `Page<X>`. Removal is `DeleteAsync(X)`, and a soft deletion is
   the caller setting `DeletedAt` and calling `UpdateAsync`. A listing without a page is complete and is an
   `IEnumerable<X>`.
3. Do not extract a shared interface unless several repositories genuinely share an operation, and add no parallel generic
   port (`ICreatable`) or generic query system (`Query<T>`, `SortOptions`). A repository filters only by the explicit
   criteria of its query record. Key normalization lives on the Domain value (`UserData.SafeName`).
4. Add a row type `XxxRow` in `src/Basil.Infrastructure.<Module>/Persistence/`, never the Domain type, and an
   `IEntityTypeConfiguration<XxxRow>` in the same file and namespace. Use snake_case table names, `ValueGeneratedNever()`
   for ids, and `timestamptz` for times, as the sibling rows do. `ContextModel.ApplyModuleConfigurations` finds the
   configuration.
5. Add a `DbSet<XxxRow>` to the module's `DbContext`. A new id counter is declared with `IdCounters.Map` in
   `OnModelCreating`, and a row takes its id with `IdCounters.NextAsync`.
6. Implement `EfXxxRepository` with `DatabaseSession`. Reads use `database.ReadAsync((Context context) => ...)` with the
   token. Writes use `database.WriteAsync` or `TransactAsync` and take no token. A business operation that stores several
   rows together uses one transaction. A unique value is checked by the insert, which becomes `AlreadyExistsException`.
7. Register it in the module's `Add<Module>Infrastructure()` as a singleton.

Query records for text search are `IParsable<T>`, with every criterion in the search text. A state is a `bool?` that
defaults to `null` (both), and the caller narrows the query with `LimitTo(effective)` before using it. A query that serves
match-owned data is gated by `ScopedLobby.CanViewAsync` before the repository is called.

## Rules that apply to every repository

- No SQL text: no `FromSql`, `ExecuteSql`, `SqlQuery`, `HasComputedColumnSql`, `migrationBuilder.Sql` or `NpgsqlCommand`.
  Use LINQ and the Npgsql features of EF Core (`jsonb`, `inet`, `citext`, `HasPostgresExtension`, GIN trigram indexes,
  `EF.Functions.ILike`). A module's Infrastructure project may reference `Npgsql.EntityFrameworkCore.PostgreSQL` and never
  references `Basil.Infrastructure.Persistence`.
- A write is awaited, and its failure reaches the caller. Nothing queues a write, and nothing retries a change.
- A read is bounded by a limit or a page, the connection is released before the result goes to a client, and a listing has
  no mandatory `COUNT`. A collection read in full reads at most `ListLimits.Ceiling` rows. A listing that only decides
  whether something was seen asks for ids and loads the few rows it does not know.
- A repository returns copies. The live object in a registry is the truth. Store a change first and apply it to the live
  record afterwards. Code that holds a lock publishes an event, and a handler outside the lock stores.
- Counters and aggregates use `ExecuteUpdate` or an atomic increment, never read, modify and write back. A row with a single
  owner is last-write-wins.
- A small record read on every request may use `CacheAside<TKey, TValue>`. Call `Remove(key)` after the awaited write, and
  never cache an absent record or a large payload.
- A stored row is trusted, so a row that breaks a Domain rule on load throws. Only configuration an operator edits by hand is
  logged and defaulted.

## Add a storage

A storage port lives in `src/Basil.Application.<Module>/Storage/` and is named `I{Owner}{Thing}Storage`. Its verbs are
`SaveAsync`, `OpenAsync` and `DeleteAsync`, plus `ListAsync` and `RenameAsync` where the content is managed. A listing is an
`IEnumerable<X>`. `OpenAsync` serves the server's own reads, never clients, who get stored files from the asset host. A
storage of text reads and writes through `StreamReader` and `StreamWriter`.

Implement it in `src/Basil.Infrastructure.<Module>/Storage/` on `DataStorage`, and give out the `ContentReference` of what it
stores. Write a file once: stream into a temporary file next to the target (`DataStorage.SaveAsync` with a writer, or
`SaveCheckedAsync` when a check must judge the file), then move it into place atomically. Never buffer the payload in a
`MemoryStream` or a `byte[]`, and never pass a replay, `.osz` archive or image through a cache. No part of an uploaded name
becomes a path, and a derived file avoids the names Windows reserves for devices (`CON`, `NUL.txt`, `COM1`) with a `_`
prefix. Files being written or set aside use a top-level `.incoming_` name, which is never listed or watched. Replays and
beatmapsets have storage rules of their own in [Beatmap ingestion](../../explanation/beatmaps/beatmap-ingestion.md) and
[Assets](../../explanation/servers/assets.md).

An upload is judged by its host before Application takes its bytes: the caller is authorized, the declared length is
checked, the body is read as a stream whose first bytes are checked, and the connection is cut on a mismatch, on too many
bytes or on a slow sender. A refused upload is logged and never kept. Choose the work class `Upload` for the route.

## Add a migration

Each module has its own context, `<Module>DbContext`, and its own history table. From the repository root, with the local
tool restored (`dotnet tool restore`):

```bash
tools/add-migration.sh Users AddRestrictionReason
```

The script runs `dotnet ef` for the module's context in `Basil.Infrastructure.Persistence`, moves the snapshot next to the
migration, and normalizes the files so that entity names are written as `typeof(Row).FullName!` and the shared reference
tables as `ContextModel.UsersTable` and `ContextModel.ScoresTable`. Do not write a type's full name as a string in a
migration. Review the generated file: it keeps the PostgreSQL store types and the Npgsql annotations, and contains no
`migrationBuilder.Sql`.

A context that needs a foreign key to another module's table maps the principal with `ContextModel.MapUsersReference` or
`MapScoresReference`, which excludes it from its own migrations, and the row declares the key with
`HasOne(ContextModel.UsersTable, null).WithMany().HasForeignKey("UserId")`. A module's Infrastructure never references
another module for this.

A new module context needs a `ModuleMigration<TContext>` registration in its `Add<Module>Infrastructure()` and a place in
the order of `AddBasilStorage()`, which follows the foreign keys: Users, Sessions, Rulesets, Beatmaps, Content, Shared,
Scores, Multiplayer, Chat. A table that depends on another module's table is registered after it.

While the schema settles, each module has a single `InitialCreate` and a schema change regenerates it instead of adding a
migration. To regenerate, delete `src/Basil.Infrastructure.Persistence/Migrations`, then run the script with `InitialCreate` for
Users, Sessions, Beatmaps, Content, Shared, Scores, Multiplayer and Chat in that order. A development database that applied
an older baseline then fails to migrate, so drop it and let the server create it again.

## Check

- `dotnet build Basil.slnx -c Release` succeeds, and `git grep -n "migrationBuilder.Sql\|FromSql\|ExecuteSql"` finds nothing
  in your change.
- Start the server against a fresh database. The migration runs at start, and the server refuses to start only on a
  migration newer than it knows.
- The repository has a test that runs against PostgreSQL (see [Write tests](write-tests.md)): a unique violation is
  `AlreadyExistsException`, and a refused write leaves the cache unchanged.
- The container check of [Design application code](design-application-code.md#wire-objects-together) passes after you add
  the registration.
