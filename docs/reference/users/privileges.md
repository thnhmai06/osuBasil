# Privileges

Audience: Operators, Developers

This page lists each account privilege and the actions it owns. The values come from `UserPrivileges` and the actions
from the checks in the Application capabilities. How privileges combine, who may act on whom, and why the console is
exempt is explained in [Identity and privileges](../../explanation/users/identity-and-privileges.md). To grant or remove
privileges, see [Manage staff privileges](../../how-to/users/manage-staff-privileges.md).

## Flags

| Privilege | Value | Kind | Holds by default |
| --- | --- | --- | --- |
| `Player` | 1 | Base | Yes, always, and it cannot be removed |
| `Moderator` | 2 | Staff | No |
| `Supporter` | 4 | Perk | Yes |
| `Owner` | 8 | Staff | No |
| `Developer` | 16 | Staff | No |
| `Tournament` | 32 | Staff | No |

The values are the privilege bits of the osu! client. A staff account holds at least one of the four staff privileges.
Privileges are independent: holding one never implies another.

## What each privilege allows

| Privilege | Allows |
| --- | --- |
| `Player` | Play, chat, spectate, open and join normal rooms, submit scores, upload screenshots, browse and download beatmapsets from the osu! client. Manages nothing. |
| `Supporter` | The osu! supporter perks the client shows. No server action requires it. |
| `Moderator` | Manage accounts and content (the tables below). Passes the `Accounts`, `Profiles` and `Beatmapsets` locks. |
| `Developer` | Settings, locks, diagnostics, beatmap reloads and score pp recalculation. No power over people. |
| `Tournament` | Open and manage tournament rooms, hold the host's power in every normal room, sign in with the tourney client, read private tournament rooms and matches, see hidden beatmapsets. Passes the `Rooms` lock. No power over accounts. |
| `Owner` | Grant and remove `Moderator`, `Developer`, `Tournament` and `Owner`; act on a staff account besides the privilege of the action. Passes no lock. |

## Actions on accounts

"Self" means the actor's own account. "Player" means an account without a staff privilege; acting on a staff account
also needs `Owner`, and an Owner acts on other Owners too. Acting on BasilBot follows the same rule, except where noted.

| Action | Needs | Notes |
| --- | --- | --- |
| Register an account | Nobody | Refused while the `Accounts` lock is set |
| Create an account | `Moderator` | A staff privilege at creation also needs `Owner` |
| Delete an account | `Moderator` | Permanent; BasilBot cannot be deleted |
| Read a public profile | Any signed-in user | |
| Change name, country or avatar | Self, or `Moderator` on any account | Refused to everyone but a Moderator while the `Profiles` lock is set |
| Change a password | Self with the current password, or `Moderator` on any account | The `Profiles` lock applies; changing another account's password is logged |
| Set away message, friends-only messages | Self | |
| Add or remove friends and blocks | Self | |
| Set a rank | `Moderator` | Per mode, integer from 0; BasilBot cannot be ranked |
| Silence or unsilence | `Moderator` | Nobody on themselves; BasilBot cannot be silenced |
| Read another account's sessions | `Moderator` | Logged |
| Close another account's sessions | `Moderator` | Logged; BasilBot's sessions cannot be closed |
| Grant or remove `Supporter` | `Moderator` | |
| Grant or remove `Moderator`, `Developer`, `Tournament`, `Owner` | `Owner` | On any account; `Player` is never removed |
| List deleted accounts | `Moderator` | |

## Actions on content and the system

| Action | Needs |
| --- | --- |
| Upload, delete, hide, lock and set the status of beatmapsets | `Moderator` |
| List hidden beatmapsets | `Moderator` or `Tournament` |
| Reload beatmaps | `Developer` |
| Recalculate the pp of stored scores | `Developer` |
| Create, configure and delete general channels; list hidden channels | `Moderator` |
| Send announcements | `Moderator` |
| Message any user regardless of blocks and friends-only messages | `Moderator` |
| Change the menu, banners, seasonal backgrounds, icon and FAQ | `Moderator` |
| List and delete screenshots | `Moderator` |
| Read and change every section of the settings, including the locks | `Developer` |
| Clear caches, reset exception counters, collect garbage | `Developer` |
| Shut down the server | Console only; no account privilege grants it |

## Actions that belong to `Tournament`

| Action | Notes |
| --- | --- |
| Open a tournament room | Also needs `Player`; passes the `Rooms` lock |
| Manage a tournament room | Acts with the creator's authority in every tournament room, in no normal room |
| Act as host in a normal room | In every normal room, seated or not |
| Read a private tournament room and its match | Reading only |
| Sign in with the tourney client | A tourney session of an account that loses `Tournament` is closed |
| Re-enter a tournament room without its password | Also open to its creator and referees |

The rules of each room operation are in [Multiplayer](../../explanation/multiplayer/multiplayer.md).

## Locks

| Lock | Freezes | Passed by |
| --- | --- | --- |
| `Accounts` | Registration | `Moderator` |
| `Rooms` | Opening a room of either kind | `Tournament` |
| `Beatmapsets` | Uploading beatmapsets | `Moderator` |
| `Profiles` | Changing one's own name, country, avatar or password | `Moderator` |

A locked area answers `Locked`. The beatmapset file watcher keeps running under the `Beatmapsets` lock. Open rooms are not
touched by the `Rooms` lock.
