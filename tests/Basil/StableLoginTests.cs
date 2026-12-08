using System.Net;
using Basil.Tests.Shared.Clients.Stable;
using Basil.Tests.Support;

namespace Basil.Tests;

/// <summary>
/// System tests for osu! stable sessions and multiplayer rooms through the real server and simulated edge.
/// </summary>
[Collection(BasilCollection.Name)]
public sealed class StableLoginTests(PostgresServer server)
{
	private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(20);
	private static readonly TimeSpan PollTimeout = TimeSpan.FromSeconds(5);

	[Fact]
	[Trait("Story", "S2")]
	public async Task LoginAsync_ReturnsLoginReplyAndTokenForRegisteredUser()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await BasilHost.StartAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var identity = StableIdentity.Create("s2_player", "SecretPass123!");

		await host.RegisterAsync(http, identity, ct);

		var client = host.CreateStableClient(http, identity);
		var login = await client.LoginAsync(ct);

		login.Status.Should().Be(HttpStatusCode.OK);
		login.Accepted.Should().BeTrue();
		client.Token.Should().NotBeNullOrWhiteSpace();
		login.UserId.Should().BeGreaterThan(0);
		login.Packets.OfType<LoginReply>().Should().ContainSingle().Which.UserId.Should().Be(login.UserId);
	}

	[Fact]
	[Trait("Story", "S2")]
	public async Task LoginAsync_RejectsUnregisteredOrInvalidCredentials()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await BasilHost.StartAsync(server.Postgres, ct);
		using var http = host.CreateHttpClient();
		var identity = StableIdentity.Create("s2_unknown", "WrongPass123!");

		var client = host.CreateStableClient(http, identity);
		var login = await client.LoginAsync(ct);

		login.Accepted.Should().BeFalse();
		client.Token.Should().BeNull();
	}

	[Fact]
	[Trait("Story", "S2")]
	public async Task CreateAndJoinRoom_WorksEndToEndBetweenTwoStableClients()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var host = await BasilHost.StartAsync(server.Postgres, ct);
		using var hostHttp = host.CreateHttpClient();
		using var guestHttp = host.CreateHttpClient();

		var hostId = StableIdentity.Create("s2_room_host", "SecretPass123!");
		var guestId = StableIdentity.Create("s2_room_guest", "SecretPass123!");
		await host.RegisterAsync(hostHttp, hostId, ct);
		await host.RegisterAsync(guestHttp, guestId, ct);

		var roomHost = host.CreateStableClient(hostHttp, hostId);
		var roomGuest = host.CreateStableClient(guestHttp, guestId);
		(await roomHost.LoginAsync(ct)).Accepted.Should().BeTrue();
		(await roomGuest.LoginAsync(ct)).Accepted.Should().BeTrue();

		roomHost.Enqueue(ClientPackets.CreateMatch(ClientPackets.BlankRoom("S2 Normal Room")));
		var created = await roomHost.PollUntilAsync<MatchJoined>(
			packet => packet.Room.Name == "S2 Normal Room", PollInterval, PollTimeout, ct);
		created.Match.Should().NotBeNull();

		var roomId = created.Match!.Room.Id;
		roomGuest.Enqueue(ClientPackets.JoinMatch(roomId));
		var joined = await roomGuest.PollUntilAsync<MatchJoined>(
			packet => packet.Room.Id == roomId, PollInterval, PollTimeout, ct);
		joined.Match.Should().NotBeNull();
	}
}
