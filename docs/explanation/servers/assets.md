# Assets

Audience: Developers

Basil serves the pictures and menu content of the osu! (stable) client from the picture hosts `a.`, `b.`, `assets.` and
`osu.` (for screenshots). This page explains why they share one middleware, what each host serves, how the beatmapset
cover variants are made, and how the server refers to an asset.

## Why one middleware

Every picture is a stored file served as it is, with a content type, conditional-request support and a cache lifetime.
The query string is ignored, so a client cannot ask for another size or format and a request never costs more than
reading a file. The only extra work is the fixed set of beatmapset cover sizes, each made once. The osu! client
hardcodes these hosts and paths, so their URLs are part of the osu! (stable) protocol and do not change.

The picture hosts are read-only. Every change to an asset is a write on `api.` with a token that carries the matching
privilege (`/v1/menu/...`, `/v1/users/{id}/avatar`, `/v1/screenshots`).

## What each host serves

| Host | Path | Serves |
| --- | --- | --- |
| `assets.` | `/menu-content.json` | the main-menu banner manifest |
| `assets.` | `/menu/banners/{file}`, `/menu/seasonals/{file}`, `/menu/icon` | menu images |
| `assets.` | `/beatmapsets/{id}/covers/{variant}.jpg` | cover variants `cover`, `card`, `list`, `slimcover` |
| `b.` | `/thumb/{id}.jpg`, `/thumb/{id}l.jpg` | beatmapset thumbnail, and its large form |
| `b.` | `/preview/{id}.mp3` | the preview clip of a beatmapset |
| `a.` | `/{userId}` | the user's avatar, or the default avatar |
| `osu.` | `/ss/{name}` | an uploaded screenshot |

The beatmapset files (audio, video, archive, storyboard) are not served from the picture hosts. They are routes of
`api.` under `/v1/beatmapsets` and `/v1/beatmaps`.

`/menu-content.json` is the manifest the client fetches at start-up. Its path and field names are fixed by the client,
including the PascalCase `IsCurrent`. A banner whose stored image is missing is left out of the manifest, while the HTTP
API and the console still list it so it can be deleted. A fresh install has one banner, always current and opening the
project's GitHub page, and one seasonal background, both shipped with the program. `osu-getseasonal.php` on the `osu.`
host lists the seasonal images as absolute URLs on the `assets.` host of the domain the client called.

A banner is uploaded at double resolution. A PNG or JPEG is stored as `name@2x` and as a half-size `name`, and the
manifest names the half-size one; a GIF or WebP is stored as uploaded, under `name` only. The osu! client may add or drop
the `@2x` of the name it asks for, so `/menu/banners/{file}` answers with the other copy when the named one is missing.

Every served picture carries a `Content-Type` read from the first bytes of the file and never from its name, an `ETag`
and `Last-Modified` (a conditional request answers `304`), `X-Content-Type-Options: nosniff`, and
`Cache-Control: public,max-age=604800` (seven days). Avatars use `max-age=300` because users replace them, and so do
preview clips. A stored file that is not a PNG, JPEG, GIF, WebP or BMP picture is answered `404`. A request the
middleware cannot serve, such as a private beatmapset or a missing file, falls through to the routes of the host.

The picture families that `assets.ppy.sh` offers for profile covers, team flags, badges, contests and artists are not
served, because Basil has none of those systems ([What Basil is](what-basil-is.md)).

## Beatmapset cover variants

The client asks for covers by bare path and never sends a size. Each variant has a fixed size and is cropped to fill it:

| Variant | Size |
| --- | --- |
| `cover` | 900 x 250 |
| `card` | 400 x 140 |
| `list` | 150 x 150 |
| `slimcover` | 1920 x 360 |
| thumbnail | 80 x 60 |
| large thumbnail | 160 x 120 |

A variant is made from the background of the set the first time it is asked for, as a JPEG in `Cache/Covers/<set id>/`.
Concurrent requests for the same variant share one run, and the file is written under a temporary name and moved into
place. Only PNG and JPEG backgrounds up to 8192 pixels on a side and 16 megapixels are decoded, because backgrounds come
from uploaded archives; any other background has no cover and its request is `404`. The covers of a set are deleted with
the set, when its files are cleared and when its background is saved, and a variant older than the background it came
from is made again. The sizes are approximations of the osu! website, which Basil does not copy exactly.

## Referring to an asset

The server names an asset with a `ContentReference` of the Domain, never with a bare string or URI. A reference is
either the path of a file the server stores, relative to the data directory (`Menu/Banners/summer.png`), so it stays
valid when the installation moves to another machine, or the absolute `http` or `https` address of an asset hosted
elsewhere, kept exactly as given and never copied. A path is canonical: `\` becomes `/`, empty and `.` segments are
dropped, and a rooted path, a `..` segment, a drive, another scheme or a control character is rejected. A banner's image
and the menu icon are stored in the database as the text of the reference.

## Design

The middleware (`ImageServingMiddleware`) runs before endpoint routing and checks the host label before the path. It only
routes: it sends a message (`OpenContentImage`, `OpenAvatarImage`, `OpenBeatmapsetCover`) and writes the `ImageFile` that
comes back. `ImageAdmissionMiddleware` admits each picture request as work class `Asset`, which meets only a capacity
([Gateway](gateway.md)). Stored files leave through `StoredFile`, so nginx streams them in a deployment ([Edge](edge.md)).

Each kind of stored asset has a storage contract with list, save and delete (banners, seasonals, icon, screenshots). The
storages keep no content in memory: the directory is the index and is read when asked. Clients never read through a
storage; the host serves each asset directory under its fixed public path and never exposes the whole `Data/` folder,
which also holds replays and the FAQ. A reference to an external address is handed to the client unchanged.

Menu assets live in `Data/Menu/Banners/`, `Data/Menu/Seasonals/` and `Data/Menu/Icon/` (one file), screenshots in
`Data/Screenshots/` under a new UUIDv7 name with the upload's extension. Banner metadata (image, link, window) is in the
database; seasonal images are only a directory listing, so an image placed there is served at once. The default avatar
is an embedded resource. An uploaded avatar is accepted only when its content is a PNG or JPEG of at most the
`uploads` settings `avatarMaxSide` pixels per side and `avatarMaxSize` bytes, whatever its name says, and a refused upload
leaves the previous avatar in place. [Persistence](../development/persistence.md) describes the storage model.

## Invariants

- Every picture goes through the one middleware and ignores the query string.
- The content type comes from the bytes of the file.
- The picture hosts only read; every write is on `api.`.
- A large payload never passes through a cache, and the cover cache is rebuilt on demand.

## Related code

- [`ImageHosts.cs`](../../../src/Basil.Host.Rest/Images/ImageHosts.cs): admission and the middleware order
- [`ImageProviders.cs`](../../../src/Basil.Host.Rest/Images/ImageProviders.cs): the picture routes, the preview and the menu manifest
- [`BeatmapsetCovers.cs`](../../../src/Basil.Infrastructure.Beatmaps/Storage/BeatmapsetCovers.cs): the cover variants
- [`ImageFiles.cs`](../../../src/Basil.Infrastructure.Shared/Storage/ImageFiles.cs): detecting the picture type
- [`MenuRoutes.cs`](../../../src/Basil.Host.Rest/Routes/MenuRoutes.cs): writing the menu assets
- [`ContentReference.cs`](../../../src/Basil.Domain/Content/ContentReference.cs): the asset reference
- [`MenuBanner.cs`](../../../src/Basil.Domain/Content/MenuBanner.cs): banner metadata
- [`src/Basil.Infrastructure.Content/Storage/`](../../../src/Basil.Infrastructure.Content/Storage/): the file storages
