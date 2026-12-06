# W19: authority over users, privileges, sessions

Source: `plans/review/release-1.0.md` F-146 to F-153, F-156, F-127, C1 (F-130); specification
`docs/user-stories.md` ("Roles", "Authority over users", ACC-1 to ACC-10, USR-1 to USR-12, "Content and system",
"Capacity and limits"). The stories win over older text.

Runs beside W18 (rooms) in its own worktree. **Do not touch** `Basil.Domain/Multiplayer/`,
`Basil.Application.Multiplayer/`, `Basil.Application.Chat/`, `Basil.Infrastructure.Bot/`. Keep the signature of
`IActor.Outranks(UserPrivileges granted, UserPrivileges target)`; only the rule behind it changes.

## Decisions (fixed, do not reopen)

1. **"Under" is a Domain rule.** New `Basil.Domain/Users/UserAuthority.cs`, a static class with
   `public static bool Covers(UserPrivileges actor, UserPrivileges target)`:
   * actor holds `Owner` → true when the target does not hold `Owner`;
   * actor holds `Moderator` → true when the target holds none of `Moderator`, `Developer`, `Tournament`, `Owner`;
   * otherwise false (Developer, Tournament, Supporter, Player cover nobody).
   `IActor.Outranks` default body returns `UserAuthority.Covers(granted, target)`; its summary describes "under".
   `OperatorSession.Outranks` stays `true` (the console is above everyone). `UserActionResult.NotOutranking` keeps
   its name; its summary becomes "The target is not under the caller's authority."
2. **`Player` is never removed.** Domain: `UserData.Privileges` setter throws `ArgumentOutOfRangeException` for a set
   without `Player` (a broken precondition). The capabilities answer a new `UserActionResult.PlayerRequired` (append
   at the end of the enum, summary "The privileges asked for lack `Player`, which every account holds.") before
   calling it.
3. **No privilege implies another.** Delete `UserPrivilegesExtensions.Completed()` and every call
   (`ScopedUser.cs:112`, `ScopedUserPrivileges.cs:9`). Fix the `Tournament` summary in `UserPrivileges.cs` to the
   stories' text (manages tournament rooms and the people in them, tourney client, sees hidden beatmapsets).
   Rewrite every flag summary from the "Account privileges" table.
4. **Who may change privileges** (`ScopedUserPrivileges.SetAsync` and the privileges part of `ScopedUser.UpdateAsync`,
   one shared private method, not two copies):
   * target must be under the actor (`Guard`), BasilBot refused as today;
   * the change (old XOR new) is only `Supporter` → needs `Moderator` or `Owner`;
   * any other bit changes → needs `Owner`;
   * new set lacks `Player` → `PlayerRequired`;
   * drop the "actor must hold every bit it grants" check (USR-10: Owner grants every privilege). Keep that check only
     for account creation (ACC-3, `ScopedSessionRegistry.CreateAccountAsync`).
5. **Moderator manages users under them (USR-6, USR-8).** Replace `UserPrivileges.Owner` by `UserPrivileges.Moderator`
   as the privilege needed to act on another account in: `ScopedUserProfile.GuardAsync` (name, country, avatar),
   `ScopedUserCredentials` (password, both methods), `ScopedUserSessions.CloseAsync`/`CloseAllAsync`. Owner passes
   too because the check becomes "holds Moderator or Owner": add `ScopedUser.ManagesPeople` (`!Lacks(Moderator)` or
   `!Lacks(Owner)`) and use it; the "under" rule then decides the target. Reading another user's sessions keeps its
   current privilege.
6. **`Profiles` lock exempts Moderator and above** (USR-2, decision 20): every `IsLockedAsync(Locks.Profiles, ...)`
   call passes the exemption as "Moderator or Owner" (change `IsLockedAsync` to take a predicate or add
   `IsProfilesLockedAsync()` on `ScopedUser`; pick one and use it everywhere).
7. **Default privileges are fixed** (ACC-1, F-152): new accounts get `UserPrivilegesExtensions.Default`
   (`Player | Supporter`). Remove `Accounts.DefaultPrivileges` from `ServerSettings` and its uses
   (`AccountRules.cs:38`, `ScopedSessionRegistry.cs:40`, `ScopedServerSettings.cs:32-33`), the settings schema,
   `appsettings.json` / shipped settings JSON if present, the console and REST settings views. Unreleased: no data
   migration step.
8. **Password at least 8 characters** (ACC-7, F-153). Domain `Basil.Domain/Users/PasswordRules.cs`:
   `public const int MinLength = 8; public static bool IsValid(string password)` (length ≥ 8 and ≤ 128 code units;
   bancho.py `app/services/accounts.py` caps at 32: keep 128, the stories give only the minimum). The plain text
   reaches Application: registration (`RegisterAccount` message and `AccountRegistration`), account creation
   (`CreateAccount`), and password change (`ChangeUserPassword`) carry `string Password` instead of an `Md5Hash`;
   Application checks `PasswordRules.IsValid`, answers a new `UserActionResult.PasswordTooShort`
   (registration has its own result enum: add the member there too) and only then hashes to md5. The osu! sign-in
   path still carries the md5 the client sends. Hosts stop hashing for these three messages.
   Every reply text for the new outcomes goes through the surface's reply class (`OutcomeTexts`, `StableReplies`,
   console replies).
9. **Sessions** (ACC-4 to ACC-6, F-146, F-147): `SessionRules.ReplaceableAfter` 10 s; `ExpiresAfter`: Api 8 h,
   every other type 300 s; `IsExclusive`: false for `StableTourney` and `Api`. Update the summaries.
10. **bcrypt** (ACC-10, F-127): `EfCredentialRepository` hashes with work factor 10 (`HashPassword(value, 10)`, also
    the absent-account hash) and remembers successful checks: keep in the cache-aside entry the stored hash together
    with the md5 that last verified against it; a later `VerifyAsync` with the same md5 and the same stored hash
    answers true without `BCrypt.Verify`. `CreateOrUpdateAsync` and `DeleteAsync` already drop the entry.
11. **Content and settings** (F-156, "Content and system" table in the stories): menu (`ScopedServer.MayChangeMenu`),
    banners, seasonal backgrounds, icon, FAQ need `Moderator` instead of `Owner`. In `ScopedServerSettings`, the
    people sections (registration open, sign-in failure limits, registrations per hour, REST mutations, streams per
    user, the `Profiles` and `Rooms` locks, the tournament room limit when it exists) need `Moderator`; the technical
    sections keep `Developer`. Read the stories' table and list in your report which section got which privilege.
12. **C1**: `Basil.Host.Cli/Commands/UserCommands.cs:152` `--admin` gives
    `Player | Supporter | Moderator | Developer | Tournament | Owner` only when the actor may; replace
    `UserPrivilegesExtensions.All` there by the explicit set and leave `All` for `OperatorSession`.

## Out of scope

Rooms, chat, BasilBot commands (`!silence` is W22), Gateway. Silence rules stay as they are except that they use the
new "under" rule through `Outranks`.

## Docs (same commit)

`docs/for-agents/identity-privileges.md`, `docs/for-developers/privileges.md`: the privilege tree, "under", default
privileges, no privilege implies another, no restriction. `AGENTS.md` section "Authority" only where it states the
user privilege rules. Link to `docs/user-stories.md` instead of restating tables.

## Rules for the implementer

* Read `AGENTS.md` and `docs/for-agents/application-design.md` first. Use Rider MCP (`mcp__mcpm_rider__*`, load with
  ToolSearch `select:`) for find-usages and renames, and `mcp__mcpm_codegraph__codegraph_explore` to read code.
* Build only: `dotnet build Basil.slnx -c Release --nologo -v q`. No tests. No commit, no `git add`.
* No `.ConfigureAwait(false)`, no reformatting of untouched lines, tabs as the files use, keep final newlines.
* Write a report to `/tmp/claude-1000/w19-report.md`: files changed, each decision → where, anything you could not do.
