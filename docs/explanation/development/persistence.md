# Persistence

Audience: Developers

This page explains how Basil keeps data: what lives in memory, what lives in PostgreSQL, what lives in files, and the
rules that make a write trustworthy. Read it before you touch a repository, a storage, a registry or anything under
`Basil.Infrastructure.Shared`. To add a repository, a storage or a migration, follow
[Add persistence](../../how-to/development/add-persistence.md).

## Why writes are awaited

Basil runs one server process for one deployment, and nothing else writes its database. A write that returns before the
database has committed it hides a failure from the caller, and the queue that holds such writes needs ordering, retry and
drain logic of its own. So a repository write is finished when the call returns, and a refused write is the caller's to
handle.

The live state a player depends on, such as the room being played and the online user, is not read from the database.
Play therefore continues while the database is briefly unreachable. What needs the database, such as a new account or a
stored score, waits for it or fails. Anything that is not a record, such as replays, avatars, beatmapsets and menu
images, is a file and never goes through the database.

## The three stores

A store holds one kind of data and is reached through a contract in the module's Application project. Its implementation
is in the module's Infrastructure project.

| Store | Folder | Holds | Source of truth for |
| --- | --- | --- | --- |
| Registry | `Registry/` | live runtime objects in RAM (`UserRegistry`, `Lobby`, the channel registries) | what is running |
| Repository | `Persistence/` | durable records, every operation awaiting the database | what survives a restart |
| Storage | `Storage/` | files and media (beatmapsets, replays, avatars, banners) | stored files; the file system is the index |

A registry stores nothing durable and owns the operations on what it holds. A repository returns a fresh record from every
read and keeps none, so the live object in a registry is the truth of the running server, and a change to an account is
stored first and applied to the live record afterwards. A storage lists lazily and serves the server's own reads;
clients get stored assets from the asset host (see [Assets](../servers/assets.md)).

Relationships between users live in `RelationshipRegistry`. It loads a user's friends and blocks once, on first need, and
never unloads them. A write goes to the repository first and then to memory, and the questions that depend on a
relationship (presence filter, message delivery, spectating, room invites) are answered from memory.

## The contract

### PostgreSQL through Entity Framework Core

PostgreSQL is the only database. Persistence is Entity Framework Core with LINQ and row objects (`XxxRow` entities, never
the Domain types). There is no SQL text anywhere: no Dapper, no `FromSql`, `ExecuteSql` or `SqlQuery`, no
`HasComputedColumnSql`, no `migrationBuilder.Sql` and no `NpgsqlCommand`.

Because PostgreSQL is the only provider, a module's Infrastructure project may reference
`Npgsql.EntityFrameworkCore.PostgreSQL` and use its features through EF Core's API: `timestamptz`, `inet` for addresses,
`jsonb` for JSON, `citext` for names matched case-insensitively, and `EF.Functions.ILike` over GIN trigram indexes
(`pg_trgm`). A unique name among live accounts is the nullable unique `active_name` column, because a filtered index would
need SQL text. Prefer EF Core's general API when it gives the same contract.

### What is stored

Tables use snake_case names and every time is `timestamptz` in UTC. MD5 values are lowercase hex text, and an asset is
stored as the canonical text of its `ContentReference`.

| Group | Tables |
| --- | --- |
| Accounts | `users`, `relationships`, `moderation_log` |
| Sessions | `credentials`, `sessions` |
| Server | `settings`, `channels`, `menu_banners` |
| Beatmaps | `beatmapsets`, `beatmaps`, and the counters for local ids |
| Multiplayer | `matches`, `rounds`, `match_events`, `round_scores` |
| Scores | `scores`, `user_stats` |

A match is separated from what changes per round. Beatmap, mode, mods, team type and win condition can change every
round, so they live on `rounds`, and a round refers to its beatmap by content hash. Which round a score was played in is
the relation `round_scores`, so the score stays a record of its player. What was decided for a round is stored as JSON in
`rounds.result` when it is decided.

```text
matches ──┬── match_events        lifecycle history
          └── rounds (match_id, number)
                 └── round_scores ──► scores
```

### Invariants

- A repository change returns when the database has committed it, and a failure reaches the caller.
- A change that stores several rows together runs in one transaction. When the rows live in different module databases no
  transaction covers both, so the moderation-log entry is appended first.
- A unique violation becomes `AlreadyExistsException`, or `false` for a rename.
- A child refers to a parent only once the parent is committed. Appended records (logins, match events) carry no business
  id and the database assigns it.
- A score attaches to the round it was played in, and only when it was played on that round's beatmap.
- A beatmap is referenced by content hash. Deleting a beatmapset deletes its beatmaps through the foreign key.
- `user_stats` is not derived from `scores`. The per-mode totals are kept as they are.
- A stored row is trusted: rows are written only by the server through the Domain, so a row that breaks a Domain rule on
  load is a fault of the database and the read throws. The exception is configuration an operator edits by hand (settings
  and menu banners): an unreadable value is logged and the default kept, or the banner left out, so the server still
  starts.
- A listing is bounded. A collection read in full (a user's relationships, a match's events, a set's beatmaps) reads at
  most `ListLimits.Ceiling` rows.

## Design

### Reads and writes

`DatabaseSession` (`src/Basil.Infrastructure.Shared/Persistence`) is the one helper a repository uses. `ReadAsync` runs a bounded
query on a context of its own and takes a cancellation token. `WriteAsync` creates a context whose commit is confirmed,
runs the change, saves what it added or modified, and disposes; `TransactAsync` does the same inside one transaction. A
write takes no token and is never cancelled. `ExecuteUpdate` and `ExecuteDelete` run on their own.

Opening the connection is retried three times after 50, 200 and 800 ms. The change itself runs once and is never retried,
so a committed insert cannot be duplicated. Every failure other than a unique violation reaches the caller unchanged. At
most `Basil:Database:Write:PoolSize` connections write at once (8 by default), and at most twice the processor count of
reads run at once. Reads use `ConnectionStrings:Read`, which falls back to the write string when empty, so a replica can
serve them. Writes and migrations use `ConnectionStrings:Write`.

A row with a single owner, such as a credential or a session, is written last-write-wins. Counters and aggregates, such as
user stats and score totals, use a column-level `ExecuteUpdate` and never read, modify and write back.

### Cache-aside

A small record read on every request may be cached with `CacheAside<TKey, TValue>` (`src/Basil.Infrastructure.Shared/Registry`).
`GetAsync(key, load)` fills the cache on a miss, and an absent record is never cached. The repository calls `Remove(key)`
only after the awaited write succeeded, so a refused write leaves the cache unchanged, and a value loaded while its entry
is being removed is not cached. Large or streamed data never passes through a cache: `.osz` archives, images and replays.

### Query records

A query record that a user searches with (`UserQuery`, `BeatmapQuery`, `MatchQuery`) is `IParsable<T>`. Every criterion,
a state included, is written in the search text (`deleted=1`, `hidden=0`, `private=1`, `mode=taiko`,
`privilege=player,supporter`). A state is a `bool?` where `null` means both. Every caller narrows a query to the asker with
`LimitTo` before it uses it, so a state the asker may not see is set to what a user without that privilege sees. A caller
that serves match-owned data to a user checks `ScopedLobby.CanViewAsync` first, because the match repositories are plain
storage and do not gate. A query used without `LimitTo` shows everything, so only the server's own work skips it.

### Module schemas and migrations

Each module has its own `DbContext`, row configuration set and migration history `__ef_migrations_<module>`. Row
configurations are `IEntityTypeConfiguration<TRow>` classes in the context's namespace, and
`ContextModel.ApplyModuleConfigurations` finds them. Because a module's Infrastructure never references another module, a
context that needs a foreign key to another module's table maps the principal as a shared-type entity
(`ContextModel.MapUsersReference`, `MapScoresReference`), excluded from its own migrations. The generated constraint is the
same as with a row type.

At startup `DatabaseMigrator` applies the module migrations in foreign-key order: Users, Sessions, Rulesets (no tables),
Beatmaps, Content, Shared (the `settings` table), Scores, Multiplayer, Chat. The order comes from the foreign keys between
the module databases and not from project references. A start is refused when the database holds a migration the program
does not know.

The design-time factories and the migrations live in `Basil.Infrastructure.Persistence`, one folder per module. Only
`Basil` references that project, so the migrations travel with the server, and each module Infrastructure project sees its
`DbContext` types through `InternalsVisibleTo`. The id counters belong to the module that owns the table, and the seeded
channels belong to Chat. A fixed-id system account, BasilBot with id 1, is taken over when it exists and created when it
does not, by startup code. Every other account id comes from a counter that starts at 2.

### Data and Cache directories

`Data/` is the one persistent volume, at a fixed place beside the executable. It holds the configuration files,
`metadata.json`, `Localizations/` and every stored file. `Cache/` holds what is rebuilt on demand, and `Logs/` and `Temp/`
sit beside them. A shipped file is copied into `Data/` only where it is missing and never overwrites. A start is refused on
a `Data/` layout newer than the program knows. [Configuration](../../reference/servers/configuration.md) lists the paths.

### Uploads and streaming

An upload is judged before its bytes are taken. The caller is authorized before the body is read. A declared length above
the limit of that kind of upload is refused at once. The host reads the body as a stream (`UploadRequest` sets the limit
and the minimum data rate of the route's kind, `UploadForm` reads the multipart body, `GuardedUploadStream` checks the
first bytes and counts the rest), and the connection is cut on a mismatch, on too many bytes or on a sender that is too
slow. A refusal is logged and nothing is kept.

Application hands the stream to the storage port. The storage writes it into a temporary file next to the target (for
example `DataStorage.SaveAsync`), lets a check judge that file (`DataStorage.SaveCheckedAsync` for images), and moves it
into place atomically. A replay is written with its header around the submitted frames in that one pass. No part of an
uploaded name becomes a path, and a name written from untrusted input avoids the names Windows reserves for devices. A file
under a top-level `.incoming_` name is being written or set aside, is never listed or watched, and keeps moves on one
volume. The kind of a file is trusted from a known extension and probed from its content only when the extension is
unknown or the size is needed. [Beatmap ingestion](../beatmaps/beatmap-ingestion.md) describes the beatmapset storage and
[Assets](../servers/assets.md) the served files.

## Related code

- [`DatabaseSession.cs`](../../../src/Basil.Infrastructure.Shared/Persistence/DatabaseSession.cs), [`Database.cs`](../../../src/Basil.Infrastructure.Shared/Persistence/Database.cs), [`DatabaseMigrator.cs`](../../../src/Basil.Infrastructure.Shared/Persistence/DatabaseMigrator.cs), [`ContextModel.cs`](../../../src/Basil.Infrastructure.Shared/Persistence/ContextModel.cs): the shared persistence helpers
- [`CacheAside.cs`](../../../src/Basil.Infrastructure.Shared/Registry/CacheAside.cs): the cache-aside helper
- [`UsersDbContext.cs`](../../../src/Basil.Infrastructure.Users/Persistence/UsersDbContext.cs), [`EfModerationLogRepository.cs`](../../../src/Basil.Infrastructure.Users/Persistence/EfModerationLogRepository.cs): a context and a repository to copy
- [`src/Basil.Infrastructure.Persistence/`](../../../src/Basil.Infrastructure.Persistence/): design-time factories and migrations
- [`DependencyInjection.cs`](../../../src/Basil/DependencyInjection.cs): `AddBasilStorage()` registers the module migrations in order
