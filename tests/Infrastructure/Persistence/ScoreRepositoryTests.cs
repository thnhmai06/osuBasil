using Basil.Application.Scores.Persistence;
using Basil.Application.Shared.Paging;
using Basil.Application.Users.Persistence;
using Basil.Domain.Game;
using Basil.Domain.Scores;
using Basil.Domain.Users;
using Basil.Shared.Structures.Cryptography;
using FluentAssertions.Execution;
using Microsoft.Extensions.DependencyInjection;

namespace Basil.Infrastructure.Persistence.Tests;

[Collection(PostgresCollection.Name)]
public sealed class ScoreRepositoryTests(PostgresServer server)
{
	private static readonly DateTimeOffset PlayedAt = new(2026, 12, 1, 9, 30, 0, TimeSpan.Zero);

	private static readonly Md5Hash Beatmap = new("0123456789abcdef0123456789abcdef");

	private static ScoreData Play(int userId)
	{
		return new ScoreData(
			userId,
			Beatmap,
			GameMode.Standard,
			default,
			new ScoreState(new HitCounts(120, 8, 3, 20, 5, 2), 654_321, 310, 45, false),
			Grade.C,
			true,
			PlayedAt);
	}

	[Fact]
	[Trait("Technique", "EP")]
	[Trait("Story", "I5")]
	[Trait("Source", "ScoreRecord.cs")]
	public async Task SC_01_CreateAsync_ThenGetAsync_ReturnsWhatWasWritten()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var db = await MigratedDatabase.CreateAsync(server, ct);
		var user = await db.Services.GetRequiredService<IUserRepository>().CreateAsync(new UserData { Name = "Alice" });
		var scores = db.Services.GetRequiredService<IScoreRepository>();

		var created = await scores.CreateAsync(Play(user.Id));
		var read = await scores.GetAsync(created.Id, ct);

		read.Should().NotBeNull();
		var value = read!.Value;
		using var _ = new AssertionScope();
		value.UserId.Should().Be(user.Id);
		value.BeatmapHash.Should().Be(Beatmap);
		value.Mode.Should().Be(GameMode.Standard);
		value.LastState.HitCounts.Should().Be(new HitCounts(120, 8, 3, 20, 5, 2));
		value.LastState.TotalScore.Should().Be(654_321);
		value.LastState.MaxCombo.Should().Be(310);
		value.LastState.CurrentCombo.Should().Be(45);
		value.LastState.IsFullCombo.Should().BeFalse();
		value.Grade.Should().Be(Grade.C);
		value.IsPassed.Should().BeTrue();
		value.Timestamp.Should().Be(PlayedAt);
	}

	[Fact]
	[Trait("Technique", "EP")]
	[Trait("Story", "I5")]
	[Trait("Source", "IScoreRepository.cs")]
	public async Task SC_02_CreateAsync_ThenListAsyncByPlayer_ListsTheScoreAtOnce()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var db = await MigratedDatabase.CreateAsync(server, ct);
		var user = await db.Services.GetRequiredService<IUserRepository>().CreateAsync(new UserData { Name = "Alice" });
		var scores = db.Services.GetRequiredService<IScoreRepository>();

		var created = await scores.CreateAsync(Play(user.Id));
		var page = await scores.ListAsync(new ScoreQuery(user), new PageRequest(0, 10), ct);

		page.Items.Should().ContainSingle()
			.Which.Id.Should().Be(created.Id, "the player has made exactly one play");
	}
}
