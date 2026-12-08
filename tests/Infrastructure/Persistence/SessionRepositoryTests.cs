using System.Net;
using System.Text;
using Basil.Application.Sessions.Persistence;
using Basil.Application.Users.Persistence;
using Basil.Domain.Sessions;
using Basil.Domain.Users;
using Basil.Shared.Structures.Cryptography;
using FluentAssertions.Execution;
using Microsoft.Extensions.DependencyInjection;

namespace Basil.Infrastructure.Persistence.Tests;

[Collection(PostgresCollection.Name)]
public sealed class SessionRepositoryTests(PostgresServer server)
{
	private static readonly DateTimeOffset Start = new(2026, 12, 1, 8, 0, 0, TimeSpan.Zero);

	private static readonly Sha256Hash Token = new(Encoding.UTF8.GetBytes("token-of-session-1"));

	private static readonly IPAddress Address = IPAddress.Parse("203.0.113.7");

	private static SessionRecord OpenApiSession(UserRecord user)
	{
		return new SessionRecord
		{
			Id = 1,
			Value = new SessionData
			{
				TokenHash = Token,
				Type = SessionType.Api,
				User = user,
				Fingerprint = new SessionFingerprint(Address),
				StartedAt = Start,
				LastActiveAt = Start.AddMinutes(5)
			}
		};
	}

	[Fact]
	[Trait("Technique", "EP")]
	[Trait("Story", "I5")]
	[Trait("Source", "SessionRecord.cs")]
	public async Task SR_01_CreateAsync_ThenGetAsync_ReturnsWhatWasWritten()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var db = await MigratedDatabase.CreateAsync(server, ct);
		var user = await db.Services.GetRequiredService<IUserRepository>().CreateAsync(new UserData { Name = "Alice" });
		var sessions = db.Services.GetRequiredService<ISessionRepository>();

		await sessions.CreateAsync(OpenApiSession(user));
		var read = await sessions.GetAsync(user, 1, ct);

		read.Should().NotBeNull();
		using var _ = new AssertionScope();
		read!.Value.TokenHash.Should().Be(Token);
		read.Value.Type.Should().Be(SessionType.Api);
		read.Value.User.Id.Should().Be(user.Id);
		read.Value.Fingerprint.Ip.Should().Be(Address);
		read.Value.StartedAt.Should().Be(Start);
		read.Value.LastActiveAt.Should().Be(Start.AddMinutes(5));
		read.Value.Ended.Should().BeNull("a new session has not ended");
	}

	[Fact]
	[Trait("Technique", "EP")]
	[Trait("Story", "I5")]
	[Trait("Source", "ISessionRepository.cs")]
	public async Task SR_02_CreateAsync_ThenFindOpenByTokenAsync_FindsTheSessionAtOnce()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var db = await MigratedDatabase.CreateAsync(server, ct);
		var user = await db.Services.GetRequiredService<IUserRepository>().CreateAsync(new UserData { Name = "Alice" });
		var sessions = db.Services.GetRequiredService<ISessionRepository>();

		await sessions.CreateAsync(OpenApiSession(user));
		var found = await sessions.FindOpenByTokenAsync(SessionType.Api, Token,
			(_, _) => ValueTask.FromResult<UserRecord?>(user), ct);

		found.Should().NotBeNull();
		found!.Id.Should().Be(1);
	}

	[Fact]
	[Trait("Technique", "EP")]
	[Trait("Story", "I5")]
	[Trait("Source", "ISessionRepository.cs")]
	public async Task SR_03_CreateAsync_ThenFindOpenAsync_FindsTheSessionAtOnce()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var db = await MigratedDatabase.CreateAsync(server, ct);
		var user = await db.Services.GetRequiredService<IUserRepository>().CreateAsync(new UserData { Name = "Alice" });
		var sessions = db.Services.GetRequiredService<ISessionRepository>();

		await sessions.CreateAsync(OpenApiSession(user));
		var found = await sessions.FindOpenAsync(user, SessionType.Api, ct);

		found.Should().NotBeNull();
		found!.Id.Should().Be(1);
	}
}
