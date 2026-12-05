using Basil.Application.Shared.Exceptions;
using Basil.Application.Users.Persistence;
using Basil.Domain.Users;
using FluentAssertions.Execution;
using Microsoft.Extensions.DependencyInjection;

namespace Basil.Infrastructure.Persistence.Tests;

[Collection(PostgresCollection.Name)]
public sealed class UserRepositoryTests(PostgresServer server)
{
	[Fact]
	[Trait("Technique", "EP")]
	[Trait("Story", "I5")]
	[Trait("Source", "identity-and-privileges.md")]
	public async Task UR_01_CreateAsync_ThenGetAsync_ReturnsWhatWasWritten()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var db = await MigratedDatabase.CreateAsync(server, ct);
		var users = db.Services.GetRequiredService<IUserRepository>();

		var created = await users.CreateAsync(new UserData { Name = "Alice" });
		var read = await users.GetAsync(created.Id, ct);

		using var _ = new AssertionScope();
		read.Should().NotBeNull();
		read!.Value.Name.Should().Be("Alice");
		read.Value.Country.Should().Be(Country.Xx);
		read.Value.Privileges.Should().Be(UserPrivilegesExtensions.Default);
	}

	[Fact]
	[Trait("Technique", "EP")]
	[Trait("Story", "I5")]
	[Trait("Source", "identity-and-privileges.md")]
	public async Task UR_02_CreateAsync_ThenGetByNameAsync_FindsTheUserAtOnce()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var db = await MigratedDatabase.CreateAsync(server, ct);
		var users = db.Services.GetRequiredService<IUserRepository>();

		var created = await users.CreateAsync(new UserData { Name = "Alice" });
		var found = await users.GetByNameAsync("Alice", ct);

		found.Should().NotBeNull();
		found!.Id.Should().Be(created.Id);
	}

	[Fact]
	[Trait("Technique", "EP")]
	[Trait("Story", "I5")]
	[Trait("Source", "identity-and-privileges.md")]
	public async Task UR_03_GetByNameAsync_IgnoresLetterCase()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var db = await MigratedDatabase.CreateAsync(server, ct);
		var users = db.Services.GetRequiredService<IUserRepository>();

		var created = await users.CreateAsync(new UserData { Name = "Alice" });
		var lower = await users.GetByNameAsync("alice", ct);
		var upper = await users.GetByNameAsync("ALICE", ct);

		lower.Should().NotBeNull("the name \"alice\" is the same name as \"Alice\"");
		lower!.Id.Should().Be(created.Id);
		upper.Should().NotBeNull("the name \"ALICE\" is the same name as \"Alice\"");
		upper!.Id.Should().Be(created.Id);
	}

	[Fact]
	[Trait("Technique", "EP")]
	[Trait("Story", "I5")]
	[Trait("Source", "identity-and-privileges.md")]
	public async Task UR_04_GetByNameAsync_ReadsASpaceAsAnUnderscore()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var db = await MigratedDatabase.CreateAsync(server, ct);
		var users = db.Services.GetRequiredService<IUserRepository>();

		var created = await users.CreateAsync(new UserData { Name = "Test User" });
		var found = await users.GetByNameAsync("test_user", ct);

		found.Should().NotBeNull("a space equals an underscore in a name");
		found!.Id.Should().Be(created.Id);
	}

	[Fact]
	[Trait("Technique", "EP")]
	[Trait("Story", "I5")]
	[Trait("Source", "identity-and-privileges.md")]
	public async Task UR_05_CreateAsync_RefusesANameThatDiffersOnlyInLetterCase()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var db = await MigratedDatabase.CreateAsync(server, ct);
		var users = db.Services.GetRequiredService<IUserRepository>();
		await users.CreateAsync(new UserData { Name = "Alice" });

		var act = async () => await users.CreateAsync(new UserData { Name = "alice" });

		await act.Should().ThrowAsync<AlreadyExistsException>("names are unique among live accounts");
	}
}
