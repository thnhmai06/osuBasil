namespace Basil.Domain.Users;

/// <summary>The privileges of an account; each flag owns a set of actions and nothing implies another flag.</summary>
[Flags]
public enum UserPrivileges : byte
{
	/// <summary>No privilege.</summary>
	None = 0,

	/// <summary>Every account holds it and it can never be removed: plays, chats, spectates, joins and creates rooms, submits scores and uploads. Manages nothing.</summary>
	Player = 1 << 0,

	/// <summary>People and content management: creates, changes, silences and deletes accounts that hold no staff privilege, grants Supporter, and manages content (beatmaps, channels, announcements, menu, FAQ, screenshots). Passes the Accounts, Profiles and Beatmapsets locks.</summary>
	Moderator = 1 << 1,

	/// <summary>The osu! supporter perks, such as osu!direct browsing; the holder is still an ordinary player.</summary>
	Supporter = 1 << 2,

	/// <summary>Staff management: the only privilege that grants and removes Moderator, Developer, Tournament and Owner, and the one needed besides the privilege of an action to act on another staff account. Nothing else.</summary>
	Owner = 1 << 3,

	/// <summary>System management: every section of the settings and the locks, diagnostics, recalculation, beatmap reloads, shutdown and restart. No power over people.</summary>
	Developer = 1 << 4,

	/// <summary>Multiplayer management: manages tournament rooms and holds the host's power in every normal room, uses the tourney client, reads every private tournament room and match, sees hidden beatmapsets and passes the Rooms lock. No power over accounts.</summary>
	Tournament = 1 << 5
}

/// <summary>Helpers for combining and checking <see cref="UserPrivileges" />.</summary>
public static class UserPrivilegesExtensions
{
	/// <summary>Every defined privilege: the set an administrator account holds.</summary>
	public const UserPrivileges All = UserPrivileges.Player | UserPrivileges.Moderator | UserPrivileges.Supporter |
	                                  UserPrivileges.Owner | UserPrivileges.Developer | UserPrivileges.Tournament;

	/// <summary>The staff privileges: an account that holds any of them is a staff account.</summary>
	public const UserPrivileges Staff = UserPrivileges.Moderator | UserPrivileges.Developer | UserPrivileges.Tournament |
	                                    UserPrivileges.Owner;

	/// <summary>The privileges a new account holds when none are named.</summary>
	public const UserPrivileges Default = UserPrivileges.Player | UserPrivileges.Supporter;

	extension(UserPrivileges held)
	{
		/// <summary>Checks that the held privileges include every privilege required; an empty requirement is always met.</summary>
		/// <param name="required">The privileges the action needs.</param>
		/// <returns><see langword="true" /> when every required privilege is held.</returns>
		public bool Allows(UserPrivileges required)
		{
			return (held & required) == required;
		}

		/// <summary>Gets whether the privileges let their holder read every tournament match, private ones included: Tournament only. Reading only; it gives no write in the room's chat and no management.</summary>
		public bool ReadsEveryTournamentMatch => (held & UserPrivileges.Tournament) != 0;
	}
}