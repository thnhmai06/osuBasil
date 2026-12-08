namespace Basil.Domain.Users;

/// <summary>The rule that decides on which accounts an actor may act: a staff account needs the actor to hold Owner besides the privilege of the action.</summary>
public static class UserAuthority
{
	/// <summary>Checks whether an actor that holds the actor privileges may act on an account that holds the target privileges, apart from the privilege of the action itself.</summary>
	/// <param name="actor">The privileges of the account that acts.</param>
	/// <param name="target">The privileges of the account acted on.</param>
	/// <returns><see langword="true" /> when the target holds none of Moderator, Developer, Tournament and Owner, or the actor holds Owner (an Owner acts on other Owners too).</returns>
	public static bool Covers(UserPrivileges actor, UserPrivileges target)
	{
		return (target & UserPrivilegesExtensions.Staff) == 0 || actor.Allows(UserPrivileges.Owner);
	}
}
