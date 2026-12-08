using System.Net;
using System.Text.Json;
using Basil.Protocol.Irc.Models;
using Basil.Tests.Shared.Clients.Stable;
using Basil.Tests.Support;

namespace Basil.Tests;

/// <summary>
/// Verifies that osu!web, IRC, REST, and SSE simulated clients reach the in-process host through the simulated edge.
/// </summary>
[Collection(BasilCollection.Name)]
public sealed class HostClientsConnectivityTests(PostgresServer server)
{
	private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(20);
	private static readonly TimeSpan WaitTimeout = TimeSpan.FromSeconds(5);

	[Fact]
	[Trait("Story", "S2")]
	public async Task OsuWebClient_ReachesEndpointsOnlyWithActiveStableSession()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await BasilHost.StartAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var identity = StableIdentity.Create("s2_web_player", "SecretPass123!");
		await host.RegisterAsync(http, identity, ct);

		var web = host.CreateOsuWebClient(http, identity);
		var beforeLogin = await web.GetFriendsAsync(ct);
		beforeLogin.Status.Should().Be(HttpStatusCode.Unauthorized);

		var stable = host.CreateStableClient(http, identity);
		(await stable.LoginAsync(ct)).Accepted.Should().BeTrue();

		var afterLogin = await web.GetFriendsAsync(ct);
		afterLogin.Status.Should().Be(HttpStatusCode.OK);
		afterLogin.Body.Should().BeEmpty();
	}

	[Fact]
	[Trait("Story", "S2")]
	public async Task IrcClient_ConnectsOverTlsWithProxyHeaderAndJoinsChannel()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await BasilHost.StartAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var identity = StableIdentity.Create("s2_irc_user", "SecretPass123!");
		await host.RegisterAsync(http, identity, ct);

		await using var irc = host.CreateIrcClient(identity.Name, identity.Password);
		var registration = await irc.ConnectAsync(WaitTimeout, ct);

		registration.Line.Should().NotBeNull();
		registration.Line!.Command.Should().Be(((int)IrcNumericReply.RplWelcome).ToString("D3"));

		await irc.JoinAsync("#osu", ct);
		var endOfNames = await irc.NamesAsync("#osu", WaitTimeout, ct);
		endOfNames.Should().NotBeNull();
		endOfNames!.Command.Should().Be(((int)IrcNumericReply.RplEndOfNames).ToString("D3"));
	}

	[Fact]
	[Trait("Story", "S2")]
	public async Task RestClient_SignIn_ReturnsBearerTokenAndUserId()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await BasilHost.StartAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var identity = StableIdentity.Create("s2_rest_signin", "SecretPass123!");
		await host.RegisterAsync(http, identity, ct);

		var rest = host.CreateRestClient(http);
		var signIn = await rest.SignInAsync(identity.Name, identity.Password, ct);

		signIn.Status.Should().Be(HttpStatusCode.Created);
		signIn.Success.Should().BeTrue();
		rest.Token.Should().NotBeNullOrWhiteSpace();
		rest.UserId.Should().BeGreaterThan(0);
	}

	[Fact]
	[Trait("Story", "S2")]
	public async Task RestClient_GetUserProfile_ReturnsAccountDetails()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await BasilHost.StartAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var identity = StableIdentity.Create("s2_rest_profile", "SecretPass123!");
		await host.RegisterAsync(http, identity, ct);

		var rest = host.CreateRestClient(http);
		(await rest.SignInAsync(identity.Name, identity.Password, ct)).Success.Should().BeTrue();

		var profile = await rest.GetAsync($"/v1/users/{rest.UserId}", ct);
		profile.Status.Should().Be(HttpStatusCode.OK);
		profile.Success.Should().BeTrue();
		profile.Data.GetProperty("name").GetString().Should().Be(identity.Name);
	}

	[Fact]
	[Trait("Story", "S2")]
	public async Task RestClient_SignOut_ClearsSessionToken()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await BasilHost.StartAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var identity = StableIdentity.Create("s2_rest_signout", "SecretPass123!");
		await host.RegisterAsync(http, identity, ct);

		var rest = host.CreateRestClient(http);
		(await rest.SignInAsync(identity.Name, identity.Password, ct)).Success.Should().BeTrue();

		var signOut = await rest.SignOutAsync(ct);
		signOut.Success.Should().BeTrue();
		rest.Token.Should().BeNull();
	}

	[Fact]
	[Trait("Story", "S2")]
	public async Task StableClient_StartSpectating_NotifiesTargetPlayer()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await BasilHost.StartAsync(server.Postgres, ct);
		using var playerHttp = host.CreateHttpClient();
		using var viewerHttp = host.CreateHttpClient();

		var playerId = StableIdentity.Create("s2_spec_target", "SecretPass123!");
		var viewerId = StableIdentity.Create("s2_spec_viewer", "SecretPass123!");
		await host.RegisterAsync(playerHttp, playerId, ct);
		await host.RegisterAsync(viewerHttp, viewerId, ct);

		var player = host.CreateStableClient(playerHttp, playerId);
		var viewer = host.CreateStableClient(viewerHttp, viewerId);
		var playerLogin = await player.LoginAsync(ct);
		playerLogin.Accepted.Should().BeTrue();
		(await viewer.LoginAsync(ct)).Accepted.Should().BeTrue();

		await viewer.SendAsync(ct, ClientPackets.StartSpectating(playerLogin.UserId));
		var joined = await player.PollUntilAsync<SpectatorJoined>(
			packet => packet.UserId == viewer.UserId, PollInterval, WaitTimeout, ct);

		joined.Match.Should().NotBeNull();
		joined.Match!.UserId.Should().Be(viewer.UserId);
	}

	[Fact]
	[Trait("Story", "S2")]
	public async Task SseStream_SpectateEndpoint_EmitsInitialSnapshotEvent()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await BasilHost.StartAsync(server.Postgres, ct);
		using var playerHttp = host.CreateHttpClient();
		using var apiHttp = host.CreateHttpClient();

		var playerId = StableIdentity.Create("s2_sse_target", "SecretPass123!");
		var viewerId = StableIdentity.Create("s2_sse_viewer", "SecretPass123!");
		await host.RegisterAsync(playerHttp, playerId, ct);
		await host.RegisterAsync(apiHttp, viewerId, ct);

		var player = host.CreateStableClient(playerHttp, playerId);
		var playerLogin = await player.LoginAsync(ct);
		playerLogin.Accepted.Should().BeTrue();

		var rest = host.CreateRestClient(apiHttp);
		(await rest.SignInAsync(viewerId.Name, viewerId.Password, ct)).Success.Should().BeTrue();

		using var stream = await rest.OpenStreamAsync($"/v1/users/{playerLogin.UserId}/spectate", true, ct);
		stream.Status.Should().Be(HttpStatusCode.OK);

		using var readTimeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
		readTimeout.CancelAfter(WaitTimeout);
		await using var events = stream.ReadAsync(readTimeout.Token).GetAsyncEnumerator(readTimeout.Token);
		(await events.MoveNextAsync()).Should().BeTrue();

		events.Current.Event.Should().Be("snapshot");
		using var payload = JsonDocument.Parse(events.Current.Data);
		var user = payload.RootElement.GetProperty("user");
		user.GetProperty("id").GetInt32().Should().Be(playerLogin.UserId);
		user.GetProperty("name").GetString().Should().Be(playerId.Name);
		payload.RootElement.TryGetProperty("status", out _).Should().BeTrue();
	}
}
