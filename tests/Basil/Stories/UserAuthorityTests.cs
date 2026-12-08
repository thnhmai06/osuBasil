using System.Net;
using Basil.Domain.Users;
using Basil.Tests.Shared.Clients.Rest;
using Basil.Tests.Shared.Clients.Stable;
using Basil.Tests.Support;
using static Basil.Tests.Stories.StoryClients;

namespace Basil.Tests.Stories;

/// <summary>
/// USR-1 to USR-12: what each privilege may do to an account. A staff target ("not under" the actor) needs Owner besides
/// the privilege of the action. Staff accounts come from <see cref="BasilHost.CreateAccountAsync" />, as from the console.
/// Cases: tests/Design/privileges-chat-stories.md.
/// </summary>
[Collection(BasilCollection.Name)]
public sealed class UserAuthorityTests(PostgresServer server)
{
	private const string Spec = "docs/user-stories.md (before d811eba05)";

	private const UserPrivileges Plain = UserPrivileges.Player | UserPrivileges.Supporter;
	private const UserPrivileges Moderator = UserPrivileges.Player | UserPrivileges.Moderator;
	private const UserPrivileges ModeratorOwner = Moderator | UserPrivileges.Owner;
	private const UserPrivileges Owner = UserPrivileges.Player | UserPrivileges.Owner;
	private const UserPrivileges Developer = UserPrivileges.Player | UserPrivileges.Developer;
	private const UserPrivileges Tournament = UserPrivileges.Player | UserPrivileges.Tournament;

	// A 1x1 PNG.
	private static readonly byte[] Picture = Convert.FromBase64String(
		"iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==");

	[Fact]
	[Trait("Story", "USR-1")]
	[Trait("Technique", "EP")]
	[Trait("Source", Spec + " USR-1")]
	public async Task USR_1_Signed_In_User_Reads_Another_Public_Profile()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await BasilHost.StartAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var reader = await SignInAsync(host, http, await RegisteredAsync(host, http, "usr1_reader", ct), ct);
		var otherId = await host.CreateAccountAsync(StableIdentity.Create("usr1_other", Password), Plain, ct);

		var profile = await reader.GetAsync($"/v1/users/{otherId}", ct);

		profile.Status.Should().Be(HttpStatusCode.OK);
		profile.Data.GetProperty("id").GetInt32().Should().Be(otherId);
		profile.Data.GetProperty("name").GetString().Should().Be("usr1_other");
		profile.Data.TryGetProperty("country", out _).Should().BeTrue();
	}

	[Fact]
	[Trait("Story", "USR-2")]
	[Trait("Technique", "EP")]
	[Trait("Source", Spec + " USR-2")]
	public async Task USR_2_Player_Changes_Own_Name_And_Country()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await BasilHost.StartAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var player = await SignInAsync(host, http, await RegisteredAsync(host, http, "usr2_player", ct), ct);

		var patch = await player.PatchAsync($"/v1/users/{player.UserId}", new { name = "usr2_renamed", country = "vn" },
			ct);

		patch.Success.Should().BeTrue();
		var profile = await player.GetAsync($"/v1/users/{player.UserId}", ct);
		profile.Data.GetProperty("name").GetString().Should().Be("usr2_renamed");
		profile.Data.GetProperty("country").GetString().Should().Be("vn");
	}

	[Fact]
	[Trait("Story", "USR-2")]
	[Trait("Technique", "DT")]
	[Trait("Source", Spec + " USR-2")]
	public async Task USR_2_Profiles_Lock_Holds_The_Player_But_Not_A_Moderator()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await BasilHost.StartAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var developer = await StaffAsync(host, http, "usr2_dev", Developer, ct);
		var moderator = await StaffAsync(host, http, "usr2_mod", Moderator, ct);
		var player = await SignInAsync(host, http, await RegisteredAsync(host, http, "usr2_locked", ct), ct);
		(await developer.PatchAsync("/v1/settings/locks", new { profiles = true }, ct)).Success.Should().BeTrue();

		var own = await player.PatchAsync($"/v1/users/{player.UserId}", new { name = "usr2_mine" }, ct);
		var byModerator = await moderator.PatchAsync($"/v1/users/{player.UserId}", new { name = "usr2_fixed" }, ct);

		own.Status.Should().Be(HttpStatusCode.Conflict);
		own.ErrorCode.Should().Be("locked");
		byModerator.Success.Should().BeTrue();
		(await moderator.GetAsync($"/v1/users/{player.UserId}", ct)).Data.GetProperty("name").GetString()
			.Should().Be("usr2_fixed");
	}

	[Fact]
	[Trait("Story", "USR-3")]
	[Trait("Technique", "EP")]
	[Trait("Source", Spec + " USR-3")]
	public async Task USR_3_Player_Sets_And_Removes_Own_Avatar()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await BasilHost.StartAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var player = await SignInAsync(host, http, await RegisteredAsync(host, http, "usr3_player", ct), ct);

		(await player.PutAvatarAsync(player.UserId, Picture, ct)).Success.Should().BeTrue();

		using (var request = host.Endpoint.Request(HttpMethod.Get, "a", $"/{player.UserId}"))
		using (var served = await http.SendAsync(request, ct))
		{
			served.StatusCode.Should().Be(HttpStatusCode.OK);
			served.Content.Headers.ContentType!.MediaType.Should().StartWith("image/");
		}

		(await player.DeleteAsync($"/v1/users/{player.UserId}/avatar", null, ct)).Success.Should().BeTrue();
	}

	[Fact]
	[Trait("Story", "USR-3")]
	[Trait("Technique", "EP")]
	[Trait("Source", Spec + " USR-3")]
	public async Task USR_3_Avatar_Of_Another_Account_Is_Refused()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await BasilHost.StartAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var player = await SignInAsync(host, http, await RegisteredAsync(host, http, "usr3_other_av", ct), ct);
		var otherId = await host.CreateAccountAsync(StableIdentity.Create("usr3_other", Password), Plain, ct);

		var upload = await player.PutAvatarAsync(otherId, Picture, ct);

		upload.Success.Should().BeFalse();
		upload.ErrorCode.Should().Be("privilegeDenied");
	}

	// The limit is set low (a Developer setting) so the file over it stays small. Basil refuses an upload it has started
	// to read by cutting the connection (UploadRequest.GuardAsync), so the refusal shows as a failed request, and the
	// avatar the player had stays.
	[Fact]
	[Trait("Story", "USR-3")]
	[Trait("Technique", "BVA")]
	[Trait("Source", Spec + " USR-3")]
	public async Task USR_3_Avatar_One_Byte_Over_The_Limit_Is_Refused()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await BasilHost.StartAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		const int limit = 1000;
		var developer = await StaffAsync(host, http, "usr3_dev", Developer, ct);
		var player = await SignInAsync(host, http, await RegisteredAsync(host, http, "usr3_limit", ct), ct);
		(await developer.PatchAsync("/v1/settings/uploads", new { avatarMaxSize = limit }, ct)).Success
			.Should().BeTrue();
		(await player.PutAvatarAsync(player.UserId, Picture, ct)).Success.Should().BeTrue();
		var before = await AvatarBytesAsync(host, http, player.UserId, ct);

		// The PNG followed by padding, one byte over the limit.
		var overLimit = new byte[limit + 1];
		Picture.CopyTo(overLimit, 0);
		var upload = () => player.PutAvatarAsync(player.UserId, overLimit, ct);

		await upload.Should().ThrowAsync<HttpRequestException>();
		(await AvatarBytesAsync(host, http, player.UserId, ct)).Should().Equal(before);
	}

	[Fact]
	[Trait("Story", "USR-4")]
	[Trait("Technique", "EP")]
	[Trait("Source", Spec + " USR-4")]
	public async Task USR_4_Away_Message_And_Friends_Only_Are_The_Users_Own()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await BasilHost.StartAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var moderator = await StaffAsync(host, http, "usr4_mod", Moderator, ct);
		var player = await SignInAsync(host, http, await RegisteredAsync(host, http, "usr4_player", ct), ct);

		var own = await player.PatchAsync($"/v1/users/{player.UserId}", new { away = "brb", pmPrivate = true }, ct);
		var byModerator = await moderator.PatchAsync($"/v1/users/{player.UserId}", new { away = "gone" }, ct);
		var (consoleExit, _) = await host.RunConsoleAsync(
			["users", player.UserId.ToString(), "set", "--away", "back soon"], ct);

		own.Success.Should().BeTrue();
		byModerator.Status.Should().Be(HttpStatusCode.Forbidden);
		byModerator.ErrorCode.Should().Be("notSelf");
		consoleExit.Should().Be(0);
	}

	[Fact]
	[Trait("Story", "USR-5")]
	[Trait("Technique", "EP")]
	[Trait("Source", Spec + " USR-5")]
	public async Task USR_5_Friends_And_Blocks_Are_Kept_And_Read_Only_By_The_User()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await BasilHost.StartAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var moderator = await StaffAsync(host, http, "usr5_mod", Moderator, ct);
		var player = await SignInAsync(host, http, await RegisteredAsync(host, http, "usr5_player", ct), ct);
		var friendId = await host.CreateAccountAsync(StableIdentity.Create("usr5_friend", Password), Plain, ct);
		var blockedId = await host.CreateAccountAsync(StableIdentity.Create("usr5_blocked", Password), Plain, ct);

		(await player.PutAsync($"/v1/users/{player.UserId}/friends/{friendId}", null, ct)).Success.Should().BeTrue();
		(await player.PutAsync($"/v1/users/{player.UserId}/blocks/{blockedId}", null, ct)).Success.Should().BeTrue();

		IdsOf(await player.GetAsync($"/v1/users/{player.UserId}/friends", ct)).Should().Equal(friendId);
		IdsOf(await player.GetAsync($"/v1/users/{player.UserId}/blocks", ct)).Should().Equal(blockedId);
		(await moderator.GetAsync($"/v1/users/{player.UserId}/friends", ct)).ErrorCode.Should().Be("notSelf");
		var (consoleExit, consoleOutput) = await host.RunConsoleAsync(
			["users", player.UserId.ToString(), "friends", "list"], ct);
		consoleExit.Should().Be(0);
		consoleOutput.Should().Contain("usr5_friend");

		(await player.DeleteAsync($"/v1/users/{player.UserId}/friends/{friendId}", null, ct)).Success.Should().BeTrue();
		IdsOf(await player.GetAsync($"/v1/users/{player.UserId}/friends", ct)).Should().BeEmpty();
	}

	// Name, country and password of another account: a Moderator acts on players; a staff target needs Owner too.
	[Theory]
	[Trait("Story", "USR-6")]
	[Trait("Technique", "DT")]
	[Trait("Source", Spec + " USR-6")]
	[InlineData(Moderator, Plain, null)]
	[InlineData(Moderator, Tournament, "notOutranking")]
	[InlineData(ModeratorOwner, Tournament, null)]
	[InlineData(Plain, Plain, "privilegeDenied")]
	public async Task USR_6_Staff_Changes_Name_Country_And_Password_Of_Another(UserPrivileges actorPrivileges,
		UserPrivileges targetPrivileges, string? refusal)
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await BasilHost.StartAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var actor = await StaffAsync(host, http, "usr6_actor", actorPrivileges, ct);
		var targetId = await host.CreateAccountAsync(StableIdentity.Create("usr6_target", Password), targetPrivileges,
			ct);

		var profile = await actor.PatchAsync($"/v1/users/{targetId}", new { name = "usr6_changed", country = "jp" },
			ct);
		var password = await actor.PutAsync($"/v1/users/{targetId}/password", new { @new = "Replaced123!" }, ct);

		if (refusal is null)
		{
			profile.Success.Should().BeTrue();
			password.Success.Should().BeTrue();
			(await host.CreateRestClient(http).SignInAsync("usr6_changed", "Replaced123!", ct)).Success
				.Should().BeTrue();
		}
		else
		{
			profile.ErrorCode.Should().Be(refusal);
			password.ErrorCode.Should().Be(refusal);
			(await host.CreateRestClient(http).SignInAsync("usr6_target", Password, ct)).Success.Should().BeTrue();
		}
	}

	[Theory]
	[Trait("Story", "USR-7")]
	[Trait("Technique", "DT")]
	[Trait("Source", Spec + " USR-7")]
	[InlineData(Moderator, Plain, null)]
	[InlineData(Moderator, Tournament, "notOutranking")]
	[InlineData(ModeratorOwner, Tournament, null)]
	[InlineData(Plain, Plain, "privilegeDenied")]
	public async Task USR_7_Staff_Silences_And_Unsilences(UserPrivileges actorPrivileges,
		UserPrivileges targetPrivileges, string? refusal)
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await BasilHost.StartAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var actor = await StaffAsync(host, http, "usr7_actor", actorPrivileges, ct);
		var targetId = await host.CreateAccountAsync(StableIdentity.Create("usr7_target", Password), targetPrivileges,
			ct);

		var silence = await actor.PutAsync($"/v1/users/{targetId}/silence",
			new { endsAt = host.Clock.GetUtcNow().AddHours(1), reason = "spam" }, ct);

		if (refusal is not null)
		{
			silence.ErrorCode.Should().Be(refusal);
			IsSilenced(await actor.GetAsync($"/v1/users/{targetId}", ct)).Should().BeFalse();
			return;
		}

		silence.Success.Should().BeTrue();
		IsSilenced(await actor.GetAsync($"/v1/users/{targetId}", ct)).Should().BeTrue();
		(await actor.DeleteAsync($"/v1/users/{targetId}/silence", null, ct)).Success.Should().BeTrue();
		IsSilenced(await actor.GetAsync($"/v1/users/{targetId}", ct)).Should().BeFalse();
	}

	[Theory]
	[Trait("Story", "USR-8")]
	[Trait("Technique", "DT")]
	[Trait("Source", Spec + " USR-8")]
	[InlineData(Moderator, Plain, null)]
	[InlineData(Moderator, Tournament, "notOutranking")]
	[InlineData(ModeratorOwner, Tournament, null)]
	public async Task USR_8_Staff_Signs_A_User_Out_Of_The_Server(UserPrivileges actorPrivileges,
		UserPrivileges targetPrivileges, string? refusal)
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await BasilHost.StartAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var actor = await StaffAsync(host, http, "usr8_actor", actorPrivileges, ct);
		var target = StableIdentity.Create("usr8_target", Password);
		await host.CreateAccountAsync(target, targetPrivileges, ct);
		var (client, targetId) = await OnlineAsync(host, http, target, ct);

		var signOut = await actor.DeleteAsync($"/v1/users/{targetId}/sessions", null, ct);

		var restarted = (await client.PollAsync(ct)).Packets.OfType<ServerRestarting>().Any();
		if (refusal is null)
		{
			signOut.Success.Should().BeTrue();
			restarted.Should().BeTrue();
		}
		else
		{
			signOut.ErrorCode.Should().Be(refusal);
			restarted.Should().BeFalse();
		}
	}

	// Supporter belongs to the Moderator, and only on an account that holds no staff privilege.
	[Theory]
	[Trait("Story", "USR-9")]
	[Trait("Technique", "DT")]
	[Trait("Source", Spec + " USR-9")]
	[InlineData(Moderator, Plain, new[] { "player" }, null)]
	[InlineData(Moderator, UserPrivileges.Player, new[] { "player", "supporter" }, null)]
	[InlineData(Moderator, Tournament | UserPrivileges.Supporter, new[] { "player", "tournament" },
		"notOutranking")]
	[InlineData(Owner, Plain, new[] { "player" }, "privilegeDenied")]
	public async Task USR_9_Moderator_Grants_And_Removes_Supporter(UserPrivileges actorPrivileges,
		UserPrivileges targetPrivileges, string[] requested, string? refusal)
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await BasilHost.StartAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var actor = await StaffAsync(host, http, "usr9_actor", actorPrivileges, ct);
		var targetId = await host.CreateAccountAsync(StableIdentity.Create("usr9_target", Password), targetPrivileges,
			ct);

		var patch = await actor.PatchAsync($"/v1/users/{targetId}", new { privileges = requested }, ct);

		var held = PrivilegesOf(await actor.GetAsync($"/v1/users/{targetId}", ct));
		if (refusal is null)
		{
			patch.Success.Should().BeTrue();
			held.Should().BeEquivalentTo(requested);
		}
		else
		{
			patch.ErrorCode.Should().Be(refusal);
			held.Should().NotBeEquivalentTo(requested);
		}
	}

	// Only Owner (or the console) grants and removes staff privileges, on any account, Owners included; Player stays.
	[Theory]
	[Trait("Story", "USR-10")]
	[Trait("Technique", "DT")]
	[Trait("Source", Spec + " USR-10")]
	[InlineData(ModeratorOwner, Plain, new[] { "player", "supporter", "moderator", "tournament" }, null)]
	[InlineData(ModeratorOwner, Owner, new[] { "player" }, null)]
	[InlineData(ModeratorOwner, Plain, new[] { "supporter", "moderator" }, "playerRequired")]
	[InlineData(Moderator, Plain, new[] { "player", "supporter", "tournament" }, "privilegeDenied")]
	public async Task USR_10_Owner_Grants_And_Removes_Staff_Privileges(UserPrivileges actorPrivileges,
		UserPrivileges targetPrivileges, string[] requested, string? refusal)
	{
		await ChangePrivilegesAsync(actorPrivileges, targetPrivileges, requested, refusal);
	}

	// The same, by an Owner who is not a Moderator: the spec makes Owner alone enough to manage the staff
	// ("The only privilege that grants and removes staff privileges"), but PATCH /v1/users/{id} first asks for
	// Moderator (ScopedUser.MayUpdate) and refuses with privilegeDenied before the privileges are looked at.
	[Theory]
	[Trait("Story", "USR-10")]
	[Trait("Technique", "DT")]
	[Trait("Source", Spec + " USR-10")]
	[Trait("Finding", "F-S4-01")]
	[InlineData(Owner, Plain, new[] { "player", "supporter", "moderator", "tournament" }, null)]
	[InlineData(Owner, Owner, new[] { "player" }, null)]
	[InlineData(Owner, Plain, new[] { "supporter", "moderator" }, "playerRequired")]
	public async Task USR_10_Owner_Without_Moderator_Grants_And_Removes_Staff_Privileges(
		UserPrivileges actorPrivileges, UserPrivileges targetPrivileges, string[] requested, string? refusal)
	{
		await ChangePrivilegesAsync(actorPrivileges, targetPrivileges, requested, refusal);
	}

	private async Task ChangePrivilegesAsync(UserPrivileges actorPrivileges, UserPrivileges targetPrivileges,
		string[] requested, string? refusal)
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await BasilHost.StartAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var actor = await StaffAsync(host, http, "usr10_actor", actorPrivileges, ct);
		var targetId = await host.CreateAccountAsync(StableIdentity.Create("usr10_target", Password),
			targetPrivileges, ct);

		var patch = await actor.PatchAsync($"/v1/users/{targetId}", new { privileges = requested }, ct);

		var held = PrivilegesOf(await actor.GetAsync($"/v1/users/{targetId}", ct));
		if (refusal is null)
		{
			patch.Success.Should().BeTrue();
			held.Should().BeEquivalentTo(requested);
		}
		else
		{
			patch.ErrorCode.Should().Be(refusal);
			held.Should().NotBeEquivalentTo(requested);
		}
	}

	[Fact]
	[Trait("Story", "USR-10")]
	[Trait("Technique", "EP")]
	[Trait("Source", Spec + " USR-10")]
	public async Task USR_10_Console_Grants_Owner()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await BasilHost.StartAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var target = await SignInAsync(host, http, await RegisteredAsync(host, http, "usr10_console", ct), ct);

		var (exitCode, _) = await host.RunConsoleAsync(
			["users", target.UserId.ToString(), "set", "--privileges", "player,supporter,owner"], ct);

		exitCode.Should().Be(0);
		PrivilegesOf(await target.GetAsync($"/v1/users/{target.UserId}", ct))
			.Should().BeEquivalentTo("player", "supporter", "owner");
	}

	// Developer and Tournament have no power over accounts: every action on another player is refused.
	[Theory]
	[Trait("Story", "USR-11")]
	[Trait("Story", "USR-12")]
	[Trait("Technique", "EP")]
	[Trait("Source", Spec + " USR-11, USR-12")]
	[InlineData(Developer)]
	[InlineData(Tournament)]
	public async Task USR_11_12_Developer_And_Tournament_Have_No_Power_Over_Users(UserPrivileges actorPrivileges)
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await BasilHost.StartAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var actor = await StaffAsync(host, http, "usr11_actor", actorPrivileges, ct);
		var targetId = await host.CreateAccountAsync(StableIdentity.Create("usr11_target", Password), Plain, ct);

		var refusals = new[]
		{
			await actor.PatchAsync($"/v1/users/{targetId}", new { name = "usr11_changed" }, ct),
			await actor.PutAsync($"/v1/users/{targetId}/password", new { @new = "Replaced123!" }, ct),
			await actor.PutAsync($"/v1/users/{targetId}/silence",
				new { endsAt = host.Clock.GetUtcNow().AddHours(1) }, ct),
			await actor.DeleteAsync($"/v1/users/{targetId}/sessions", null, ct),
			await actor.PatchAsync($"/v1/users/{targetId}", new { privileges = new[] { "player" } }, ct),
			await actor.DeleteAsync($"/v1/users/{targetId}", null, ct)
		};

		refusals.Select(reply => reply.ErrorCode).Should().OnlyContain(code => code == "privilegeDenied");
		(await actor.GetAsync($"/v1/users/{targetId}", ct)).Data.GetProperty("name").GetString()
			.Should().Be("usr11_target");
	}

	private static async Task<byte[]> AvatarBytesAsync(BasilHost host, HttpClient http, int userId,
		CancellationToken ct)
	{
		using var request = host.Endpoint.Request(HttpMethod.Get, "a", $"/{userId}");
		using var response = await http.SendAsync(request, ct);
		response.StatusCode.Should().Be(HttpStatusCode.OK);
		return await response.Content.ReadAsByteArrayAsync(ct);
	}

	private static async Task<StableIdentity> RegisteredAsync(BasilHost host, HttpClient http, string name,
		CancellationToken ct)
	{
		var identity = StableIdentity.Create(name, Password);
		await host.RegisterAsync(http, identity, ct);
		return identity;
	}

	private static async Task<RestClient> StaffAsync(BasilHost host, HttpClient http, string name,
		UserPrivileges privileges, CancellationToken ct)
	{
		var identity = StableIdentity.Create(name, Password);
		await host.CreateAccountAsync(identity, privileges, ct);
		return await SignInAsync(host, http, identity, ct);
	}

	private static IEnumerable<string> PrivilegesOf(RestReply user)
	{
		return [.. user.Data.GetProperty("privileges").EnumerateArray().Select(privilege => privilege.GetString()!)];
	}

	private static IEnumerable<int> IdsOf(RestReply list)
	{
		return [.. list.Data.EnumerateArray().Select(user => user.GetProperty("id").GetInt32())];
	}

	private static bool IsSilenced(RestReply user)
	{
		return user.Data.TryGetProperty("silencedUntil", out var until) &&
		       until.ValueKind != System.Text.Json.JsonValueKind.Null;
	}
}
