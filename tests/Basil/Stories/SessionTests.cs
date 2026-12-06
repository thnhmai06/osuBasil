using System.Net;
using Basil.Domain.Users;
using Basil.Protocol.Irc;
using Basil.Protocol.Irc.Models;
using Basil.Tests.Shared.Clients.Irc;
using Basil.Tests.Shared.Clients.Rest;
using Basil.Tests.Shared.Clients.Stable;
using Basil.Tests.Support;

namespace Basil.Tests.Stories;

/// <summary>
/// ACC-4, ACC-5, ACC-6 and ACC-8: sign-in and session lifetime on the osu! client, the tourney client, IRC and the API,
/// plus the login and logout scenarios of bancho.py tests/integration/domains/cho_test.py. The server runs on a fake
/// clock, so "silent for 10 s" is one <see cref="BasilHost.Clock" /> advance. Cases: tests/Design/account-stories.md.
/// </summary>
[Collection(BasilCollection.Name)]
public sealed class SessionTests(PostgresServer server)
{
	private const string Password = "SecretPass123!";
	private const string Spec = "docs/user-stories.md (before d811eba05)";
	private const string BanchoCho = "bancho.py tests/integration/domains/cho_test.py::";
	private const int UserStatsPacket = 11;

	// The spec's limits: replaceable after 10 s silent, expired after 300 s (osu!, tourney, IRC) or 8 h (API).
	private static readonly TimeSpan ReplaceableAfter = TimeSpan.FromSeconds(10);
	private static readonly TimeSpan ClientExpiry = TimeSpan.FromSeconds(300);
	private static readonly TimeSpan ApiExpiry = TimeSpan.FromHours(8);
	private static readonly TimeSpan JustUnder = TimeSpan.FromMilliseconds(1);

	private static readonly TimeSpan Wait = TimeSpan.FromSeconds(5);

	[Fact]
	[Trait("Story", "ACC-4")]
	[Trait("Technique", "BVA")]
	[Trait("Source", Spec + " ACC-4")]
	public async Task ACC_4_Second_Client_Is_Refused_Until_The_First_Is_Silent_For_10_Seconds()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await BasilHost.StartAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var identity = StableIdentity.Create("acc4_player", Password);
		await host.RegisterAsync(http, identity, ct);
		var first = host.CreateStableClient(http, identity);
		(await first.LoginAsync(ct)).Accepted.Should().BeTrue();

		host.Clock.Advance(ReplaceableAfter - JustUnder);
		var refused = await host.CreateStableClient(http, identity).LoginAsync(ct);

		refused.Accepted.Should().BeFalse();
		refused.Packets.OfType<NotificationReceived>().Select(packet => packet.Text)
			.Should().Contain("User already logged in.");

		host.Clock.Advance(JustUnder);
		var second = host.CreateStableClient(http, identity);
		(await second.LoginAsync(ct)).Accepted.Should().BeTrue();

		// The replaced client is told to sign in again on its next poll.
		IsRestart(await first.PollAsync(ct)).Should().BeTrue();
	}

	[Fact]
	[Trait("Story", "ACC-4")]
	[Trait("Technique", "BVA")]
	[Trait("Source", Spec + " ACC-4")]
	public async Task ACC_4_Client_Expires_After_300_Seconds_Silent()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await BasilHost.StartAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var identity = StableIdentity.Create("acc4_idle", Password);
		await host.RegisterAsync(http, identity, ct);
		var client = host.CreateStableClient(http, identity);
		(await client.LoginAsync(ct)).Accepted.Should().BeTrue();

		host.Clock.Advance(ClientExpiry - JustUnder);
		var alive = await client.PollAsync(ct);

		alive.IsSuccess.Should().BeTrue();
		IsRestart(alive).Should().BeFalse();

		// The poll above was activity, so the session is silent again from here.
		host.Clock.Advance(ClientExpiry);
		IsRestart(await client.PollAsync(ct)).Should().BeTrue();
	}

	[Fact]
	[Trait("Story", "ACC-5")]
	[Trait("Technique", "EP")]
	[Trait("Source", Spec + " ACC-5")]
	public async Task ACC_5_Tournament_Account_Opens_Many_Tourney_Clients_At_Once()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await BasilHost.StartAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var identity = StableIdentity.Create("acc5_staff", Password, tourney: true);
		await host.CreateAccountAsync(identity, UserPrivileges.Player | UserPrivileges.Tournament, ct);

		// One manager and two slots, all signed in while the others are active.
		var clients = Enumerable.Range(0, 3).Select(_ => host.CreateStableClient(http, identity)).ToList();
		var logins = new List<StableLoginResult>();
		foreach (var client in clients) logins.Add(await client.LoginAsync(ct));

		logins.Should().OnlyContain(login => login.Accepted);
		clients.Select(client => client.Token).Should().OnlyHaveUniqueItems();
	}

	[Fact]
	[Trait("Story", "ACC-5")]
	[Trait("Technique", "EP")]
	[Trait("Source", Spec + " ACC-5")]
	public async Task ACC_5_Player_Without_Tournament_Is_Refused_On_The_Tourney_Client()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await BasilHost.StartAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var identity = StableIdentity.Create("acc5_player", Password, tourney: true);
		await host.RegisterAsync(http, identity, ct);

		var login = await host.CreateStableClient(http, identity).LoginAsync(ct);

		login.Accepted.Should().BeFalse();
	}

	[Fact]
	[Trait("Story", "ACC-5")]
	[Trait("Technique", "BVA")]
	[Trait("Source", Spec + " ACC-5")]
	public async Task ACC_5_Tourney_Client_Expires_After_300_Seconds_Silent()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await BasilHost.StartAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var identity = StableIdentity.Create("acc5_idle", Password, tourney: true);
		await host.CreateAccountAsync(identity, UserPrivileges.Player | UserPrivileges.Tournament, ct);
		var client = host.CreateStableClient(http, identity);
		(await client.LoginAsync(ct)).Accepted.Should().BeTrue();

		host.Clock.Advance(ClientExpiry - JustUnder);
		IsRestart(await client.PollAsync(ct)).Should().BeFalse();

		host.Clock.Advance(ClientExpiry);
		IsRestart(await client.PollAsync(ct)).Should().BeTrue();
	}

	[Fact]
	[Trait("Story", "ACC-6")]
	[Trait("Technique", "EP")]
	[Trait("Source", Spec + " ACC-6")]
	public async Task ACC_6_Irc_And_Api_Sign_In_Alongside_The_Osu_Client()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await BasilHost.StartAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var identity = StableIdentity.Create("acc6_all", Password);
		await host.RegisterAsync(http, identity, ct);

		var stable = host.CreateStableClient(http, identity);
		(await stable.LoginAsync(ct)).Accepted.Should().BeTrue();
		await using var irc = host.CreateIrcClient(identity.Name, identity.Password);
		(await irc.ConnectAsync(Wait, ct)).Welcomed.Should().BeTrue();
		await irc.JoinAsync("#osu", ct);
		var rest = host.CreateRestClient(http);
		(await rest.SignInAsync(identity.Name, identity.Password, ct)).Success.Should().BeTrue();

		// Each kind is its own session: the later sign-ins replaced nothing.
		IsRestart(await stable.PollAsync(ct)).Should().BeFalse();
		await IsInChannelAsync(irc, ct);
		(await rest.GetAsync("/v1/auth/session", ct)).Status.Should().Be(HttpStatusCode.OK);
	}

	[Fact]
	[Trait("Story", "ACC-6")]
	[Trait("Technique", "BVA")]
	[Trait("Source", Spec + " ACC-6")]
	public async Task ACC_6_Irc_Is_Refused_Until_The_First_Connection_Is_Silent_For_10_Seconds()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await BasilHost.StartAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var identity = StableIdentity.Create("acc6_irc", Password);
		await host.RegisterAsync(http, identity, ct);
		await using var first = host.CreateIrcClient(identity.Name, identity.Password);
		(await first.ConnectAsync(Wait, ct)).Welcomed.Should().BeTrue();

		host.Clock.Advance(ReplaceableAfter - JustUnder);
		await using (var refused = host.CreateIrcClient(identity.Name, identity.Password))
		{
			var registration = await refused.ConnectAsync(Wait, ct);

			registration.Welcomed.Should().BeFalse();
			registration.Line!.Command.Should().Be(Numeric(IrcNumericReply.ErrPasswdMismatch));
		}

		host.Clock.Advance(JustUnder);
		using var closed = first.Expect(line => line.Command == IrcVerb.Error);
		await using var second = host.CreateIrcClient(identity.Name, identity.Password);

		(await second.ConnectAsync(Wait, ct)).Welcomed.Should().BeTrue();
		await IsClosedAsync(closed, ct);
	}

	[Fact]
	[Trait("Story", "ACC-6")]
	[Trait("Technique", "BVA")]
	[Trait("Source", Spec + " ACC-6")]
	public async Task ACC_6_Irc_Expires_After_300_Seconds_Silent()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await BasilHost.StartAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var identity = StableIdentity.Create("acc6_irc_idle", Password);
		await host.RegisterAsync(http, identity, ct);
		await using var irc = host.CreateIrcClient(identity.Name, identity.Password);
		(await irc.ConnectAsync(Wait, ct)).Welcomed.Should().BeTrue();
		await irc.JoinAsync("#osu", ct);

		host.Clock.Advance(ClientExpiry - JustUnder);
		await IsInChannelAsync(irc, ct);

		host.Clock.Advance(ClientExpiry);
		using var closed = irc.Expect(line => line.Command == IrcVerb.Error);
		await irc.SendAsync(new IrcMessage(IrcVerb.Names, null, "#osu"), ct);

		await IsClosedAsync(closed, ct);
	}

	[Fact]
	[Trait("Story", "ACC-6")]
	[Trait("Technique", "EP")]
	[Trait("Source", Spec + " ACC-6")]
	public async Task ACC_6_Every_Api_Sign_In_Is_A_New_Session_And_None_Is_Replaced()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await BasilHost.StartAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var identity = StableIdentity.Create("acc6_api", Password);
		await host.RegisterAsync(http, identity, ct);
		var first = host.CreateRestClient(http);
		(await first.SignInAsync(identity.Name, identity.Password, ct)).Success.Should().BeTrue();

		// Silent past the replace limit of the other kinds, then another sign-in.
		host.Clock.Advance(ReplaceableAfter);
		var second = host.CreateRestClient(http);
		(await second.SignInAsync(identity.Name, identity.Password, ct)).Success.Should().BeTrue();

		var firstSession = await first.GetAsync("/v1/auth/session", ct);
		var secondSession = await second.GetAsync("/v1/auth/session", ct);
		firstSession.Status.Should().Be(HttpStatusCode.OK);
		secondSession.Status.Should().Be(HttpStatusCode.OK);
		SessionId(secondSession).Should().NotBe(SessionId(firstSession));
	}

	[Fact]
	[Trait("Story", "ACC-6")]
	[Trait("Technique", "BVA")]
	[Trait("Source", Spec + " ACC-6")]
	public async Task ACC_6_Api_Session_Expires_After_8_Hours_Silent()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await BasilHost.StartAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var identity = StableIdentity.Create("acc6_api_idle", Password);
		await host.RegisterAsync(http, identity, ct);
		var rest = host.CreateRestClient(http);
		(await rest.SignInAsync(identity.Name, identity.Password, ct)).Success.Should().BeTrue();

		host.Clock.Advance(ApiExpiry - JustUnder);
		(await rest.GetAsync("/v1/auth/session", ct)).Status.Should().Be(HttpStatusCode.OK);

		host.Clock.Advance(ApiExpiry);
		(await rest.GetAsync("/v1/auth/session", ct)).Status.Should().Be(HttpStatusCode.Unauthorized);
	}

	[Fact]
	[Trait("Story", "ACC-8")]
	[Trait("Technique", "Scenario")]
	[Trait("Source", Spec + " ACC-8")]
	public async Task ACC_8_Sign_Out_Everywhere_Closes_Every_Session_Of_The_Account()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await BasilHost.StartAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var identity = StableIdentity.Create("acc8_player", Password);
		await host.RegisterAsync(http, identity, ct);

		var stable = host.CreateStableClient(http, identity);
		(await stable.LoginAsync(ct)).Accepted.Should().BeTrue();
		await using var irc = host.CreateIrcClient(identity.Name, identity.Password);
		(await irc.ConnectAsync(Wait, ct)).Welcomed.Should().BeTrue();
		var other = host.CreateRestClient(http);
		(await other.SignInAsync(identity.Name, identity.Password, ct)).Success.Should().BeTrue();
		var caller = host.CreateRestClient(http);
		(await caller.SignInAsync(identity.Name, identity.Password, ct)).Success.Should().BeTrue();
		using var ircClosed = irc.Expect(line => line.Command == IrcVerb.Error);

		var signOut = await caller.DeleteAsync($"/v1/users/{caller.UserId}/sessions", new { keepCurrent = false }, ct);

		signOut.Success.Should().BeTrue();
		IsRestart(await stable.PollAsync(ct)).Should().BeTrue();
		await IsClosedAsync(ircClosed, ct);
		(await other.GetAsync("/v1/auth/session", ct)).Status.Should().Be(HttpStatusCode.Unauthorized);
		(await caller.GetAsync("/v1/auth/session", ct)).Status.Should().Be(HttpStatusCode.Unauthorized);
	}

	[Fact]
	[Trait("Story", "ACC-4")]
	[Trait("Technique", "Scenario")]
	[Trait("Source", BanchoCho + "test_bancho_login_packet_dispatch_and_logout_lifecycle")]
	public async Task ACC_4_Login_Dispatches_Packets_And_Logout_Frees_The_Session()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await BasilHost.StartAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var identity = StableIdentity.Create("cho_lifecycle", Password);
		await host.RegisterAsync(http, identity, ct);
		var client = host.CreateStableClient(http, identity);
		var login = await client.LoginAsync(ct);
		login.Accepted.Should().BeTrue();

		// REQUEST_STATUS_UPDATE is answered with the player's own stats (packet 11, user id first).
		var status = await client.SendAsync(ct, ClientPackets.RequestStatusUpdate());
		status.Packets.OfType<OtherPacket>()
			.Where(packet => packet.Id == UserStatsPacket)
			.Select(packet => BitConverter.ToInt32(packet.Payload, 0))
			.Should().Contain(login.UserId);

		// A token the server does not know is told to restart, as after a server restart.
		IsRestart(await PollWithTokenAsync(host, http, "unknown-token", ct)).Should().BeTrue();

		// bancho.py ignores a logout in the first second of a session; the test moves its login time back 2 s.
		host.Clock.Advance(TimeSpan.FromSeconds(2));
		(await client.LogoutAsync(ct)).IsSuccess.Should().BeTrue();

		// The session is gone, so signing in again at once is not refused as "already logged in".
		(await host.CreateStableClient(http, identity).LoginAsync(ct)).Accepted.Should().BeTrue();
	}

	[Fact]
	[Trait("Story", "ACC-4")]
	[Trait("Technique", "EP")]
	[Trait("Source", BanchoCho + "test_bancho_login_rejects_incorrect_credentials_without_a_session")]
	public async Task ACC_4_Wrong_Password_Opens_No_Session()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await BasilHost.StartAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var identity = StableIdentity.Create("cho_wrongpass", Password);
		await host.RegisterAsync(http, identity, ct);

		var wrong = await host.CreateStableClient(http, identity with { Password = $"incorrect-{Password}" })
			.LoginAsync(ct);

		wrong.Status.Should().Be(HttpStatusCode.OK);
		wrong.Accepted.Should().BeFalse();
		wrong.UserId.Should().BeNegative();

		// No session was left behind: the right password signs in at once instead of finding the account online.
		(await host.CreateStableClient(http, identity).LoginAsync(ct)).Accepted.Should().BeTrue();
	}

	[Theory]
	[Trait("Story", "ACC-6")]
	[Trait("Technique", "EP")]
	[Trait("Source", Spec + " ACC-6")]
	[InlineData("irc")]
	[InlineData("api")]
	public async Task ACC_6_Wrong_Password_Opens_No_Irc_Or_Api_Session(string channel)
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await BasilHost.StartAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var identity = StableIdentity.Create($"acc6_wrong_{channel}", Password);
		await host.RegisterAsync(http, identity, ct);
		const string wrongPassword = "WrongPass123!";

		if (channel == "irc")
		{
			await using var irc = host.CreateIrcClient(identity.Name, wrongPassword);
			var registration = await irc.ConnectAsync(Wait, ct);

			registration.Welcomed.Should().BeFalse();
			registration.Line!.Command.Should().Be(Numeric(IrcNumericReply.ErrPasswdMismatch));
		}
		else
		{
			var rest = host.CreateRestClient(http);
			var signIn = await rest.SignInAsync(identity.Name, wrongPassword, ct);

			signIn.Status.Should().Be(HttpStatusCode.Unauthorized);
			rest.Token.Should().BeNull();
		}

		// An IRC session left behind would refuse this connection for 10 s.
		await using var right = host.CreateIrcClient(identity.Name, identity.Password);
		(await right.ConnectAsync(Wait, ct)).Welcomed.Should().BeTrue();
	}

	private static async Task IsInChannelAsync(IrcClient irc, CancellationToken ct)
	{
		var names = await irc.NamesAsync("#osu", Wait, ct);

		names.Should().NotBeNull();
		names!.Command.Should().Be(Numeric(IrcNumericReply.RplEndOfNames));
	}

	// The server closes a connection with an ERROR line before it hangs up.
	private static async Task IsClosedAsync(IrcExpectation closed, CancellationToken ct)
	{
		var line = await closed.WaitAsync(Wait, ct);

		line.Should().NotBeNull();
		line!.Command.Should().Be(IrcVerb.Error);
	}

	private static bool IsRestart(StableExchange exchange)
	{
		return exchange.Packets.OfType<ServerRestarting>().Any();
	}

	private static string Numeric(IrcNumericReply reply)
	{
		return ((int)reply).ToString("D3");
	}

	private static long SessionId(RestReply reply)
	{
		return reply.Data.GetProperty("sessionId").GetInt64();
	}

	// StableClient only polls with the token it was given; bancho.py's test also polls with a made-up one.
	private static async Task<StableExchange> PollWithTokenAsync(BasilHost host, HttpClient http, string token,
		CancellationToken ct)
	{
		using var request = host.Endpoint.Request(HttpMethod.Post, "c", "/");
		request.Headers.UserAgent.ParseAdd("osu!");
		request.Headers.Add("osu-token", token);
		request.Content = new ByteArrayContent(ClientPackets.Ping());
		using var response = await http.SendAsync(request, ct);
		var body = await response.Content.ReadAsByteArrayAsync(ct);
		return new StableExchange(response.StatusCode, response.IsSuccessStatusCode ? StablePacket.ReadAll(body) : []);
	}
}
