using Basil.Infrastructure.Shared.Persistence;
using Basil.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Basil.Infrastructure.Persistence.Tests;

/// <summary>A database of its own, migrated like the real server, with the storage services of every module.</summary>
public sealed class MigratedDatabase : IAsyncDisposable
{
	private readonly TestDatabase _database;

	private MigratedDatabase(TestDatabase database, ServiceProvider services)
	{
		_database = database;
		Services = services;
	}

	public ServiceProvider Services { get; }

	public static async Task<MigratedDatabase> CreateAsync(PostgresServer server, CancellationToken ct)
	{
		var database = await server.Postgres.CreateDatabaseAsync(ct);
		var collection = new ServiceCollection();
		collection.AddSingleton(Options.Create(new DatabaseOptions { WriteConnectionString = database.ConnectionString }));
		collection.AddBasilStorage();
		var services = collection.BuildServiceProvider();
		await services.GetRequiredService<DatabaseMigrator>().MigrateAsync(ct);
		return new MigratedDatabase(database, services);
	}

	public async ValueTask DisposeAsync()
	{
		await Services.DisposeAsync();
		await _database.DisposeAsync();
	}
}
