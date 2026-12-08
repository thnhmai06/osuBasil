using Basil.Domain.Users;

namespace Basil.Domain.Tests.Users;

public sealed class UserRecordMutationTests
{
	// Sources: docs/explanation/users/accounts-and-staff.md (deletion is permanent); identity-and-privileges.md
	// (a silence is over when the clock reaches its end); tests/Design/black-box.md BB-217 (ids begin at BasilBot's 1).
	[Fact]
	[Trait("Technique", "Mutation")]
	public void M1_DOM_04_UserRecord_IdDeletionAndSilenceBoundaries()
	{
		var now = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
		var data = new UserData { Name = "someone", SilencedEnd = now };

		FluentActions.Invoking(() => new UserRecord { Id = 0, Value = data }).Should().Throw<ArgumentOutOfRangeException>();
		new UserRecord { Id = 1, Value = data }.Id.Should().Be(1);
		data.IsSilenced(now).Should().BeFalse();
		data.IsSilenced(now.AddTicks(-1)).Should().BeTrue();

		data.DeletedAt = null;
		data.DeletedAt = now;
		data.DeletedAt = now.AddDays(1);
		FluentActions.Invoking(() => data.DeletedAt = null).Should().Throw<InvalidOperationException>();
	}
}
