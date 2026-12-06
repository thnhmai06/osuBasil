using Basil.Tests.Support;

namespace Basil.Host.Rest.Tests;

/// <summary>One PostgreSQL server shared by the tests of this project; each test still gets a database of its own.</summary>
public sealed class PostgresServer : IAsyncLifetime
{
	public PostgresFixture Postgres { get; } = new();

	public ValueTask InitializeAsync()
	{
		return new ValueTask(Postgres.StartAsync());
	}

	public ValueTask DisposeAsync()
	{
		return Postgres.DisposeAsync();
	}
}

[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class PostgresCollection : ICollectionFixture<PostgresServer>
{
	public const string Name = "postgres";
}