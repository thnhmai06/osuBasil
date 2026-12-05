using Npgsql;
using Testcontainers.PostgreSql;

namespace Basil.Tests.Support;

/// <summary>
///     A PostgreSQL server for tests: a container, or the server named by <c>BASIL_TEST_POSTGRES</c>.
///     It hands out one empty database per test.
/// </summary>
public sealed class PostgresFixture : IAsyncDisposable
{
	/// <summary>The environment variable naming an existing server by its Npgsql connection string.</summary>
	public const string EnvironmentVariable = "BASIL_TEST_POSTGRES";

	private const string Image = "postgres:17-alpine";

	private string? _adminConnectionString;
	private PostgreSqlContainer? _container;

	public async ValueTask DisposeAsync()
	{
		if (_container is not null) await _container.DisposeAsync();
	}

	/// <summary>Whether the server comes from <see cref="EnvironmentVariable" /> instead of a container.</summary>
	public bool UsesExistingServer { get; private set; }

	/// <summary>Starts the container, or connects to the server named by <see cref="EnvironmentVariable" />.</summary>
	public async Task StartAsync(CancellationToken ct = default)
	{
		var existing = Environment.GetEnvironmentVariable(EnvironmentVariable);
		if (!string.IsNullOrWhiteSpace(existing))
		{
			UsesExistingServer = true;
			_adminConnectionString = existing;
			return;
		}

		_container = new PostgreSqlBuilder(Image).Build();
		await _container.StartAsync(ct);
		_adminConnectionString = _container.GetConnectionString();
	}

	/// <summary>Creates an empty database of its own and a temporary data directory beside it.</summary>
	public async Task<TestDatabase> CreateDatabaseAsync(CancellationToken ct = default)
	{
		if (_adminConnectionString is null)
			throw new InvalidOperationException("Start the fixture before creating a database.");

		var name = $"basil_test_{Guid.NewGuid():N}";
		await using (var connection = await OpenAdminAsync(ct))
		{
			await using var command = connection.CreateCommand();
			command.CommandText = $"CREATE DATABASE \"{name}\"";
			await command.ExecuteNonQueryAsync(ct);
		}

		var builder = new NpgsqlConnectionStringBuilder(_adminConnectionString) { Database = name };
		var dataDirectory = Path.Combine(Path.GetTempPath(), "basil-tests", name);
		Directory.CreateDirectory(dataDirectory);
		return new TestDatabase(name, builder.ConnectionString, dataDirectory, DropAsync);
	}

	private async Task DropAsync(string name)
	{
		await using var connection = await OpenAdminAsync(CancellationToken.None);
		await using var command = connection.CreateCommand();
		command.CommandText = $"DROP DATABASE IF EXISTS \"{name}\" WITH (FORCE)";
		await command.ExecuteNonQueryAsync();
	}

	private async Task<NpgsqlConnection> OpenAdminAsync(CancellationToken ct)
	{
		var builder = new NpgsqlConnectionStringBuilder(_adminConnectionString) { Pooling = false };
		var connection = new NpgsqlConnection(builder.ConnectionString);
		await connection.OpenAsync(ct);
		return connection;
	}
}

/// <summary>One test's own database and data directory; disposing it removes both.</summary>
public sealed class TestDatabase(string name, string connectionString, string dataDirectory, Func<string, Task> drop)
	: IAsyncDisposable
{
	/// <summary>The database name.</summary>
	public string Name { get; } = name;

	/// <summary>The Npgsql connection string of this database.</summary>
	public string ConnectionString { get; } = connectionString;

	/// <summary>A temporary directory that stands in for <c>Data/</c>; never a developer's real one.</summary>
	public string DataDirectory { get; } = dataDirectory;

	public async ValueTask DisposeAsync()
	{
		await drop(Name);
		if (Directory.Exists(DataDirectory)) Directory.Delete(DataDirectory, true);
	}
}
