using System.Net;
using Basil.Application.Sessions.Messages;
using Basil.Application.Sessions.Registry;
using Basil.Host.Cli.Commands;
using Basil.Domain.Users;
using Basil.Host.Irc.Clients;
using Basil.Infrastructure.Shared.Storage;
using Basil.Lifetime;
using Basil.Tests.Shared.Clients;
using Basil.Tests.Shared.Clients.Irc;
using Basil.Tests.Shared.Clients.OsuWeb;
using Basil.Tests.Shared.Clients.Rest;
using Basil.Tests.Shared.Clients.Stable;
using Mediator;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;

namespace Basil.Tests.Support;

/// <summary>
/// Real Basil server running inside the test process on random ports with a deterministic clock,
/// an isolated PostgreSQL database, and a simulated TLS/proxy edge in front.
/// </summary>
public sealed class BasilHost : IAsyncDisposable
{
	private const string DiagnosticsSamplerFullName = "Basil.Infrastructure.Diagnostics.Workers.DiagnosticsSampler";
	private static readonly Lock PathsGate = new();

	private readonly IHost _app;
	private readonly TestDatabase _database;
	private readonly SimulatedEdgeFront _front;

	private BasilHost(IHost app, TestDatabase database, SimulatedEdgeFront front, FakeTimeProvider clock, string domain)
	{
		_app = app;
		_database = database;
		_front = front;
		Clock = clock;
		Endpoint = new Endpoint(front.LoopbackAddress, front.HttpPort, domain);
	}

	/// <summary>
	/// Deterministic UTC clock used by the running server.
	/// </summary>
	public FakeTimeProvider Clock { get; }

	/// <summary>
	/// Public HTTPS endpoint of the simulated edge for addressing host subdomains.
	/// </summary>
	public Endpoint Endpoint { get; }

	/// <summary>
	/// Public IRC-over-TLS port of the simulated edge.
	/// </summary>
	public int IrcPort => _front.IrcPort;

	/// <summary>
	/// Isolated temporary data directory allocated for this test instance.
	/// </summary>
	public string DataDirectory => _database.DataDirectory;

	/// <summary>
	/// Provisions an isolated database, starts the Basil host on random ports, and attaches the simulated edge.
	/// </summary>
	public static async Task<BasilHost> StartAsync(PostgresFixture postgres, CancellationToken ct = default,
		string domain = "basil.local")
	{
		var database = await postgres.CreateDatabaseAsync(ct);
		IHost? app = null;
		SimulatedEdgeFront? front = null;
		try
		{
			var clock = new FakeTimeProvider(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));
			app = HostApplication.Create(
				[
					"--urls=http://127.0.0.1:0",
					"--Kestrel:Endpoints:Http:Url=http://127.0.0.1:0",
					$"--ConnectionStrings:Write={database.ConnectionString}",
					$"--Basil:Server:Domain={domain}",
					"--Basil:Server:TrustedProxies:0=127.0.0.1",
					"--Basil:Server:TrustedProxies:1=::1",
					"--Basil:Server:Irc:Port=0"
				],
				builder =>
				{
					builder.Services.AddSingleton(new ShutdownTimings
					{
						StopAccepting = TimeSpan.FromMilliseconds(50),
						OsuPollWindow = TimeSpan.Zero,
						AnnounceOsu = TimeSpan.FromMilliseconds(50),
						AnnouncePush = TimeSpan.FromMilliseconds(50),
						CloseRooms = TimeSpan.FromMilliseconds(50),
						DrainEvents = TimeSpan.FromMilliseconds(50),
						FlushLogs = TimeSpan.FromMilliseconds(50)
					});
					builder.Services.Configure<HostOptions>(options => options.ShutdownTimeout = TimeSpan.FromSeconds(2));

					builder.Services.Replace(ServiceDescriptor.Singleton<TimeProvider>(clock));
					builder.Services.Replace(ServiceDescriptor.Singleton(CreateDataPaths(database.DataDirectory)));
					var removed = 0;
					for (var i = builder.Services.Count - 1; i >= 0; i--)
					{
						var descriptor = builder.Services[i];
						if (descriptor.ServiceType == typeof(IHostedService)
							&& descriptor.ImplementationType?.FullName == DiagnosticsSamplerFullName)
						{
							builder.Services.RemoveAt(i);
							removed++;
						}
					}

					if (removed == 0)
						throw new InvalidOperationException($"Expected {DiagnosticsSamplerFullName} to be registered.");

					builder.Logging.ClearProviders();
				});
			await app.StartAsync(ct);

			var addresses = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses;
			var httpPort = new Uri(addresses.First()).Port;
			var ircPort = app.Services.GetRequiredService<IrcState>().Port;
			front = new SimulatedEdgeFront(httpPort, ircPort, domain);
			return new BasilHost(app, database, front, clock, domain);
		}
		catch
		{
			if (front is not null)
				await front.DisposeAsync();
			await DisposeHostAsync(app);
			await database.DisposeAsync();
			throw;
		}
	}

	/// <summary>
	/// Registers a new account through the public <c>osu.</c> registration endpoint.
	/// </summary>
	public async Task RegisterAsync(HttpClient http, StableIdentity identity, CancellationToken ct = default)
	{
		using var register = Endpoint.Request(HttpMethod.Post, "osu", "/users");
		register.Content = new FormUrlEncodedContent(
		[
			new KeyValuePair<string, string>("user[username]", identity.Name),
			new KeyValuePair<string, string>("user[password]", identity.Password),
			new KeyValuePair<string, string>("check", "0")
		]);
		using var registered = await http.SendAsync(register, ct);
		if (registered.StatusCode != HttpStatusCode.OK)
			throw new InvalidOperationException(
				$"Failed to register account '{identity.Name}': HTTP {(int)registered.StatusCode}.");
	}

	/// <summary>
	/// Creates an account with the given privileges the way the console does (<c>user create --privileges</c>).
	/// Registration only grants Player and Supporter, and the console is the only actor that can give the first staff
	/// privileges, so tests that need a Moderator, Developer, Tournament or Owner account start here.
	/// </summary>
	/// <returns>The id of the new account.</returns>
	public async Task<int> CreateAccountAsync(StableIdentity identity, UserPrivileges privileges,
		CancellationToken ct = default)
	{
		await using var scope = _app.Services.CreateAsyncScope();
		var console = await scope.ServiceProvider.GetRequiredService<BotSessions>().OperateAsync(ct);
		var (record, result) = await scope.ServiceProvider.GetRequiredService<ISender>().Send(
			new CreateAccount(console, new UserData { Name = identity.Name }, identity.Password, privileges), ct);
		if (result != UserActionResult.Ok || record is null)
			throw new InvalidOperationException($"Failed to create account '{identity.Name}': {result}.");

		return record.Id;
	}

	/// <summary>
	/// Runs a console command (such as <c>users create --username alice</c>) as the operator at the console would.
	/// </summary>
	/// <returns>The exit code and everything the command printed.</returns>
	public async Task<(int ExitCode, string Output)> RunConsoleAsync(string[] args, CancellationToken ct = default)
	{
		var output = new CollectedOutput();
		var exitCode = await _app.Services.GetRequiredService<CommandRunner>().RunAsync(args, output, true, null, ct);
		return (exitCode, output.Text);
	}

	/// <summary>
	/// Creates an HTTP client configured to trust and connect to the simulated HTTPS edge.
	/// </summary>
	public HttpClient CreateHttpClient(TimeSpan? timeout = null)
		=> Endpoint.CreateHttpClient(timeout ?? TimeSpan.FromSeconds(10));

	/// <summary>
	/// Creates an osu! stable protocol client for <paramref name="identity"/>.
	/// </summary>
	public StableClient CreateStableClient(HttpClient http, StableIdentity identity)
		=> new(Endpoint, http, identity);

	/// <summary>
	/// Creates an osu! web endpoint client for <paramref name="identity"/>.
	/// </summary>
	public OsuWebClient CreateOsuWebClient(HttpClient http, StableIdentity identity)
		=> new(Endpoint, http, identity);

	/// <summary>
	/// Creates an IRC client configured to connect to the simulated IRC TLS edge.
	/// </summary>
	public IrcClient CreateIrcClient(string name, string password)
		=> new(Endpoint, IrcPort, name, password);

	/// <summary>
	/// Creates a REST and SSE client targeting the <c>api.</c> host through the simulated edge.
	/// </summary>
	public RestClient CreateRestClient(HttpClient http)
		=> new(Endpoint, http);

	/// <summary>
	/// Stops the edge and server, then drops the isolated database and temporary directory.
	/// </summary>
	public async ValueTask DisposeAsync()
	{
		try
		{
			await _front.DisposeAsync();
		}
		finally
		{
			try
			{
				await _app.StopAsync();
			}
			finally
			{
				try
				{
					await DisposeHostAsync(_app);
				}
				finally
				{
					await _database.DisposeAsync();
				}
			}
		}
	}

	private static async ValueTask DisposeHostAsync(IHost? host)
	{
		if (host is IAsyncDisposable asyncDisposable)
			await asyncDisposable.DisposeAsync();
		else
			host?.Dispose();
	}

	private static DataPaths CreateDataPaths(string dataDirectory)
	{
		lock (PathsGate)
		{
			const string key = "APP_CONTEXT_BASE_DIRECTORY";
			var previous = AppContext.GetData(key);
			try
			{
				AppContext.SetData(key, dataDirectory);
				return new DataPaths();
			}
			finally
			{
				AppContext.SetData(key, previous);
			}
		}
	}
}
