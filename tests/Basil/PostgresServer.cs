using Basil.Tests.Support;

namespace Basil.Tests;

/// <summary>
/// Starts one PostgreSQL container for every test class in <see cref="BasilCollection"/>.
/// </summary>
public sealed class PostgresServer : IAsyncLifetime
{
	/// <summary>
	/// PostgreSQL fixture from which each test provisions its own isolated database.
	/// </summary>
	public PostgresFixture Postgres { get; } = new();

	/// <inheritdoc />
	public ValueTask InitializeAsync() => new(Postgres.StartAsync());

	/// <inheritdoc />
	public ValueTask DisposeAsync() => Postgres.DisposeAsync();
}

/// <summary>
/// Shares one <see cref="PostgresServer"/> across the test classes in this collection.
/// </summary>
[CollectionDefinition(Name)]
public sealed class BasilCollection : ICollectionFixture<PostgresServer>
{
	/// <summary>
	/// Collection name referenced by <c>[Collection]</c>.
	/// </summary>
	public const string Name = "Basil";
}
