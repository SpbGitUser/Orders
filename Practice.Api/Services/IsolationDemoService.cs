using System.Data;
using Npgsql;

namespace Practice.Api.Services;

public sealed class IsolationDemoService
{
    private readonly string _connectionString;

    public IsolationDemoService(IConfiguration configuration)
    {
        var configuredConnectionString = configuration.GetConnectionString("PostgresProduction");
        if (string.IsNullOrWhiteSpace(configuredConnectionString))
        {
            throw new InvalidOperationException(
                "The connection string 'PostgresProduction' is missing from ConnectionStrings.");
        }

        var connectionStringBuilder = new NpgsqlConnectionStringBuilder(configuredConnectionString)
        {
            Pooling = false
        };
        _connectionString = connectionStringBuilder.ConnectionString;
    }

    public async Task<IsolationDemoResult> RunAsync(CancellationToken cancellationToken)
    {
        await using var readerConnection = new NpgsqlConnection(_connectionString);
        await using var writerConnection = new NpgsqlConnection(_connectionString);
        await readerConnection.OpenAsync(cancellationToken);
        await writerConnection.OpenAsync(cancellationToken);

        var readCommitted = await RunScenarioAsync(
            readerConnection,
            writerConnection,
            IsolationLevel.ReadCommitted,
            cancellationToken);
        var repeatableRead = await RunScenarioAsync(
            readerConnection,
            writerConnection,
            IsolationLevel.RepeatableRead,
            cancellationToken);

        return new IsolationDemoResult(readCommitted, repeatableRead);
    }

    private static async Task<IsolationObservation> RunScenarioAsync(
        NpgsqlConnection readerConnection,
        NpgsqlConnection writerConnection,
        IsolationLevel isolationLevel,
        CancellationToken cancellationToken)
    {
        var tableName = $"layer1_isolation_{Guid.NewGuid():N}";
        await using var readerTransaction = await readerConnection.BeginTransactionAsync(
            isolationLevel,
            cancellationToken);

        var visibleBeforeCommit = await IsTemporaryTableVisibleAsync(
            readerConnection,
            readerTransaction,
            tableName,
            cancellationToken);

        await using (var writerTransaction = await writerConnection.BeginTransactionAsync(
                         IsolationLevel.ReadCommitted,
                         cancellationToken))
        {
            await using var createCommand = new NpgsqlCommand(
                $"CREATE TEMP TABLE {tableName} (value integer) ON COMMIT PRESERVE ROWS",
                writerConnection,
                writerTransaction);
            await createCommand.ExecuteNonQueryAsync(cancellationToken);
            await writerTransaction.CommitAsync(cancellationToken);
        }

        // The reader inspects the pg_catalog.pg_class metadata row. Pooling=false ensures
        // disposing the writer connection ends its physical session and drops the temp table.
        var visibleAfterCommit = await IsTemporaryTableVisibleAsync(
            readerConnection,
            readerTransaction,
            tableName,
            cancellationToken);

        await readerTransaction.CommitAsync(cancellationToken);
        return new IsolationObservation(visibleBeforeCommit, visibleAfterCommit);
    }

    private static async Task<bool> IsTemporaryTableVisibleAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        string tableName,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            "SELECT EXISTS (SELECT 1 FROM pg_catalog.pg_class WHERE relname = @tableName AND relpersistence = 't')",
            connection,
            transaction);
        command.Parameters.AddWithValue("tableName", tableName);
        var result = await command.ExecuteScalarAsync(cancellationToken);
        return result is true;
    }
}

public sealed record IsolationDemoResult(
    IsolationObservation ReadCommitted,
    IsolationObservation RepeatableRead);

public sealed record IsolationObservation(
    bool VisibleBeforeCommit,
    bool VisibleAfterCommit);
