using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Basil.Domain.Users;
using FluentAssertions.Execution;

namespace Basil.Host.Rest.Tests;

[Collection(PostgresCollection.Name)]
public sealed class OpenApiContractTests(PostgresServer server)
{
	[Fact]
	[Trait("Technique", "EP")]
	[Trait("Story", "RH-18")]
	[Trait("Source", "response-envelope.md")]
	public async Task RH_18_OpenApi_MatchesRuntimeResponsesForPrimaryRoutes()
	{
		var ct = TestContext.Current.CancellationToken;
		await using var db = await server.Postgres.CreateDatabaseAsync(ct);
		await using var factory = new BasilRestFactory(db);

		var player = await factory.CreateUserAsync("oa_player", "password123",
			UserPrivileges.Player | UserPrivileges.Supporter, ct);
		await factory.CreateUserAsync("oa_tourney", "password123",
			UserPrivileges.Player | UserPrivileges.Supporter | UserPrivileges.Tournament, ct);
		await factory.CreateUserAsync("oa_mod", "password123",
			UserPrivileges.Player | UserPrivileges.Supporter | UserPrivileges.Moderator, ct);

		var playerToken = await RestEnvelopeTests.SignInAsync(factory, "oa_player", "password123", ct);
		var tourneyToken = await RestEnvelopeTests.SignInAsync(factory, "oa_tourney", "password123", ct);
		var modToken = await RestEnvelopeTests.SignInAsync(factory, "oa_mod", "password123", ct);

		using var anonClient = factory.CreateApiClient();
		using var playerClient = factory.CreateApiClient(playerToken);
		using var tourneyClient = factory.CreateApiClient(tourneyToken);
		using var modClient = factory.CreateApiClient(modToken);

		using var openApiResponse = await anonClient.GetAsync("/openapi/v1.json", ct);
		openApiResponse.StatusCode.Should().Be(HttpStatusCode.OK);
		var doc = await RestEnvelopeTests.ReadJsonAsync(openApiResponse, ct);

		var schemas = doc.GetProperty("components").GetProperty("schemas");
		schemas.TryGetProperty("SuccessEnvelope", out _).Should().BeTrue();
		schemas.TryGetProperty("ErrorEnvelope", out _).Should().BeTrue();
		schemas.TryGetProperty("PageMeta", out _).Should().BeTrue();

		// Auth routes
		await AssertRouteMatchesAsync(doc, "/v1/auth/login", "post",
			() => anonClient.PostAsJsonAsync("/v1/auth/login", new { username = "oa_player", password = "password123" }, ct),
			201, ct);
		await AssertRouteMatchesAsync(doc, "/v1/auth/login", "post",
			() => anonClient.PostAsJsonAsync("/v1/auth/login", new { username = "oa_player", password = "wrongpassword" }, ct),
			401, ct);
		await AssertRouteMatchesAsync(doc, "/v1/auth/login", "post",
			() => anonClient.PostAsJsonAsync("/v1/auth/login", new { }, ct),
			422, ct);

		await AssertRouteMatchesAsync(doc, "/v1/auth/session", "get",
			() => playerClient.GetAsync("/v1/auth/session", ct), 200, ct);
		await AssertRouteMatchesAsync(doc, "/v1/auth/session", "get",
			() => anonClient.GetAsync("/v1/auth/session", ct), 401, ct);

		// Users routes
		await AssertRouteMatchesAsync(doc, "/v1/users", "get",
			() => playerClient.GetAsync("/v1/users?offset=0&limit=10", ct), 200, ct, expectMeta: true);
		await AssertRouteMatchesAsync(doc, "/v1/users", "get",
			() => playerClient.GetAsync("/v1/users?offset=-1", ct), 422, ct);
		await AssertRouteMatchesAsync(doc, "/v1/users", "get",
			() => anonClient.GetAsync("/v1/users", ct), 401, ct);

		await AssertRouteMatchesAsync(doc, "/v1/users", "post",
			() => modClient.PostAsJsonAsync("/v1/users", new { username = "oa_created", password = "password123" }, ct),
			201, ct);
		await AssertRouteMatchesAsync(doc, "/v1/users", "post",
			() => playerClient.PostAsJsonAsync("/v1/users", new { username = "oa_denied", password = "password123" }, ct),
			403, ct);
		await AssertRouteMatchesAsync(doc, "/v1/users", "post",
			() => modClient.PostAsJsonAsync("/v1/users", new { username = "oa_created", password = "password123" }, ct),
			409, ct);
		await AssertRouteMatchesAsync(doc, "/v1/users", "post",
			() => modClient.PostAsJsonAsync("/v1/users", new { username = "oa_short", password = "123" }, ct),
			422, ct);
		await AssertRouteMatchesAsync(doc, "/v1/users", "post",
			() => anonClient.PostAsJsonAsync("/v1/users", new { username = "oa_anon", password = "password123" }, ct),
			401, ct);

		await AssertRouteMatchesAsync(doc, "/v1/users/{id}", "get",
			() => playerClient.GetAsync($"/v1/users/{player.Id}", ct), 200, ct);
		await AssertRouteMatchesAsync(doc, "/v1/users/{id}", "get",
			() => playerClient.GetAsync("/v1/users/999999", ct), 404, ct);
		await AssertRouteMatchesAsync(doc, "/v1/users/{id}", "get",
			() => anonClient.GetAsync($"/v1/users/{player.Id}", ct), 401, ct);

		// Rooms & Matches routes (successful GET /rooms/{id} and /matches/{id} are SSE, not JSON envelopes)
		await AssertRouteMatchesAsync(doc, "/v1/rooms", "post",
			() => tourneyClient.PostAsJsonAsync("/v1/rooms", new { name = "OpenAPI Tourney" }, ct), 201, ct);
		await AssertRouteMatchesAsync(doc, "/v1/rooms", "post",
			() => playerClient.PostAsJsonAsync("/v1/rooms", new { name = "Forbidden" }, ct), 403, ct);
		await AssertRouteMatchesAsync(doc, "/v1/rooms", "post",
			() => tourneyClient.PostAsJsonAsync("/v1/rooms", new { }, ct), 422, ct);
		await AssertRouteMatchesAsync(doc, "/v1/rooms", "post",
			() => anonClient.PostAsJsonAsync("/v1/rooms", new { name = "NoToken" }, ct), 401, ct);

		await AssertRouteMatchesAsync(doc, "/v1/rooms", "get",
			() => playerClient.GetAsync("/v1/rooms?offset=0&limit=10", ct), 200, ct, expectMeta: true);
		await AssertRouteMatchesAsync(doc, "/v1/rooms", "get",
			() => anonClient.GetAsync("/v1/rooms", ct), 401, ct);
		await AssertRouteMatchesAsync(doc, "/v1/rooms/{id}", "get",
			() => playerClient.GetAsync("/v1/rooms/999999", ct), 404, ct);

		await AssertRouteMatchesAsync(doc, "/v1/matches", "get",
			() => tourneyClient.GetAsync("/v1/matches?offset=0&limit=10", ct), 200, ct, expectMeta: true);
		await AssertRouteMatchesAsync(doc, "/v1/matches/{id}", "get",
			() => playerClient.GetAsync("/v1/matches/999999", ct), 404, ct);
		await AssertRouteMatchesAsync(doc, "/v1/matches/{id}", "get",
			() => anonClient.GetAsync("/v1/matches/999999", ct), 401, ct);

		// Other primary read routes: channels, beatmapsets, scores, version
		await AssertRouteMatchesAsync(doc, "/v1/channels", "get",
			() => playerClient.GetAsync("/v1/channels", ct), 200, ct);
		await AssertRouteMatchesAsync(doc, "/v1/channels", "get",
			() => anonClient.GetAsync("/v1/channels", ct), 401, ct);

		await AssertRouteMatchesAsync(doc, "/v1/beatmapsets", "get",
			() => playerClient.GetAsync("/v1/beatmapsets?offset=0&limit=10", ct), 200, ct, expectMeta: true);
		await AssertRouteMatchesAsync(doc, "/v1/beatmapsets", "get",
			() => anonClient.GetAsync("/v1/beatmapsets", ct), 401, ct);

		await AssertRouteMatchesAsync(doc, "/v1/scores", "get",
			() => playerClient.GetAsync("/v1/scores?offset=0&limit=10", ct), 200, ct, expectMeta: true);
		await AssertRouteMatchesAsync(doc, "/v1/scores", "get",
			() => anonClient.GetAsync("/v1/scores", ct), 401, ct);

		await AssertRouteMatchesAsync(doc, "/v1/version", "get",
			() => playerClient.GetAsync("/v1/version", ct), 200, ct);
		await AssertRouteMatchesAsync(doc, "/v1/version", "get",
			() => anonClient.GetAsync("/v1/version", ct), 401, ct);

		await AssertRouteMatchesAsync(doc, "/v1/auth/logout", "post",
			() => playerClient.PostAsync("/v1/auth/logout", null, ct), 200, ct);
	}

	private static async Task AssertRouteMatchesAsync(
		JsonElement document,
		string pathTemplate,
		string method,
		Func<Task<HttpResponseMessage>> call,
		int expectedStatus,
		CancellationToken ct,
		bool expectMeta = false)
	{
		using var assertions = new AssertionScope();
		var paths = document.GetProperty("paths");
		paths.TryGetProperty(pathTemplate, out var pathItem)
			.Should().BeTrue($"OpenAPI should declare {pathTemplate}");
		pathItem.TryGetProperty(method, out var operation)
			.Should().BeTrue($"OpenAPI should declare {method.ToUpperInvariant()} {pathTemplate}");

		var responses = operation.GetProperty("responses");
		var statusKey = expectedStatus.ToString();
		responses.TryGetProperty(statusKey, out var declaredResponse)
			.Should().BeTrue($"{method.ToUpperInvariant()} {pathTemplate} should declare status {statusKey} in OpenAPI");

		using var response = await call();
		((int)response.StatusCode).Should().Be(expectedStatus, $"{method.ToUpperInvariant()} {pathTemplate}");
		var body = await RestEnvelopeTests.ReadJsonAsync(response, ct);

		var schema = declaredResponse.GetProperty("content").GetProperty("application/json").GetProperty("schema");
		ResponseSchema.Errors(document, schema, body).Should().BeEmpty(
			$"{method.ToUpperInvariant()} {pathTemplate} {statusKey} must match its documented schema");

		if (expectedStatus < 400)
			body.GetProperty("meta").ValueKind.Should().Be(expectMeta ? JsonValueKind.Object : JsonValueKind.Null);
	}
}
