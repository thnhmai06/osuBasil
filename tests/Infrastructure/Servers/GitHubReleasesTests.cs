using System.Net;
using System.Text.Json;
using Basil.Application.Servers.Ports;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using WireMock.Server;

namespace Basil.Infrastructure.Servers.Tests;

public sealed class GitHubReleasesTests
{
	private const string DefaultSource = "https://github.com/thnhmai06/osuBasil";

	[Fact]
	[Trait("Technique", "EP")]
	[Trait("Story", "I5")]
	[Trait("Source", "IReleases.cs")]
	public async Task GH_01_LatestAsync_ReturnsTagNameAndSendsGitHubHeaders()
	{
		var ct = TestContext.Current.CancellationToken;
		using var server = WireMockServer.Start();
		server
			.Given(Request.Create()
				.WithPath("/repos/thnhmai06/osuBasil/releases/latest")
				.UsingGet()
				.WithHeader("User-Agent", "Basil-update-check")
				.WithHeader("Accept", "application/vnd.github+json"))
			.RespondWith(Response.Create()
				.WithStatusCode(200)
				.WithHeader("Content-Type", "application/json")
				.WithBody("""{"tag_name":"v1.2.3"}"""));

		await using var provider = BuildServices(new Uri(server.Url!), DefaultSource);
		var releases = provider.GetRequiredService<IReleases>();

		var tag = await releases.LatestAsync(ct);

		tag.Should().Be("v1.2.3");
	}

	[Fact]
	[Trait("Technique", "BVA")]
	[Trait("Story", "I5")]
	[Trait("Source", "UpdateOptions.cs")]
	public async Task GH_02_LatestAsync_TrimsTrailingSlashFromConfiguredSource()
	{
		var ct = TestContext.Current.CancellationToken;
		using var server = WireMockServer.Start();
		server
			.Given(Request.Create()
				.WithPath("/repos/octocat/hello-world/releases/latest")
				.UsingGet())
			.RespondWith(Response.Create()
				.WithStatusCode(200)
				.WithHeader("Content-Type", "application/json")
				.WithBody("""{"tag_name":"v2.0.0"}"""));

		await using var provider = BuildServices(new Uri(server.Url!), "https://github.com/octocat/hello-world/");
		var releases = provider.GetRequiredService<IReleases>();

		var tag = await releases.LatestAsync(ct);

		tag.Should().Be("v2.0.0");
	}

	[Fact]
	[Trait("Technique", "BVA")]
	[Trait("Story", "I5")]
	[Trait("Source", "GitHubReleases.cs")]
	public async Task GH_03_LatestAsync_ReturnsEmptyStringWhenTagNameIsNull()
	{
		var ct = TestContext.Current.CancellationToken;
		using var server = WireMockServer.Start();
		server
			.Given(Request.Create()
				.WithPath("/repos/thnhmai06/osuBasil/releases/latest")
				.UsingGet())
			.RespondWith(Response.Create()
				.WithStatusCode(200)
				.WithHeader("Content-Type", "application/json")
				.WithBody("""{"tag_name":null}"""));

		await using var provider = BuildServices(new Uri(server.Url!), DefaultSource);
		var releases = provider.GetRequiredService<IReleases>();

		var tag = await releases.LatestAsync(ct);

		tag.Should().BeEmpty();
	}

	[Theory]
	[InlineData(HttpStatusCode.Forbidden)]
	[InlineData(HttpStatusCode.NotFound)]
	[InlineData(HttpStatusCode.InternalServerError)]
	[Trait("Technique", "EP")]
	[Trait("Story", "I5")]
	[Trait("Source", "IReleases.cs")]
	public async Task GH_04_LatestAsync_ThrowsHttpRequestExceptionOnNonSuccessStatus(HttpStatusCode statusCode)
	{
		var ct = TestContext.Current.CancellationToken;
		using var server = WireMockServer.Start();
		server
			.Given(Request.Create()
				.WithPath("/repos/thnhmai06/osuBasil/releases/latest")
				.UsingGet())
			.RespondWith(Response.Create()
				.WithStatusCode((int)statusCode));

		await using var provider = BuildServices(new Uri(server.Url!), DefaultSource);
		var releases = provider.GetRequiredService<IReleases>();

		var act = async () => await releases.LatestAsync(ct);

		var thrown = await act.Should().ThrowExactlyAsync<HttpRequestException>();
		thrown.Which.StatusCode.Should().Be(statusCode);
	}

	[Fact]
	[Trait("Technique", "EP")]
	[Trait("Story", "I5")]
	[Trait("Source", "GitHubReleases.cs")]
	public async Task GH_05_LatestAsync_ThrowsJsonExceptionOnMalformedBody()
	{
		var ct = TestContext.Current.CancellationToken;
		using var server = WireMockServer.Start();
		server
			.Given(Request.Create()
				.WithPath("/repos/thnhmai06/osuBasil/releases/latest")
				.UsingGet())
			.RespondWith(Response.Create()
				.WithStatusCode(200)
				.WithBody("<html>not json</html>"));

		await using var provider = BuildServices(new Uri(server.Url!), DefaultSource);
		var releases = provider.GetRequiredService<IReleases>();

		var act = async () => await releases.LatestAsync(ct);

		await act.Should().ThrowAsync<JsonException>();
	}

	[Fact]
	[Trait("Technique", "EP")]
	[Trait("Story", "I5")]
	[Trait("Source", "GitHubReleases.cs")]
	public async Task GH_06_LatestAsync_ThrowsKeyNotFoundExceptionWhenTagNameMissing()
	{
		var ct = TestContext.Current.CancellationToken;
		using var server = WireMockServer.Start();
		server
			.Given(Request.Create()
				.WithPath("/repos/thnhmai06/osuBasil/releases/latest")
				.UsingGet())
			.RespondWith(Response.Create()
				.WithStatusCode(200)
				.WithHeader("Content-Type", "application/json")
				.WithBody("""{"name":"Release 1.0"}"""));

		await using var provider = BuildServices(new Uri(server.Url!), DefaultSource);
		var releases = provider.GetRequiredService<IReleases>();

		var act = async () => await releases.LatestAsync(ct);

		await act.Should().ThrowExactlyAsync<KeyNotFoundException>();
	}

	[Fact]
	[Trait("Technique", "ST")]
	[Trait("Story", "I5")]
	[Trait("Source", "IReleases.cs")]
	public async Task GH_07_LatestAsync_HonorsCallerCancellation()
	{
		var ct = TestContext.Current.CancellationToken;
		using var server = WireMockServer.Start();
		server
			.Given(Request.Create()
				.WithPath("/repos/thnhmai06/osuBasil/releases/latest")
				.UsingGet())
			.RespondWith(Response.Create()
				.WithStatusCode(200)
				.WithDelay(TimeSpan.FromSeconds(5))
				.WithHeader("Content-Type", "application/json")
				.WithBody("""{"tag_name":"v1.2.3"}"""));

		await using var provider = BuildServices(new Uri(server.Url!), DefaultSource);
		var releases = provider.GetRequiredService<IReleases>();
		using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
		cts.CancelAfter(TimeSpan.FromMilliseconds(50));

		var act = async () => await releases.LatestAsync(cts.Token);

		await act.Should().ThrowAsync<OperationCanceledException>();
	}

	[Fact]
	[Trait("Technique", "EP")]
	[Trait("Story", "I5")]
	[Trait("Source", "IReleases.cs")]
	public async Task GH_08_LatestAsync_ThrowsHttpRequestExceptionWhenFeedIsUnreachable()
	{
		var ct = TestContext.Current.CancellationToken;
		// Port 1 (tcpmux) is reserved and never listens, so the connection is always refused.
		await using var provider = BuildServices(new Uri("http://127.0.0.1:1"), DefaultSource);
		var releases = provider.GetRequiredService<IReleases>();

		var act = async () => await releases.LatestAsync(ct);

		await act.Should().ThrowExactlyAsync<HttpRequestException>();
	}

	private static ServiceProvider BuildServices(Uri serverBaseUrl, string source)
	{
		var services = new ServiceCollection();
		services.Configure<UpdateOptions>(options => options.Source = source);
		services.AddHttpClient(Options.DefaultName)
			.ConfigurePrimaryHttpMessageHandler(() => new GitHubRedirectHandler(serverBaseUrl));
		services.AddServersInfrastructure();
		return services.BuildServiceProvider();
	}

	private sealed class GitHubRedirectHandler(Uri targetBase) : DelegatingHandler(new HttpClientHandler())
	{
		protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
			CancellationToken cancellationToken)
		{
			var original = request.RequestUri
				?? throw new InvalidOperationException("Request URI is missing.");
			if (!string.Equals(original.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)
				|| !string.Equals(original.Host, "api.github.com", StringComparison.OrdinalIgnoreCase))
				throw new InvalidOperationException($"Unexpected outbound host: {original}");

			request.RequestUri = new Uri(targetBase, original.PathAndQuery);
			return base.SendAsync(request, cancellationToken);
		}
	}
}
