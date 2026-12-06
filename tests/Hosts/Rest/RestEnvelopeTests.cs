using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Basil.Domain.Users;
using Basil.Infrastructure.Shared.Storage;
using FluentAssertions.Execution;
using Microsoft.Extensions.DependencyInjection;

namespace Basil.Host.Rest.Tests;

[Collection(PostgresCollection.Name)]
public sealed class RestEnvelopeTests(PostgresServer server)
{
	private static readonly string[] EnvelopeKeys =
		["success", "code", "message", "data", "meta", "errors", "timestamp"];

	[Fact]
	[Trait("Technique", "EP")]
	[Trait("Story", "RH-00")]
	[Trait("Source", "write-tests.md")]
	public async Task RH_00_Factory_UsesIsolatedDataDirectory()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var db = await server.Postgres.CreateDatabaseAsync(ct);
		var originalBase = AppContext.BaseDirectory;
		await using var factory = new BasilRestFactory(db);
		using var client = factory.CreateApiClient();
		using var response = await client.GetAsync("/health", ct);

		response.EnsureSuccessStatusCode();
		var paths = factory.Services.GetRequiredService<DataPaths>();
		using var _ = new AssertionScope();
		paths.Root.Should().Be(Path.Combine(db.DataDirectory, "Data"));
		paths.Cache.Path.Should().Be(Path.Combine(db.DataDirectory, "Cache"));
		paths.Temp.Should().Be(Path.Combine(db.DataDirectory, "Temp"));
		AppContext.BaseDirectory.Should().Be(originalBase);
	}

	[Fact]
	[Trait("Technique", "EP")]
	[Trait("Story", "RH-01")]
	[Trait("Source", "response-envelope.md")]
	public async Task RH_01_Health_ReturnsSuccessEnvelope()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var db = await server.Postgres.CreateDatabaseAsync(ct);
		await using var factory = new BasilRestFactory(db);
		using var client = factory.CreateApiClient();

		using var response = await client.GetAsync("/health", ct);
		var json = await ReadJsonAsync(response, ct);

		using var _ = new AssertionScope();
		response.StatusCode.Should().Be(HttpStatusCode.OK);
		AssertEnvelopeShape(json, expectedSuccess: true, expectedCode: 200, factory.Clock.GetUtcNow());
		json.GetProperty("data").GetString().Should().Be("healthy");
		json.GetProperty("meta").ValueKind.Should().Be(JsonValueKind.Null);
		json.GetProperty("errors").ValueKind.Should().Be(JsonValueKind.Null);
	}

	[Fact]
	[Trait("Technique", "EP")]
	[Trait("Story", "ACC-6")]
	[Trait("Source", "response-envelope.md")]
	public async Task RH_02_Login_ReturnsCreatedEnvelopeWithToken()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var db = await server.Postgres.CreateDatabaseAsync(ct);
		await using var factory = new BasilRestFactory(db);
		var user = await factory.CreateUserAsync("alice_rest", "password123", ct: ct);
		using var client = factory.CreateApiClient();

		using var response = await client.PostAsJsonAsync("/v1/auth/login",
			new { username = "alice_rest", password = "password123" }, ct);
		var json = await ReadJsonAsync(response, ct);

		using var _ = new AssertionScope();
		response.StatusCode.Should().Be(HttpStatusCode.Created);
		AssertEnvelopeShape(json, expectedSuccess: true, expectedCode: 201, factory.Clock.GetUtcNow());
		var data = json.GetProperty("data");
		data.GetProperty("token").GetString().Should().NotBeNullOrWhiteSpace();
		data.GetProperty("userId").GetInt32().Should().Be(user.Id);
		data.GetProperty("sessionId").GetInt64().Should().BeGreaterThan(0);
		data.GetProperty("expiresAt").GetDateTimeOffset().Should().Be(factory.Clock.GetUtcNow().AddHours(8));
		json.GetProperty("meta").ValueKind.Should().Be(JsonValueKind.Null);
		json.GetProperty("errors").ValueKind.Should().Be(JsonValueKind.Null);
	}

	[Fact]
	[Trait("Technique", "EP")]
	[Trait("Story", "RH-03")]
	[Trait("Source", "response-envelope.md")]
	public async Task RH_03_ListUsers_ReturnsPagedEnvelopeWithMeta()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var db = await server.Postgres.CreateDatabaseAsync(ct);
		await using var factory = new BasilRestFactory(db);
		await factory.CreateUserAsync("paged_user", "password123", ct: ct);
		var token = await SignInAsync(factory, "paged_user", "password123", ct);
		using var client = factory.CreateApiClient(token);

		using var response = await client.GetAsync("/v1/users?offset=0&limit=10", ct);
		var json = await ReadJsonAsync(response, ct);

		using var _ = new AssertionScope();
		response.StatusCode.Should().Be(HttpStatusCode.OK);
		AssertEnvelopeShape(json, expectedSuccess: true, expectedCode: 200, factory.Clock.GetUtcNow());
		json.GetProperty("data").ValueKind.Should().Be(JsonValueKind.Array);
		var meta = json.GetProperty("meta");
		meta.ValueKind.Should().Be(JsonValueKind.Object);
		meta.GetProperty("offset").GetInt32().Should().Be(0);
		meta.GetProperty("limit").GetInt32().Should().Be(10);
		meta.GetProperty("hasNext").GetBoolean().Should().BeFalse();
		json.GetProperty("errors").ValueKind.Should().Be(JsonValueKind.Null);
	}

	[Fact]
	[Trait("Technique", "EP")]
	[Trait("Story", "RH-04")]
	[Trait("Source", "response-envelope.md")]
	public async Task RH_04_Logout_ReturnsDoneEnvelopeWithNullData()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var db = await server.Postgres.CreateDatabaseAsync(ct);
		await using var factory = new BasilRestFactory(db);
		await factory.CreateUserAsync("logout_user", "password123", ct: ct);
		var token = await SignInAsync(factory, "logout_user", "password123", ct);
		using var client = factory.CreateApiClient(token);

		using var response = await client.PostAsync("/v1/auth/logout", content: null, ct);
		var json = await ReadJsonAsync(response, ct);

		using var _ = new AssertionScope();
		response.StatusCode.Should().Be(HttpStatusCode.OK);
		AssertEnvelopeShape(json, expectedSuccess: true, expectedCode: 200, factory.Clock.GetUtcNow());
		json.GetProperty("data").ValueKind.Should().Be(JsonValueKind.Null);
		json.GetProperty("meta").ValueKind.Should().Be(JsonValueKind.Null);
		json.GetProperty("errors").ValueKind.Should().Be(JsonValueKind.Null);
	}

	[Theory]
	[InlineData("/v1/auth/session", "GET")]
	[InlineData("/v1/users/1", "GET")]
	[InlineData("/v1/rooms", "POST")]
	[Trait("Technique", "EP")]
	[Trait("Story", "API-4")]
	[Trait("Source", "response-envelope.md")]
	public async Task RH_05_ProtectedRoute_WithoutToken_Returns401Envelope(string path, string method)
	{
		var ct = TestContext.Current.CancellationToken;
		await using var db = await server.Postgres.CreateDatabaseAsync(ct);
		await using var factory = new BasilRestFactory(db);
		using var client = factory.CreateApiClient();

		using var request = new HttpRequestMessage(new HttpMethod(method), path);
		using var response = await client.SendAsync(request, ct);
		var json = await ReadJsonAsync(response, ct);

		using var _ = new AssertionScope();
		response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
		AssertErrorEnvelope(json, expectedCode: 401, expectedErrorCode: "unauthorized", factory.Clock.GetUtcNow());
	}

	[Theory]
	[InlineData("Bearer", "not-a-valid-token")]
	[InlineData("Bearer", "")]
	[InlineData("Basic", "dXNlcjpwYXNz")]
	[Trait("Technique", "EP")]
	[Trait("Story", "API-4")]
	[Trait("Source", "response-envelope.md")]
	public async Task RH_06_ProtectedRoute_WithInvalidAuthorization_Returns401Envelope(string scheme, string parameter)
	{
		var ct = TestContext.Current.CancellationToken;
		await using var db = await server.Postgres.CreateDatabaseAsync(ct);
		await using var factory = new BasilRestFactory(db);
		using var client = factory.CreateApiClient();
		client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(scheme, parameter);

		using var response = await client.GetAsync("/v1/auth/session", ct);
		var json = await ReadJsonAsync(response, ct);

		using var _ = new AssertionScope();
		response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
		AssertErrorEnvelope(json, expectedCode: 401, expectedErrorCode: "unauthorized", factory.Clock.GetUtcNow());
	}

	[Fact]
	[Trait("Technique", "DT")]
	[Trait("Story", "TR-3")]
	[Trait("Source", "response-envelope.md")]
	public async Task RH_07_CreateRoom_ByPlainPlayer_Returns403PrivilegeDenied()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var db = await server.Postgres.CreateDatabaseAsync(ct);
		await using var factory = new BasilRestFactory(db);
		await factory.CreateUserAsync("plain_player", "password123",
			UserPrivileges.Player | UserPrivileges.Supporter, ct);
		var token = await SignInAsync(factory, "plain_player", "password123", ct);
		using var client = factory.CreateApiClient(token);

		using var response = await client.PostAsJsonAsync("/v1/rooms", new { name = "Match 1" }, ct);
		var json = await ReadJsonAsync(response, ct);

		using var _ = new AssertionScope();
		response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
		AssertErrorEnvelope(json, expectedCode: 403, expectedErrorCode: "privilegeDenied", factory.Clock.GetUtcNow());
	}

	[Fact]
	[Trait("Technique", "DT")]
	[Trait("Story", "RH-08")]
	[Trait("Source", "response-envelope.md")]
	public async Task RH_08_CreateUser_ByPlainPlayer_Returns403PrivilegeDenied()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var db = await server.Postgres.CreateDatabaseAsync(ct);
		await using var factory = new BasilRestFactory(db);
		await factory.CreateUserAsync("plain_caller", "password123",
			UserPrivileges.Player | UserPrivileges.Supporter, ct);
		var token = await SignInAsync(factory, "plain_caller", "password123", ct);
		using var client = factory.CreateApiClient(token);

		using var response = await client.PostAsJsonAsync("/v1/users",
			new { username = "new_target", password = "password123" }, ct);
		var json = await ReadJsonAsync(response, ct);

		using var _ = new AssertionScope();
		response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
		AssertErrorEnvelope(json, expectedCode: 403, expectedErrorCode: "privilegeDenied", factory.Clock.GetUtcNow());
	}

	[Theory]
	[InlineData("/v1/does-not-exist")]
	[InlineData("/v1/users/999999")]
	[InlineData("/v1/rooms/999999")]
	[InlineData("/v1/matches/999999")]
	[Trait("Technique", "EP")]
	[Trait("Story", "API-2")]
	[Trait("Source", "response-envelope.md")]
	public async Task RH_09_UnknownRouteOrResource_Returns404Envelope(string path)
	{
		var ct = TestContext.Current.CancellationToken;
		await using var db = await server.Postgres.CreateDatabaseAsync(ct);
		await using var factory = new BasilRestFactory(db);
		await factory.CreateUserAsync("reader_404", "password123", ct: ct);
		var token = await SignInAsync(factory, "reader_404", "password123", ct);
		using var client = factory.CreateApiClient(token);

		using var response = await client.GetAsync(path, ct);
		var json = await ReadJsonAsync(response, ct);

		using var _ = new AssertionScope();
		response.StatusCode.Should().Be(HttpStatusCode.NotFound);
		AssertErrorEnvelope(json, expectedCode: 404, expectedErrorCode: "notFound", factory.Clock.GetUtcNow());
	}

	[Theory]
	[InlineData("/v1/users/99999999999999")]
	[InlineData("/v1/users?offset=-1")]
	[InlineData("/v1/users?limit=101")]
	[Trait("Technique", "BVA")]
	[Trait("Story", "RH-10")]
	[Trait("Source", "response-envelope.md")]
	public async Task RH_10_PathOverflowOrInvalidPaging_Returns422Envelope(string path)
	{
		var ct = TestContext.Current.CancellationToken;
		await using var db = await server.Postgres.CreateDatabaseAsync(ct);
		await using var factory = new BasilRestFactory(db);
		await factory.CreateUserAsync("reader_422", "password123", ct: ct);
		var token = await SignInAsync(factory, "reader_422", "password123", ct);
		using var client = factory.CreateApiClient(token);

		using var response = await client.GetAsync(path, ct);
		var json = await ReadJsonAsync(response, ct);

		using var _ = new AssertionScope();
		response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
		AssertErrorEnvelope(json, expectedCode: 422, expectedErrorCode: "invalid", factory.Clock.GetUtcNow());
	}

	[Fact]
	[Trait("Technique", "EP")]
	[Trait("Story", "RH-11")]
	[Trait("Source", "response-envelope.md")]
	public async Task RH_11_MissingLoginFields_Returns422InvalidEnvelope()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var db = await server.Postgres.CreateDatabaseAsync(ct);
		await using var factory = new BasilRestFactory(db);
		using var client = factory.CreateApiClient();

		using var response = await client.PostAsJsonAsync("/v1/auth/login", new { }, ct);
		var json = await ReadJsonAsync(response, ct);

		using var _ = new AssertionScope();
		response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
		AssertErrorEnvelope(json, expectedCode: 422, expectedErrorCode: "invalid", factory.Clock.GetUtcNow());
	}

	[Fact]
	[Trait("Technique", "BVA")]
	[Trait("Story", "ACC-7")]
	[Trait("Source", "response-envelope.md")]
	public async Task RH_12_CreateUser_WithShortPassword_Returns422PasswordTooShortEnvelope()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var db = await server.Postgres.CreateDatabaseAsync(ct);
		await using var factory = new BasilRestFactory(db);
		await factory.CreateUserAsync("mod_422", "password123",
			UserPrivileges.Player | UserPrivileges.Supporter | UserPrivileges.Moderator, ct);
		var token = await SignInAsync(factory, "mod_422", "password123", ct);
		using var client = factory.CreateApiClient(token);

		using var response = await client.PostAsJsonAsync("/v1/users",
			new { username = "short_pw", password = "123" }, ct);
		var json = await ReadJsonAsync(response, ct);

		using var _ = new AssertionScope();
		response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
		AssertErrorEnvelope(json, expectedCode: 422, expectedErrorCode: "passwordTooShort", factory.Clock.GetUtcNow());
	}

	[Fact]
	[Trait("Technique", "EP")]
	[Trait("Story", "RH-13")]
	[Trait("Source", "response-envelope.md")]
	public async Task RH_13_MalformedQueryParameter_Returns400InvalidEnvelope()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var db = await server.Postgres.CreateDatabaseAsync(ct);
		await using var factory = new BasilRestFactory(db);
		await factory.CreateUserAsync("reader_400", "password123", ct: ct);
		var token = await SignInAsync(factory, "reader_400", "password123", ct);
		using var client = factory.CreateApiClient(token);

		using var response = await client.GetAsync("/v1/users?offset=notanint", ct);
		var json = await ReadJsonAsync(response, ct);

		using var _ = new AssertionScope();
		response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
		AssertErrorEnvelope(json, expectedCode: 400, expectedErrorCode: "invalid", factory.Clock.GetUtcNow());
	}

	[Fact]
	[Trait("Technique", "EP")]
	[Trait("Story", "RH-14")]
	[Trait("Source", "response-envelope.md")]
	public async Task RH_14_DuplicateUsername_Returns409NameTakenEnvelope()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var db = await server.Postgres.CreateDatabaseAsync(ct);
		await using var factory = new BasilRestFactory(db);
		await factory.CreateUserAsync("mod_409", "password123",
			UserPrivileges.Player | UserPrivileges.Supporter | UserPrivileges.Moderator, ct);
		var token = await SignInAsync(factory, "mod_409", "password123", ct);
		using var client = factory.CreateApiClient(token);

		using var response = await client.PostAsJsonAsync("/v1/users",
			new { username = "mod_409", password = "password123" }, ct);
		var json = await ReadJsonAsync(response, ct);

		using var _ = new AssertionScope();
		response.StatusCode.Should().Be(HttpStatusCode.Conflict);
		AssertErrorEnvelope(json, expectedCode: 409, expectedErrorCode: "nameTaken", factory.Clock.GetUtcNow());
	}

	[Theory]
	[InlineData("/v1/rooms", UserPrivileges.Tournament)]
	[InlineData("/v1/users", UserPrivileges.Moderator)]
	[Trait("Technique", "DT")]
	[Trait("Story", "RH-15")]
	[Trait("Source", "add-an-endpoint.md")]
	public async Task RH_15_AuthorizedCaller_CanCreateResource(string path, UserPrivileges privilege)
	{
		var ct = TestContext.Current.CancellationToken;
		await using var db = await server.Postgres.CreateDatabaseAsync(ct);
		await using var factory = new BasilRestFactory(db);
		await factory.CreateUserAsync("allowed_caller", "password123", UserPrivileges.Player | privilege, ct);
		var token = await SignInAsync(factory, "allowed_caller", "password123", ct);
		using var client = factory.CreateApiClient(token);

		object body = path == "/v1/rooms"
			? new { name = "Authorized room" }
			: new { username = "created_user", password = "password123" };

		using var response = await client.PostAsJsonAsync(path, body, ct);
		var json = await ReadJsonAsync(response, ct);

		using var _ = new AssertionScope();
		response.StatusCode.Should().Be(HttpStatusCode.Created);
		AssertEnvelopeShape(json, expectedSuccess: true, expectedCode: 201, factory.Clock.GetUtcNow());
		json.GetProperty("data").ValueKind.Should().Be(JsonValueKind.Object);
		json.GetProperty("meta").ValueKind.Should().Be(JsonValueKind.Null);
		json.GetProperty("errors").ValueKind.Should().Be(JsonValueKind.Null);
	}

	internal static async Task<string> SignInAsync(BasilRestFactory factory, string username, string password,
		CancellationToken ct)
	{
		using var client = factory.CreateApiClient();
		using var response = await client.PostAsJsonAsync("/v1/auth/login", new { username, password }, ct);
		response.EnsureSuccessStatusCode();
		var json = await ReadJsonAsync(response, ct);
		return json.GetProperty("data").GetProperty("token").GetString()!;
	}

	internal static async Task<JsonElement> ReadJsonAsync(HttpResponseMessage response, CancellationToken ct)
	{
		response.Content.Headers.ContentType?.MediaType.Should().Be("application/json");
		var raw = await response.Content.ReadAsStringAsync(ct);
		using var doc = JsonDocument.Parse(raw);
		return doc.RootElement.Clone();
	}

	private static void AssertEnvelopeShape(JsonElement json, bool expectedSuccess, int expectedCode,
		DateTimeOffset expectedTimestamp)
	{
		json.ValueKind.Should().Be(JsonValueKind.Object);
		var names = json.EnumerateObject().Select(p => p.Name).ToArray();
		names.Should().BeEquivalentTo(EnvelopeKeys);
		json.GetProperty("success").GetBoolean().Should().Be(expectedSuccess);
		json.GetProperty("code").GetInt32().Should().Be(expectedCode);
		json.GetProperty("message").GetString().Should().NotBeNullOrWhiteSpace();
		json.GetProperty("timestamp").GetDateTimeOffset().Should().Be(expectedTimestamp);
	}

	private static void AssertErrorEnvelope(JsonElement json, int expectedCode, string expectedErrorCode,
		DateTimeOffset expectedTimestamp)
	{
		AssertEnvelopeShape(json, expectedSuccess: false, expectedCode: expectedCode, expectedTimestamp);
		json.GetProperty("data").ValueKind.Should().Be(JsonValueKind.Null);
		json.GetProperty("meta").ValueKind.Should().Be(JsonValueKind.Null);
		var errors = json.GetProperty("errors");
		errors.ValueKind.Should().Be(JsonValueKind.Object);
		errors.EnumerateObject().Select(property => property.Name).Should().Equal("code");
		errors.GetProperty("code").GetString().Should().Be(expectedErrorCode);
	}
}
