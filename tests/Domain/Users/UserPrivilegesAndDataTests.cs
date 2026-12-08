using Basil.Domain.Users;

namespace Basil.Domain.Tests.Users;

public sealed class UserPrivilegesAndDataTests
{
	private static readonly UserPrivileges[] SinglePrivileges =
	[
		UserPrivileges.Player,
		UserPrivileges.Moderator,
		UserPrivileges.Supporter,
		UserPrivileges.Owner,
		UserPrivileges.Developer,
		UserPrivileges.Tournament
	];

	// docs/explanation/users/identity-and-privileges.md: bits are independent; no privilege implies another.
	[Fact]
	[Trait("Technique", "DT")]
	[Trait("Story", "USR-10")]
	[Trait("Source", "identity-and-privileges.md")]
	public void Privileges_NoFlagImpliesAnyOtherFlag()
	{
		foreach (var held in SinglePrivileges)
		{
			held.Allows(UserPrivileges.None).Should().BeTrue($"{held} should satisfy empty requirement");
			held.Allows(held).Should().BeTrue($"{held} should allow itself");

			foreach (var other in SinglePrivileges.Where(p => p != held))
				held.Allows(other).Should().BeFalse($"{held} must never imply {other}");
		}
	}

	[Theory]
	[Trait("Technique", "DT")]
	[Trait("Story", "TR-13")]
	[Trait("Source", "identity-and-privileges.md")]
	[InlineData(UserPrivileges.None, false)]
	[InlineData(UserPrivileges.Player, false)]
	[InlineData(UserPrivileges.Supporter, false)]
	[InlineData(UserPrivileges.Moderator, false)]
	[InlineData(UserPrivileges.Developer, false)]
	[InlineData(UserPrivileges.Owner, false)]
	[InlineData(UserPrivileges.Tournament, true)]
	public void Privileges_ReadsEveryTournamentMatch_OnlyForTournament(UserPrivileges held, bool expected)
	{
		held.ReadsEveryTournamentMatch.Should().Be(expected);
	}

	[Fact]
	[Trait("Technique", "EP")]
	[Trait("Story", "ACC-1")]
	[Trait("Source", "identity-and-privileges.md")]
	public void Privileges_DefaultAndStaffSetsMatchSpec()
	{
		UserPrivilegesExtensions.Default.Should().Be(UserPrivileges.Player | UserPrivileges.Supporter);
		UserPrivilegesExtensions.Staff.Should().Be(
			UserPrivileges.Moderator | UserPrivileges.Developer | UserPrivileges.Tournament | UserPrivileges.Owner);
	}

	// BB-216: Player can never be removed from an account.
	[Theory]
	[Trait("Technique", "DT")]
	[Trait("Story", "USR-10")]
	[Trait("Source", "identity-and-privileges.md")]
	[InlineData(UserPrivileges.None)]
	[InlineData(UserPrivileges.Supporter)]
	[InlineData(UserPrivileges.Moderator)]
	[InlineData(UserPrivileges.Developer)]
	[InlineData(UserPrivileges.Tournament)]
	[InlineData(UserPrivileges.Owner)]
	[InlineData(UserPrivileges.Supporter | UserPrivileges.Moderator | UserPrivileges.Developer | UserPrivileges.Tournament | UserPrivileges.Owner)]
	public void BB_216_UserData_PrivilegesWithoutPlayer_ThrowsArgumentOutOfRange(UserPrivileges withoutPlayer)
	{
		var data = new UserData { Name = "alice" };

		var act = () => data.Privileges = withoutPlayer;

		act.Should().Throw<ArgumentOutOfRangeException>();
	}

	[Fact]
	[Trait("Technique", "EP")]
	[Trait("Story", "USR-10")]
	[Trait("Source", "identity-and-privileges.md")]
	public void BB_216_UserData_UndefinedPrivilegeBit_ThrowsArgumentOutOfRange()
	{
		var data = new UserData { Name = "alice" };

		var act = () => data.Privileges = UserPrivileges.Player | (UserPrivileges)(1 << 6);

		act.Should().Throw<ArgumentOutOfRangeException>();
	}

	// Inspired by bancho.py/tests/unit/services/bancho_authentication_test.py: account sign-in eligibility in Domain.
	[Fact]
	[Trait("Technique", "EP")]
	[Trait("Story", "ACC-4")]
	[Trait("Source", "identity-and-privileges.md")]
	public void CheckSignIn_NormalLiveUser_ReturnsOk()
	{
		var user = new UserRecord { Id = 2, Value = new UserData { Name = "peppy" } };

		user.CheckSignIn().Should().Be(UserSignInResult.Ok);
	}

	[Fact]
	[Trait("Technique", "EP")]
	[Trait("Story", "ACC-4")]
	[Trait("Source", "identity-and-privileges.md")]
	public void CheckSignIn_BasilBot_ReturnsDenied()
	{
		var bot = new UserRecord { Id = BasilBot.Id, Value = new UserData { Name = "BasilBot" } };

		bot.CheckSignIn().Should().Be(UserSignInResult.Denied);
	}

	[Fact]
	[Trait("Technique", "EP")]
	[Trait("Story", "ACC-9")]
	[Trait("Source", "identity-and-privileges.md")]
	public void CheckSignIn_DeletedAccount_ReturnsAccountDeleted()
	{
		var user = new UserRecord
		{
			Id = 3,
			Value = new UserData
			{
				Name = "removed",
				DeletedAt = new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero)
			}
		};

		user.CheckSignIn().Should().Be(UserSignInResult.AccountDeleted);
	}

	[Theory]
	[Trait("Technique", "EP")]
	[Trait("Story", "ACC-1")]
	[Trait("Source", "tests/Design/black-box.md")]
	[InlineData("BB-103", "abc", "abc")]
	[InlineData("BB-104", "Abcdef123456789", "abcdef123456789")]
	[InlineData("BB-105", "[a-b c1]", "[a-b_c1]")]
	[InlineData("BB-106", "Bancho Bot", "bancho_bot")]
	[InlineData("BB-106", "bancho_bot", "bancho_bot")]
	[InlineData("BB-116", "_peppy_", "_peppy_")]
	[InlineData("BB-116", "a__b", "a__b")]
	public void BB_103_To_116_UserData_ValidName_NormalizesAsExpected(string caseId, string name, string normalized)
	{
		var data = new UserData { Name = name };

		data.NormalizedName.Should().Be(normalized, caseId);
		UserData.TryNormalize(name).Should().Be(normalized, caseId);
	}

	[Theory]
	[Trait("Technique", "EP")]
	[Trait("Story", "ACC-1")]
	[Trait("Source", "tests/Design/black-box.md")]
	[InlineData("BB-108", "")]
	[InlineData("BB-108", "a")]
	[InlineData("BB-107", "ab")]
	[InlineData("BB-109", "Abcdef1234567890")]
	[InlineData("BB-111", " peppy")]
	[InlineData("BB-111", "peppy ")]
	[InlineData("BB-111", "pep  py")]
	[InlineData("BB-113", "12345")]
	[InlineData("BB-114", "pep\tpy")]
	[InlineData("BB-114", "a@b")]
	[InlineData("BB-114", "a.b")]
	[InlineData("BB-114", "a/b")]
	[InlineData("BB-115", "Tuấn")]
	[InlineData("BB-115", "あいう")]
	public void BB_107_To_115_UserData_InvalidName_ThrowsAndTryNormalizeReturnsNull(string caseId, string invalid)
	{
		var act = () => new UserData { Name = invalid };

		act.Should().Throw<InvalidUserNameException>(caseId);
		UserData.TryNormalize(invalid).Should().BeNull(caseId);
	}

	[Fact]
	[Trait("Technique", "EP")]
	[Trait("Story", "ACC-1")]
	[Trait("Source", "tests/Design/black-box.md")]
	public void BB_110_UserData_NullName_ThrowsArgumentNullException()
	{
		var act = () => new UserData { Name = null! };

		act.Should().Throw<ArgumentNullException>();
	}
}
