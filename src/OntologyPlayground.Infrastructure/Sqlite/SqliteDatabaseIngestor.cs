using System.Text;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Options;
using OntologyPlayground.Application.Ingest;
using OntologyPlayground.Application.Ports;

namespace OntologyPlayground.Infrastructure.Sqlite;

/// <summary>
/// Validates a SQLite file: size limit, file header, read-only immutable open, <c>PRAGMA integrity_check</c>
/// and table limit. Rejection messages are safe to show to users.
/// </summary>
internal sealed class SqliteDatabaseIngestor(IOptions<IngestOptions> options) : IDatabaseIngestor
{
    private const string IntegrityOk = "ok";
    private static readonly byte[] SqliteHeader = Encoding.ASCII.GetBytes("SQLite format 3\0");

    public async Task<IngestedDatabase> IngestAsync(string databasePath, CancellationToken cancellationToken)
    {
        var limits = options.Value;
        var file = new FileInfo(databasePath);
        if (!file.Exists)
        {
            throw new DatabaseRejectedException("The database file was not found.");
        }

        if (file.Length > limits.MaxFileBytes)
        {
            throw new DatabaseRejectedException($"The database is larger than the {limits.MaxFileBytes / IngestOptions.BytesPerMegabyte} MB limit.");
        }

        if (!await HasSqliteHeaderAsync(file, cancellationToken))
        {
            throw new DatabaseRejectedException("The file is not a SQLite database.");
        }

        try
        {
            await using var connection = await SqliteDatabase.OpenReadOnlyAsync(file.FullName, cancellationToken);
            await EnsureIntegrityAsync(connection, cancellationToken);
            var tableCount = await CountTablesAsync(connection, cancellationToken);
            if (tableCount > limits.MaxTables)
            {
                throw new DatabaseRejectedException($"The database has {tableCount} tables; the limit is {limits.MaxTables}.");
            }

            return new IngestedDatabase(file.FullName, file.Length, tableCount);
        }
        catch (SqliteException exception)
        {
            throw new DatabaseRejectedException("The database could not be read.", exception);
        }
    }

    private static async Task<bool> HasSqliteHeaderAsync(FileInfo file, CancellationToken cancellationToken)
    {
        var buffer = new byte[SqliteHeader.Length];
        await using var stream = file.OpenRead();
        var read = await stream.ReadAtLeastAsync(buffer, buffer.Length, throwOnEndOfStream: false, cancellationToken);
        return read == buffer.Length && buffer.AsSpan().SequenceEqual(SqliteHeader);
    }

    private static async Task EnsureIntegrityAsync(SqliteConnection connection, CancellationToken cancellationToken)
    {
        await using var command = SqliteDatabase.CreateCommand(connection, "PRAGMA integrity_check;");
        var result = await command.ExecuteScalarAsync(cancellationToken) as string;
        if (!string.Equals(result, IntegrityOk, StringComparison.Ordinal))
        {
            throw new DatabaseRejectedException("The database failed the integrity check.");
        }
    }

    private static async Task<int> CountTablesAsync(SqliteConnection connection, CancellationToken cancellationToken)
    {
        await using var command = SqliteDatabase.CreateCommand(
            connection,
            "SELECT COUNT(*) FROM sqlite_schema WHERE type = 'table' AND name NOT LIKE 'sqlite\\_%' ESCAPE '\\';");
        return (int)await SqliteDatabase.ScalarInt64Async(command, cancellationToken);
    }
}
