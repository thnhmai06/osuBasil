using Basil.Domain.Users;

namespace Basil.Domain.Tests;

public sealed class UserAuthorityTests
{
	private const UserPrivileges Player = UserPrivileges.Player;

	// docs/explanation/users/identity-and-privileges.md, "Authority over other accounts": an action on a staff account (Moderator, Developer, Tournament or
	// Owner) needs Owner besides the privilege of the action; an Owner acts on other Owners too.
	[Theory]
	[Trait("Technique", "DT")]
	[Trait("Story", "USR-10")]
	[Trait("Source", "identity-and-privileges.md")]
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
	[Trait("Story", "USR-6")]
	[Trait("Source", "identity-and-privileges.md")]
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
	[Trait("Story", "USR-6")]
	[Trait("Source", "identity-and-privileges.md")]
	[InlineData(UserPrivileges.None)]
	[InlineData(UserPrivileges.Player)]
	[InlineData(UserPrivileges.Moderator)]
	[InlineData(UserPrivileges.Owner)]
	public void Everyone_CoversAPlayerThatHoldsNoStaffPrivilege(UserPrivileges actor)
	{
		UserAuthority.Covers(actor, Player | UserPrivileges.Supporter).Should().BeTrue();
	}

	// Complete U1 decision table 3.1A (BB-192 to BB-206) covering all 6 privilege flags and None.
	[Theory]
	[Trait("Technique", "DT")]
	[Trait("Story", "USR-10")]
	[Trait("Source", "tests/Design/black-box.md")]
	[InlineData("BB-192", UserPrivileges.Owner | Player, Player | UserPrivileges.Supporter, true)]
	[InlineData("BB-193", UserPrivileges.Owner | Player, Player | UserPrivileges.Moderator, true)]
	[InlineData("BB-194", UserPrivileges.Owner | Player, Player | UserPrivileges.Developer, true)]
	[InlineData("BB-195", UserPrivileges.Owner | Player, Player | UserPrivileges.Tournament, true)]
	[InlineData("BB-196", UserPrivileges.Owner | Player, Player | UserPrivileges.Owner, true)]
	[InlineData("BB-197", UserPrivileges.Moderator | Player, Player | UserPrivileges.Supporter, true)]
	[InlineData("BB-198", UserPrivileges.Moderator | Player, Player | UserPrivileges.Moderator, false)]
	[InlineData("BB-199", UserPrivileges.Moderator | Player, Player | UserPrivileges.Developer, false)]
	[InlineData("BB-200", UserPrivileges.Moderator | Player, Player | UserPrivileges.Tournament, false)]
	[InlineData("BB-201", UserPrivileges.Moderator | Player, Player | UserPrivileges.Owner, false)]
	[InlineData("BB-202", UserPrivileges.Moderator | Player, Player | UserPrivileges.Supporter | UserPrivileges.Tournament, false)]
	[InlineData("BB-203", UserPrivileges.Developer | Player, Player | UserPrivileges.Supporter, true)]
	[InlineData("BB-204", UserPrivileges.Tournament | Player, Player | UserPrivileges.Moderator, false)]
	[InlineData("BB-205", Player | UserPrivileges.Supporter, Player | UserPrivileges.Supporter, true)]
	[InlineData("BB-206", UserPrivileges.None, Player | UserPrivileges.Owner, false)]
	public void BB_192_To_206_Covers_MatchesDecisionTable(string caseId, UserPrivileges actor, UserPrivileges target,
		bool expected)
	{
		UserAuthority.Covers(actor, target).Should().Be(expected, caseId);
	}

	// Full 6x6 matrix across every single UserPrivileges flag (Owner, Moderator, Developer, Tournament, Supporter, Player).
	public static TheoryData<UserPrivileges, UserPrivileges, bool> FullPrivilegeMatrix()
	{
		UserPrivileges[] all =
		[
			UserPrivileges.Player,
			UserPrivileges.Supporter,
			UserPrivileges.Moderator,
			UserPrivileges.Developer,
			UserPrivileges.Tournament,
			UserPrivileges.Owner
		];
		var data = new TheoryData<UserPrivileges, UserPrivileges, bool>();
		foreach (var actor in all)
			foreach (var target in all)
			{
				var targetIsStaff = target is UserPrivileges.Moderator or UserPrivileges.Developer
					or UserPrivileges.Tournament or UserPrivileges.Owner;
				var expected = !targetIsStaff || actor == UserPrivileges.Owner;
				data.Add(actor, target, expected);
			}
		return data;
	}

	[Theory]
	[MemberData(nameof(FullPrivilegeMatrix))]
	[Trait("Technique", "DT")]
	[Trait("Story", "USR-10")]
	[Trait("Source", "identity-and-privileges.md")]
	public void BB_192_To_206_Covers_MatchesFullSixBySixPrivilegeMatrix(UserPrivileges actor, UserPrivileges target,
		bool expected)
	{
		UserAuthority.Covers(actor, target).Should().Be(expected, $"actor={actor}, target={target}");
	}
}
