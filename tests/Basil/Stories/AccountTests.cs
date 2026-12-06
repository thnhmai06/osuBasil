using System.Net;
using System.Text.Json;
using Basil.Domain.Users;
using Basil.Tests.Shared.Clients.Rest;
using Basil.Tests.Shared.Clients.Stable;
using Basil.Tests.Support;

namespace Basil.Tests.Stories;

/// <summary>
/// ACC-1, ACC-2, ACC-3, ACC-7, ACC-9 and ACC-10: registration, accounts made and removed by staff, passwords and the
/// sign-in lockout. Staff accounts are made with <see cref="BasilHost.CreateAccountAsync" />, as the console does.
/// Cases: tests/Design/account-stories.md.
/// </summary>
[Collection(BasilCollection.Name)]
public sealed class AccountTests(PostgresServer server)
{
	private const string Password = "SecretPass123!";
	private const string Spec = "docs/user-stories.md (before d811eba05)";

	private const UserPrivileges Moderator = UserPrivileges.Player | UserPrivileges.Moderator;
	private const UserPrivileges Owner = UserPrivileges.Player | UserPrivileges.Moderator | UserPrivileges.Owner;
	private const UserPrivileges Tournament = UserPrivileges.Player | UserPrivileges.Tournament;

	// The spec's lockout: 5 failures per 15 min per address and account.
	private const int MaxFailures = 5;
	private static readonly TimeSpan LockoutWindow = TimeSpan.FromMinutes(15);
	private static readonly TimeSpan JustUnder = TimeSpan.FromMilliseconds(1);

	[Fact]
	[Trait("Story", "ACC-1")]
	[Trait("Technique", "Scenario")]
	[Trait("Source", Spec + " ACC-1")]
	public async Task ACC_1_Register_From_Client_Grants_Player_And_Supporter()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await BasilHost.StartAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var identity = StableIdentity.Create("acc1_new", Password);

		var (status, _) = await RegisterAsync(host, http, identity.Name, identity.Password, ct);

		status.Should().Be(HttpStatusCode.OK);
		var rest = await SignInAsync(host, http, identity, ct);
		PrivilegesOf(await rest.GetAsync($"/v1/users/{rest.UserId}", ct))
			.Should().BeEquivalentTo("player", "supporter");
	}

	[Theory]
	[Trait("Story", "ACC-1")]
	[Trait("Technique", "EP")]
	[Trait("Source", Spec + " ACC-1")]
	[InlineData("acc1/bad", Password, "username", "InvalidName")]
	[InlineData("acc1_taken", "OtherPass123!", "username", "NameTaken")]
	[InlineData("acc1_short", "Short1!", "password", null)]
	public async Task ACC_1_Registration_Is_Refused(string name, string password, string field, string? error)
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await BasilHost.StartAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		await host.RegisterAsync(http, StableIdentity.Create("acc1_taken", Password), ct);

		var (status, body) = await RegisterAsync(host, http, name, password, ct);

		status.Should().Be(HttpStatusCode.BadRequest);
		var errors = RegistrationErrors(body, field);
		if (error is null) errors.Should().NotBeEmpty();
		else errors.Should().Contain(error);
		(await host.CreateRestClient(http).SignInAsync(name, password, ct)).Success.Should().BeFalse();
	}

	[Fact]
	[Trait("Story", "ACC-2")]
	[Trait("Technique", "Scenario")]
	[Trait("Source", Spec + " ACC-2")]
	public async Task ACC_2_Developer_Closes_And_Reopens_Registration()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await BasilHost.StartAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var developer = StableIdentity.Create("acc2_dev", Password);
		await host.CreateAccountAsync(developer, UserPrivileges.Player | UserPrivileges.Developer, ct);
		var rest = await SignInAsync(host, http, developer, ct);

		(await rest.PatchAsync("/v1/settings/locks", new { accounts = true }, ct)).Success.Should().BeTrue();
		var (closedStatus, closedBody) = await RegisterAsync(host, http, "acc2_closed", Password, ct);

		closedStatus.Should().Be(HttpStatusCode.BadRequest);
		RegistrationErrors(closedBody).Should().Contain("Locked");

		(await rest.PatchAsync("/v1/settings/locks", new { accounts = false }, ct)).Success.Should().BeTrue();
		(await RegisterAsync(host, http, "acc2_open", Password, ct)).Status.Should().Be(HttpStatusCode.OK);
	}

	[Fact]
	[Trait("Story", "ACC-2")]
	[Trait("Technique", "EP")]
	[Trait("Source", Spec + " ACC-2")]
	public async Task ACC_2_Moderator_Cannot_Close_Registration()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await BasilHost.StartAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var moderator = StableIdentity.Create("acc2_mod", Password);
		await host.CreateAccountAsync(moderator, Moderator, ct);
		var rest = await SignInAsync(host, http, moderator, ct);

		var patch = await rest.PatchAsync("/v1/settings/locks", new { accounts = true }, ct);

		patch.Status.Should().Be(HttpStatusCode.Forbidden);
		patch.ErrorCode.Should().Be("privilegeDenied");
		(await RegisterAsync(host, http, "acc2_still_open", Password, ct)).Status.Should().Be(HttpStatusCode.OK);
	}

	// A Moderator creates accounts; a staff privilege on the new account needs Owner besides.
	[Theory]
	[Trait("Story", "ACC-3")]
	[Trait("Technique", "DT")]
	[Trait("Source", Spec + " ACC-3")]
	[InlineData(Moderator, new[] { "player" }, null)]
	[InlineData(Moderator, new[] { "player", "supporter" }, null)]
	[InlineData(Moderator, new[] { "player", "tournament" }, "privilegeDenied")]
	[InlineData(Owner, new[] { "player", "tournament" }, null)]
	[InlineData(Owner, new[] { "player", "tournament", "moderator", "developer" }, null)]
	[InlineData(UserPrivileges.Player | UserPrivileges.Owner, new[] { "player" }, "privilegeDenied")]
	[InlineData(UserPrivileges.Player | UserPrivileges.Supporter, new[] { "player" }, "privilegeDenied")]
	public async Task ACC_3_Staff_Creates_Account_With_Chosen_Privileges(UserPrivileges actorPrivileges,
		string[] requested, string? refusal)
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await BasilHost.StartAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var actor = StableIdentity.Create("acc3_actor", Password);
		await host.CreateAccountAsync(actor, actorPrivileges, ct);
		var rest = await SignInAsync(host, http, actor, ct);

		var created = await rest.PostAsync("/v1/users",
			new { username = "acc3_new", password = Password, privileges = requested }, ct);

		if (refusal is null)
		{
			created.Status.Should().Be(HttpStatusCode.Created);
			PrivilegesOf(created).Should().BeEquivalentTo(requested);
			var newcomer = host.CreateRestClient(http);
			(await newcomer.SignInAsync("acc3_new", Password, ct)).Success.Should().BeTrue();
		}
		else
		{
			created.Status.Should().Be(HttpStatusCode.Forbidden);
			created.ErrorCode.Should().Be(refusal);
			(await host.CreateRestClient(http).SignInAsync("acc3_new", Password, ct)).Success.Should().BeFalse();
		}
	}

	// The console is exempt from privilege checks: `users create` gives every staff privilege, Owner included.
	[Fact]
	[Trait("Story", "ACC-3")]
	[Trait("Technique", "EP")]
	[Trait("Source", Spec + " ACC-3")]
	public async Task ACC_3_Console_Creates_Owner_Account_Without_Holding_Owner()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await BasilHost.StartAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();

		var (exitCode, _) = await host.RunConsoleAsync(["users", "create", "--username", "acc3_console",
			"--password", Password, "--privileges", "player,moderator,owner,developer,tournament"], ct);

		exitCode.Should().Be(0);
		var rest = await SignInAsync(host, http, StableIdentity.Create("acc3_console", Password), ct);
		PrivilegesOf(await rest.GetAsync($"/v1/users/{rest.UserId}", ct))
			.Should().BeEquivalentTo("player", "moderator", "owner", "developer", "tournament");
	}

	[Fact]
	[Trait("Story", "ACC-7")]
	[Trait("Technique", "BVA")]
	[Trait("Source", Spec + " ACC-7")]
	public async Task ACC_7_Player_Changes_Password_To_Eight_Characters()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await BasilHost.StartAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var identity = StableIdentity.Create("acc7_player", Password);
		await host.RegisterAsync(http, identity, ct);
		var rest = await SignInAsync(host, http, identity, ct);
		const string eightCharacters = "NewPass1";

		var change = await rest.PutAsync($"/v1/users/{rest.UserId}/password",
			new { current = Password, @new = eightCharacters }, ct);

		change.Success.Should().BeTrue();
		(await host.CreateRestClient(http).SignInAsync(identity.Name, eightCharacters, ct)).Success.Should().BeTrue();
		(await host.CreateRestClient(http).SignInAsync(identity.Name, Password, ct)).Success.Should().BeFalse();
	}

	[Theory]
	[Trait("Story", "ACC-7")]
	[Trait("Technique", "BVA")]
	[Trait("Source", Spec + " ACC-7")]
	[InlineData(Password, "NewPas1", HttpStatusCode.UnprocessableEntity, "passwordTooShort")]
	[InlineData("WrongPass123!", "NewPass123!", HttpStatusCode.Forbidden, "wrongPassword")]
	public async Task ACC_7_Password_Change_Is_Refused(string current, string newPassword, HttpStatusCode status,
		string refusal)
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await BasilHost.StartAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var identity = StableIdentity.Create("acc7_refused", Password);
		await host.RegisterAsync(http, identity, ct);
		var rest = await SignInAsync(host, http, identity, ct);

		var change = await rest.PutAsync($"/v1/users/{rest.UserId}/password",
			new { current, @new = newPassword }, ct);

		change.Status.Should().Be(status);
		change.ErrorCode.Should().Be(refusal);
		(await host.CreateRestClient(http).SignInAsync(identity.Name, Password, ct)).Success.Should().BeTrue();
	}

	// Only a Moderator deletes accounts; deleting a staff account needs Owner besides.
	[Theory]
	[Trait("Story", "ACC-9")]
	[Trait("Technique", "DT")]
	[Trait("Source", Spec + " ACC-9")]
	[InlineData(Moderator, UserPrivileges.Player | UserPrivileges.Supporter, null)]
	[InlineData(Moderator, Tournament, "notOutranking")]
	[InlineData(Owner, Tournament, null)]
	[InlineData(UserPrivileges.Player | UserPrivileges.Supporter, UserPrivileges.Player, "privilegeDenied")]
	public async Task ACC_9_Staff_Deletes_Account(UserPrivileges actorPrivileges, UserPrivileges targetPrivileges,
		string? refusal)
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await BasilHost.StartAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var actor = StableIdentity.Create("acc9_actor", Password);
		await host.CreateAccountAsync(actor, actorPrivileges, ct);
		var targetId = await host.CreateAccountAsync(StableIdentity.Create("acc9_target", Password), targetPrivileges,
			ct);
		var rest = await SignInAsync(host, http, actor, ct);

		var deleted = await rest.DeleteAsync($"/v1/users/{targetId}", null, ct);

		var target = await rest.GetAsync($"/v1/users/{targetId}", ct);
		if (refusal is null)
		{
			deleted.Success.Should().BeTrue();
			target.Status.Should().Be(HttpStatusCode.NotFound);
		}
		else
		{
			deleted.Status.Should().Be(HttpStatusCode.Forbidden);
			deleted.ErrorCode.Should().Be(refusal);
			target.Status.Should().Be(HttpStatusCode.OK);
		}
	}

	[Fact]
	[Trait("Story", "ACC-9")]
	[Trait("Technique", "Scenario")]
	[Trait("Source", Spec + " ACC-9; docs/explanation/users/identity-and-privileges.md")]
	public async Task ACC_9_Deleted_Account_Is_Signed_Out_And_Its_Name_Is_Free_Again()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await BasilHost.StartAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var moderator = StableIdentity.Create("acc9_mod", Password);
		await host.CreateAccountAsync(moderator, Moderator, ct);
		var player = StableIdentity.Create("acc9_player", Password);
		await host.RegisterAsync(http, player, ct);
		var client = host.CreateStableClient(http, player);
		var login = await client.LoginAsync(ct);
		login.Accepted.Should().BeTrue();
		var rest = await SignInAsync(host, http, moderator, ct);

		(await rest.DeleteAsync($"/v1/users/{login.UserId}", null, ct)).Success.Should().BeTrue();

		(await client.PollAsync(ct)).Packets.OfType<ServerRestarting>().Should().NotBeEmpty();
		(await host.CreateStableClient(http, player).LoginAsync(ct)).Accepted.Should().BeFalse();
		(await RegisterAsync(host, http, player.Name, Password, ct)).Status.Should().Be(HttpStatusCode.OK);
	}

	// The console deletes any account, an Owner's included, and no one can stop it.
	[Fact]
	[Trait("Story", "ACC-9")]
	[Trait("Technique", "EP")]
	[Trait("Source", Spec + " ACC-9")]
	public async Task ACC_9_Console_Deletes_An_Owner_Account()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await BasilHost.StartAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var viewer = StableIdentity.Create("acc9_viewer", Password);
		await host.CreateAccountAsync(viewer, Moderator, ct);
		var targetId = await host.CreateAccountAsync(StableIdentity.Create("acc9_owner", Password), Owner, ct);
		var rest = await SignInAsync(host, http, viewer, ct);

		var (exitCode, _) = await host.RunConsoleAsync(["users", "acc9_owner", "delete"], ct);

		exitCode.Should().Be(0);
		(await rest.GetAsync($"/v1/users/{targetId}", ct)).Status.Should().Be(HttpStatusCode.NotFound);
	}

	[Fact]
	[Trait("Story", "ACC-10")]
	[Trait("Technique", "BVA")]
	[Trait("Source", Spec + " ACC-10")]
	public async Task ACC_10_Five_Failures_Lock_The_Account_Out_For_15_Minutes()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await BasilHost.StartAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var identity = StableIdentity.Create("acc10_target", Password);
		await host.RegisterAsync(http, identity, ct);
		var wrong = identity with { Password = "WrongPass123!" };

		for (var failure = 0; failure < MaxFailures; failure++)
			(await host.CreateStableClient(http, wrong).LoginAsync(ct)).Accepted.Should().BeFalse();

		// The right password does not get through while the lockout holds.
		(await host.CreateStableClient(http, identity).LoginAsync(ct)).Accepted.Should().BeFalse();
		host.Clock.Advance(LockoutWindow - JustUnder);
		(await host.CreateStableClient(http, identity).LoginAsync(ct)).Accepted.Should().BeFalse();

		host.Clock.Advance(JustUnder);
		(await host.CreateStableClient(http, identity).LoginAsync(ct)).Accepted.Should().BeTrue();
	}

	[Fact]
	[Trait("Story", "ACC-10")]
	[Trait("Technique", "EP")]
	[Trait("Source", Spec + " ACC-10")]
	public async Task ACC_10_Lockout_Of_One_Account_Leaves_Others_From_The_Same_Address()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await BasilHost.StartAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var locked = StableIdentity.Create("acc10_locked", Password);
		var other = StableIdentity.Create("acc10_other", Password);
		await host.RegisterAsync(http, locked, ct);
		await host.RegisterAsync(http, other, ct);

		for (var failure = 0; failure < MaxFailures; failure++)
			await host.CreateStableClient(http, locked with { Password = "WrongPass123!" }).LoginAsync(ct);

		(await host.CreateStableClient(http, locked).LoginAsync(ct)).Accepted.Should().BeFalse();
		(await host.CreateStableClient(http, other).LoginAsync(ct)).Accepted.Should().BeTrue();
	}

	// The remembered password check is not visible from outside; what is visible is that it ends with the password.
	[Fact]
	[Trait("Story", "ACC-10")]
	[Trait("Technique", "Scenario")]
	[Trait("Source", Spec + " ACC-10")]
	public async Task ACC_10_Repeated_Sign_In_Works_Until_The_Password_Changes()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await BasilHost.StartAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var identity = StableIdentity.Create("acc10_memo", Password);
		await host.RegisterAsync(http, identity, ct);
		var first = await SignInAsync(host, http, identity, ct);
		await SignInAsync(host, http, identity, ct);

		(await first.PutAsync($"/v1/users/{first.UserId}/password",
			new { current = Password, @new = "Changed123!" }, ct)).Success.Should().BeTrue();

		(await host.CreateRestClient(http).SignInAsync(identity.Name, Password, ct)).Success.Should().BeFalse();
		(await host.CreateRestClient(http).SignInAsync(identity.Name, "Changed123!", ct)).Success.Should().BeTrue();
	}

	private static async Task<RestClient> SignInAsync(BasilHost host, HttpClient http, StableIdentity identity,
		CancellationToken ct)
	{
		var rest = host.CreateRestClient(http);
		(await rest.SignInAsync(identity.Name, identity.Password, ct)).Success.Should().BeTrue();
		return rest;
	}

	// The osu! client's registration form; BasilHost.RegisterAsync throws on a refusal, which these tests expect.
	private static async Task<(HttpStatusCode Status, string Body)> RegisterAsync(BasilHost host, HttpClient http,
		string name, string password, CancellationToken ct)
	{
		using var request = host.Endpoint.Request(HttpMethod.Post, "osu", "/users");
		request.Content = new FormUrlEncodedContent(
		[
			new KeyValuePair<string, string>("user[username]", name),
			new KeyValuePair<string, string>("user[password]", password),
			new KeyValuePair<string, string>("check", "0")
		]);
		using var response = await http.SendAsync(request, ct);
		return (response.StatusCode, await response.Content.ReadAsStringAsync(ct));
	}

	private static IEnumerable<string> RegistrationErrors(string body, string field = "username")
	{
		using var document = JsonDocument.Parse(body);
		return
		[
			.. document.RootElement.GetProperty("form_error").GetProperty("user").GetProperty(field)
				.EnumerateArray().Select(error => error.GetString()!)
		];
	}

	private static IEnumerable<string> PrivilegesOf(RestReply user)
	{
		return [.. user.Data.GetProperty("privileges").EnumerateArray().Select(privilege => privilege.GetString()!)];
	}
}
