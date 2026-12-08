using Basil.Domain.Users;

namespace Basil.Application.Shared.Settings;

[Flags]
public enum Locks : byte
{
	None = 0,

	/// <summary>New accounts cannot be registered.</summary>
	Accounts = 1 << 0,

	/// <summary>New rooms cannot be opened.</summary>
	Rooms = 1 << 1,

	/// <summary>Beatmapsets cannot be uploaded.</summary>
	Beatmapsets = 1 << 2,

	/// <summary>Players cannot change their profile, avatar or password; staff still can.</summary>
	Profiles = 1 << 3
}

/// <summary>The rule of the server's locks: a lock holds the users who act on themselves; whoever holds the privilege that manages the locked area passes it (Tournament for rooms, Moderator for the other areas).</summary>
public static class LocksExtensions
{
	/// <summary>Gets whether an area is locked against an actor: the lock is set and the actor does not hold the privilege that manages the area; Owner passes no lock by itself.</summary>
	/// <param name="locks">The locks that are set.</param>
	/// <param name="area">The area to check.</param>
	/// <param name="actor">The effective privileges of the actor.</param>
	public static bool LocksOut(this Locks locks, Locks area, UserPrivileges actor)
	{
		var manager = area is Locks.Rooms ? UserPrivileges.Tournament : UserPrivileges.Moderator;
		return locks.HasFlag(area) && !actor.Allows(manager);
	}
}