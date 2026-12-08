# Beatmap ingestion

Audience: Developers

Basil serves beatmaps only from its own storage. This page explains how a beatmapset gets in, what the server derives
from it, who may see it and what a beatmapset's state means.

## Why

A tournament server must be able to run a match on any map its operator chooses, including unranked and private ones,
without depending on a mirror that may not have the map or may change it. Basil therefore holds the beatmaps itself.
There is no mirror, no osu! API source and no redirect to ppy: what the server does not hold answers 404.

## What ingestion accepts

Ingestion accepts beatmapsets, as `.osz` archives. A single `.osu` file is not a unit: without its set the server cannot
tell who owns it, so a loose `.osu` is ignored. A folder that holds neither an archive nor files made from one is not a
beatmapset and is ignored too.

Three entries lead to the same pipeline. A loose `.osz` placed in the `Beatmapsets/` data directory is noticed by a
file watcher, which waits two seconds for the file to settle, and is then taken in. At startup a full scan reconciles the
directory with the database before the server serves clients: it takes in what appeared, forgets what vanished and
updates what changed while the server was off. An authorized user can also upload an `.osz` through the HTTP API. The
upload needs `Moderator`, is held by the `Beatmapsets` lock, and is limited by the upload size setting (100 MiB by
default). The only difference between the entries is that an upload of a set the server already holds is refused,
while the watcher and the scan update it.

An archive that cannot be read is refused on upload; in a scan its set is dropped from the index and its files stay. A set with the same difficulty twice
cannot be stored. When two archives of one scan claim the same set or beatmap, the first one wins and the other waits
for the next scan.

### Identity

Every difficulty is identified by the MD5 of its `.osu` file. A set is matched to one the server already holds by any of
its difficulty hashes, then by the folder it was found in, then by the online set id written in the archive. A matched
set is updated; otherwise a new one is made. A new set keeps the online set id of its archive when it has one, and
otherwise gets a local id counted up from 1 000 000 000; a beatmap id follows the same rule.

### State

A set carries three flags, set by a Moderator after ingestion.

| State | Values | Meaning |
| --- | --- | --- |
| Status | Pending, Ranked, Approved, Qualified, Loved | Decides whether the beatmap has a leaderboard (Ranked, Approved or Loved) and how osu!direct labels it. A new set is `Ranked`. It does not decide playability. |
| Visible | Visible or hidden | A hidden set is left out of search, listings and osu!direct, except for users with `Tournament` or `Moderator`. Anyone who asks for it by id or checksum still gets it. |
| Locked | Locked or not | A locked set cannot be deleted, and an ingestion that would change or replace it is refused. |

A set's content never changes through the API; only its state does.

## Source of truth

For a locally ingested beatmapset the filesystem is authoritative and the database is its index. Each set has one folder
that holds its archive exactly as given and the files made from it:

```text
Beatmapsets/
└── {id} Artist - Title/
    ├── archive.osz            the archive as it was given
    ├── archive-novideo.osz    the same archive without its video entries
    ├── storyboard.osb         the set's storyboard
    ├── versions/{md5}.osu     one file per difficulty
    ├── backgrounds/           files of the archive, under their sanitized names
    ├── audio/                 likewise, plus generated previews
    └── video/                 likewise
```

Names inside `backgrounds/`, `audio/` and `video/` keep their archive name, made safe for the file system; a second file
with the same name gets a numeric suffix (`-2`, `-3`). An archive moves into its set's folder only after it is validated.
A set whose archive or folder is gone is forgotten by the scan. If the files the server derives from an archive go
missing, the next full scan makes them again.

The `Beatmapsets` and `Beatmaps` rows describe this state for search and for the clients. They do not replace the files.

## Difficulty

Star rating, the other difficulty values and the object counts come from the osu! ruleset libraries, run by the
Rulesets module. A beatmap is stored first with no difficulty (`null`, "not calculated yet"). The import then asks for
every beatmap that has none and waits for the answers up to one deadline for the whole set (`beatmaps.beatmapWait`,
10 s). What arrived is stored; the rest stays `null` until its late answer is stored. A calculation that fails or runs
out of time (`beatmaps.performanceTimeout`, 30 s) leaves it `null`, and the osu! client is shown zeros for a `null`
difficulty. At startup the server asks again for the beatmaps that still have none, and a Developer can recompute every
beatmap with the `beatmapsets reload` console command or `POST /v1/beatmapsets/reload`; only one reload runs at a time.

Difficulty of a beatmap under a game mode and a set of mods is calculated when it is first needed and written to a file
under `Cache/Attributes`, one per beatmap checksum, mode and difficulty-affecting mods. A damaged file or one written by
another ruleset version is calculated again. Reading a beatmap never starts a calculation of its stored difficulty.

Star rating and pp are display-only. They do not affect score validation, leaderboards, match results or any gameplay
rule; see [Scores](../scores/scores.md).

## Audio previews

Audio previews are made from a set's audio when its files are stored, with libsndfile through NAudio. Previews are
optional: if libsndfile is missing or a preview fails, the failure is logged, that preview answers 404 and the rest of
ingestion and serving continues.

## Design

The file watcher, the startup scan and the upload all end in the same two classes of the Beatmaps module: the importer
for one uploaded archive and the scanner for the whole directory or one changed entry. Both first plan what an archive
means (a new set, an update, nothing), commit the records, and only then move the archive and write the derived files.
Locked sets and repeated claims are decided in the plan, so no entry has a path of its own. Persistence is described in
[Persistence](../development/persistence.md).

## Invariants

- The server answers only from what it holds; nothing is fetched from elsewhere.
- For a local set, the files are the truth and the rows are an index.
- A difficulty is `null` until it is calculated, never a guess.
- A hidden set is still served by id or checksum.
- An ingestion never changes a locked set.
- The same archive reaches the same result through every entry.

## Related code

- [`BeatmapsetImporter.cs`](../../../src/Basil.Application.Beatmaps/Logic/BeatmapsetImporter.cs): imports one uploaded archive
- [`BeatmapsetScanner.cs`](../../../src/Basil.Application.Beatmaps/Logic/BeatmapsetScanner.cs): reconciles the directory with the database
- [`BeatmapsetPlanner.cs`](../../../src/Basil.Application.Beatmaps/Logic/BeatmapsetPlanner.cs): decides what an archive means for the stored records
- [`BeatmapsetMatcher.cs`](../../../src/Basil.Application.Beatmaps/Logic/BeatmapsetMatcher.cs): matches an archive to a stored set and finds locks
- [`Beatmapsets.cs`](../../../src/Basil.Application.Beatmaps/Objects/Beatmapsets.cs): import, scan and the difficulty wait
- [`BeatmapsetRecord.cs`](../../../src/Basil.Domain/Beatmaps/BeatmapsetRecord.cs): ids, state and who may list a hidden set
- [`BeatmapsetStorageWatcher.cs`](../../../src/Basil.Infrastructure.Beatmaps/Workers/BeatmapsetStorageWatcher.cs): startup scan and change detection
- [`FileBeatmapsetNames.cs`](../../../src/Basil.Infrastructure.Beatmaps/Storage/FileBeatmapsetNames.cs): folder and file names
- [`BeatmapReloader.cs`](../../../src/Basil.Infrastructure.Beatmaps/Services/BeatmapReloader.cs): the difficulty reload
- [`BeatmapPreviewMaker.cs`](../../../src/Basil.Infrastructure.Beatmaps/Adapters/BeatmapPreviewMaker.cs): audio previews
- [`AttributeStorage.cs`](../../../src/Basil.Infrastructure.Rulesets/Storage/AttributeStorage.cs): the difficulty attribute files
- [`BeatmapRoutes.cs`](../../../src/Basil.Host.Rest/Routes/BeatmapRoutes.cs): the API routes for beatmapsets
