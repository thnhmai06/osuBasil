using Basil.Domain.Users;

namespace Basil.Domain.Tests;

public sealed class UserAuthorityTests
{
	private const UserPrivileges Player = UserPrivileges.Player;

	// docs/explanation/users/identity-and-privileges.md, "Authority over other accounts": an action on a staff account (Moderator, Developer, Tournament or
	// Owner) needs Owner besides the privilege of the action; an Owner acts on other Owners too.
	[Theory]
	[Trait("Technique", "DT")]
	[InlineData(UserPrivileges.Moderator)]
	[InlineData(UserPrivileges.Developer)]
	[InlineData(UserPrivileges.Tournament)]
	[InlineData(UserPrivileges.Owner)]
	public void Owner_CoversEveryStaffAccount(UserPrivileges staff)
	{
		UserAuthority.Covers(UserPrivileges.Owner | Player, staff | Player).Should().BeTrue();
	}

	[Theory]
	[Trait("Technique", "DT")]
	[InlineData(UserPrivileges.Moderator)]
	[InlineData(UserPrivileges.Developer)]
	[InlineData(UserPrivileges.Tournament)]
	[InlineData(UserPrivileges.Owner)]
	public void WithoutOwner_CoversNoStaffAccount(UserPrivileges staff)
	{
		UserAuthority.Covers(UserPrivileges.Moderator | Player, staff | Player).Should().BeFalse();
	}

	[Theory]
	[Trait("Technique", "DT")]
	[InlineData(UserPrivileges.None)]
	[InlineData(UserPrivileges.Player)]
	[InlineData(UserPrivileges.Moderator)]
	[InlineData(UserPrivileges.Owner)]
	public void Everyone_CoversAPlayerThatHoldsNoStaffPrivilege(UserPrivileges actor)
	{
		UserAuthority.Covers(actor, Player | UserPrivileges.Supporter).Should().BeTrue();
	}
}
