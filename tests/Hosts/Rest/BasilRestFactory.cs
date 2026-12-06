using Basil.Application.Sessions.Messages;
using Basil.Application.Sessions.Registry;
using Basil.Domain.Users;
using Basil.Host.Rest;
using Basil.Infrastructure.Beatmaps;
using Basil.Infrastructure.Servers;
using Basil.Infrastructure.Shared;
using Basil.Infrastructure.Shared.Storage;
using Basil.Tests.Support;
using Mediator;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Time.Testing;

namespace Basil.Host.Rest.Tests;

/// <summary>
///     Hosts Basil's REST pipeline and application services via <see cref="WebApplicationFactory{TEntryPoint}" />
///     against an isolated <see cref="TestDatabase" /> and a <see cref="FakeTimeProvider" />.
/// </summary>
public sealed class BasilRestFactory(TestDatabase database) : WebApplicationFactory<ServerOptions>
{
	private static readonly Lock PathsGate = new();

	/// <summary>The clock used by the host's sessions and response timestamps.</summary>
	public FakeTimeProvider Clock { get; } = new(new DateTimeOffset(2026, 12, 5, 0, 0, 0, TimeSpan.Zero));

	// Host the real REST pipeline and composition without running the interactive CLI or Program's file migration.
	/// <inheritdoc />
	protected override IHostBuilder CreateHostBuilder()
	{
		return Microsoft.Extensions.Hosting.Host.CreateDefaultBuilder()
			.ConfigureWebHostDefaults(web => web
				.ConfigureServices((context, services) =>
				{
					services.AddRouting();
					services.AddHttpClient();
					services.AddBasil();
					services.AddRestApi(context.Configuration);
					services.Configure<ServerOptions>(context.Configuration.GetSection("Basil:Server"));
					services.AddSharedInfrastructureOptions(context.Configuration);
					services.AddBeatmapsInfrastructureOptions(context.Configuration);
					services.AddServersInfrastructureOptions(context.Configuration);
				})
				.Configure(app => app.UseRest()));
	}

	/// <inheritdoc />
	protected override void ConfigureWebHost(IWebHostBuilder builder)
	{
		builder.ConfigureAppConfiguration((_, config) =>
		{
			config.AddInMemoryCollection(new Dictionary<string, string?>
			{
				["ConnectionStrings:Write"] = database.ConnectionString,
				["ConnectionStrings:Read"] = null,
				["Basil:Updates:CheckOnStartup"] = "false",
				["Logging:File:Enabled"] = "false",
				["Basil:Server:Irc:Port"] = "0"
			});
		});

		builder.ConfigureServices(services =>
		{
			services.RemoveAll<TimeProvider>();
			services.AddSingleton<TimeProvider>(Clock);
			services.RemoveAll<DataPaths>();
			services.AddSingleton(CreateDataPaths());
		});
	}

	private DataPaths CreateDataPaths()
	{
		// DataPaths snapshots AppContext.BaseDirectory. Override it only during construction, before the host starts.
		// The override is process-wide: only tests of the non-parallel "postgres" collection may build this factory.
		// Runtime contract: dotnet/runtime, System.Private.CoreLib/src/System/AppContext.cs, BaseDirectory.
		lock (PathsGate)
		{
			const string key = "APP_CONTEXT_BASE_DIRECTORY";
			var previous = AppContext.GetData(key);
			try
			{
				AppContext.SetData(key, database.DataDirectory);
				return new DataPaths();
			}
			finally
			{
				AppContext.SetData(key, previous);
			}
		}
	}

	public HttpClient CreateApiClient(string? bearerToken = null)
	{
		var client = CreateClient(new WebApplicationFactoryClientOptions
		{
			BaseAddress = new Uri("http://api.basil.local")
		});
		if (!string.IsNullOrWhiteSpace(bearerToken))
			client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", bearerToken);
		return client;
	}

	public async Task<UserRecord> CreateUserAsync(string username, string password,
		UserPrivileges privileges = UserPrivileges.Player | UserPrivileges.Supporter,
		CancellationToken ct = default)
	{
		using var scope = Services.CreateScope();
		var botSessions = scope.ServiceProvider.GetRequiredService<BotSessions>();
		var sender = scope.ServiceProvider.GetRequiredService<ISender>();
		var op = await botSessions.OperateAsync(ct);
		var (user, result) = await sender.Send(
			new CreateAccount(op, new UserData { Name = username }, password, privileges), ct);
		if (result != UserActionResult.Ok || user is null)
			throw new InvalidOperationException($"Failed to seed user '{username}': {result}");
		return user;
	}
}