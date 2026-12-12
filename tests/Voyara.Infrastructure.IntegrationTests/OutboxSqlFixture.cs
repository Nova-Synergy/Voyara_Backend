using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Voyara.Infrastructure.Persistence;
using Xunit;

namespace Voyara.Infrastructure.IntegrationTests;

/// <summary>
/// Creates a throwaway SQL Server database, applies all EF migrations to it, and drops it
/// afterwards. Set <c>VOYARA_TEST_SQL_CONNECTION</c> to a connection string for a server
/// the test runner may create databases on (its Database part is replaced). Local runs
/// skip when no server is configured; CI can set <c>VOYARA_TEST_SQL_REQUIRED=true</c> to
/// make missing or unreachable SQL Server fail the suite instead of skipping it.
/// </summary>
public sealed class OutboxSqlFixture : IAsyncLifetime
{
    public const string ConnectionEnvironmentVariable = "VOYARA_TEST_SQL_CONNECTION";
    public const string RequiredEnvironmentVariable = "VOYARA_TEST_SQL_REQUIRED";

    private readonly string _databaseName =
        "VoyaraOutboxTests_" + Guid.NewGuid().ToString("N")[..24];

    private string? _masterConnectionString;
    private bool _databaseCreated;

    /// <summary>Connection string for the throwaway test database; empty when unavailable.</summary>
    public string ConnectionString { get; private set; } = string.Empty;

    public bool Available { get; private set; }

    public string UnavailableReason { get; private set; } =
        $"Set {ConnectionEnvironmentVariable} to a SQL Server connection string to run the outbox concurrency suite.";

    /// <inheritdoc />
    public async ValueTask InitializeAsync()
    {
        var baseConnectionString = Environment.GetEnvironmentVariable(ConnectionEnvironmentVariable);
        if (string.IsNullOrWhiteSpace(baseConnectionString))
        {
            if (IsSqlServerRequired())
            {
                throw new InvalidOperationException(
                    $"{RequiredEnvironmentVariable}=true requires {ConnectionEnvironmentVariable} to be configured.");
            }

            return;
        }

        _masterConnectionString = new SqlConnectionStringBuilder(baseConnectionString)
        {
            ConnectTimeout = 10,
            InitialCatalog = "master",
            ApplicationName = "VoyaraOutboxTestsFixture"
        }.ConnectionString;

        ConnectionString = new SqlConnectionStringBuilder(baseConnectionString)
        {
            ConnectTimeout = 10,
            InitialCatalog = _databaseName,
            ApplicationName = "VoyaraOutboxTests"
        }.ConnectionString;

        await using (var connection = new SqlConnection(_masterConnectionString))
        {
            try
            {
                await connection.OpenAsync();
            }
            catch (SqlException exception) when (exception.Number is -2 or 2 or 40 or 53 or 64 or 233 or 10054 or 10060 or 10061)
            {
                UnavailableReason = $"SQL Server test database could not be reached ({exception.GetType().Name}: {exception.Message}).";
                if (IsSqlServerRequired())
                {
                    throw new InvalidOperationException(UnavailableReason, exception);
                }

                return;
            }

            await using var command = new SqlCommand(
                $"CREATE DATABASE [{_databaseName}]", connection);
            await command.ExecuteNonQueryAsync();
        }

        _databaseCreated = true;

        var options = new DbContextOptionsBuilder<VoyaraDbContext>()
            .UseSqlServer(ConnectionString, sql => sql.UseNetTopologySuite())
            .Options;

        await using var context = new VoyaraDbContext(options);
        await context.Database.MigrateAsync();

        Available = true;
        UnavailableReason = string.Empty;
    }

    private static bool IsSqlServerRequired()
        => bool.TryParse(Environment.GetEnvironmentVariable(RequiredEnvironmentVariable), out var required)
           && required;

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        if (!_databaseCreated || _masterConnectionString is null)
        {
            return;
        }

        try
        {
            SqlConnection.ClearAllPools();

            await using var connection = new SqlConnection(_masterConnectionString);
            await connection.OpenAsync();

            await using (var command = new SqlCommand(
                             $"ALTER DATABASE [{_databaseName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE",
                             connection))
            {
                await command.ExecuteNonQueryAsync();
            }

            await using (var command = new SqlCommand(
                             $"DROP DATABASE IF EXISTS [{_databaseName}]", connection))
            {
                await command.ExecuteNonQueryAsync();
            }
        }
        catch
        {
            // Best-effort cleanup: a leftover VoyaraOutboxTests_* database is harmless and
            // must not mask the test results.
        }
    }
}

/// <summary>Serializes the outbox SQL Server tests onto one shared throwaway database.</summary>
[CollectionDefinition("OutboxSqlServer")]
public sealed class OutboxSqlCollection : ICollectionFixture<OutboxSqlFixture>
{
}
