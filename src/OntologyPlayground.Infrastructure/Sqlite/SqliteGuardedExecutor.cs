using System.Collections.Frozen;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using Microsoft.Data.Sqlite;
using OntologyPlayground.Application.Ports;
using SQLitePCL;

namespace OntologyPlayground.Infrastructure.Sqlite;

/// <summary>
/// The SQL guard. Each query gets its own read-only, immutable connection. The statement is prepared with
/// <c>sqlite3_prepare_v2</c> and refused unless nothing but whitespace or comments follows it (Microsoft.Data.Sqlite would
/// otherwise run every statement in the text). While it is prepared, SQLite's authorizer allows only SELECT, reads of
/// the allowed tables and a fixed list of functions; everything else (writes, PRAGMA, ATTACH, recursive CTEs, other
/// tables, other functions) is denied. A progress handler stops it at the timeout.
/// </summary>
internal sealed partial class SqliteGuardedExecutor : ISqlGuardedExecutor
{
    private const int ProgressInstructions = 1000;

    /// <summary>Functions a guarded query may call.</summary>
    private static readonly FrozenSet<string> AllowedFunctions = new[]
    {
        "count", "sum", "total", "avg", "min", "max", "round", "abs", "coalesce", "ifnull", "nullif",
        "strftime", "date", "datetime", "julianday", "lower", "upper", "length", "substr", "trim", "cast",
    }.ToFrozenSet(StringComparer.OrdinalIgnoreCase);

    private static readonly Dictionary<int, string> ActionNames = new()
    {
        [raw.SQLITE_SELECT] = "SELECT",
        [raw.SQLITE_READ] = "READ",
        [raw.SQLITE_FUNCTION] = "FUNCTION",
        [raw.SQLITE_PRAGMA] = "PRAGMA",
        [raw.SQLITE_ATTACH] = "ATTACH",
        [raw.SQLITE_INSERT] = "INSERT",
        [raw.SQLITE_UPDATE] = "UPDATE",
        [raw.SQLITE_DELETE] = "DELETE",
        [raw.SQLITE_RECURSIVE] = "RECURSIVE",
    };

    public async Task<GuardedResult> ExecuteAsync(string databasePath, string sql, GuardPolicy policy, CancellationToken cancellationToken)
    {
        var rows = new List<IReadOnlyList<object?>>();
        var truncated = false;
        try
        {
            await using var query = await OpenAsync(databasePath, sql, policy, cancellationToken);
            while (query.Next() is { } row)
            {
                if (rows.Count == policy.MaxRows)
                {
                    truncated = true;
                    break;
                }

                rows.Add(row);
            }

            return new GuardedResult(query.Columns, rows, truncated, null, null, []);
        }
        catch (GuardRejectedException exception)
        {
            return new GuardedResult([], [], false, exception.Kind, exception.Message, exception.Denied);
        }
    }

    public async IAsyncEnumerable<GuardedRow> StreamAsync(string databasePath, string sql, GuardPolicy policy, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await using var query = await OpenAsync(databasePath, sql, policy, cancellationToken);
        while (query.Next() is { } row)
        {
            yield return new GuardedRow(query.Columns, row);
        }
    }

    private static async Task<GuardedQuery> OpenAsync(string databasePath, string sql, GuardPolicy policy, CancellationToken cancellationToken)
    {
        var connection = await SqliteDatabase.OpenReadOnlyAsync(databasePath, cancellationToken);
        try
        {
            return GuardedQuery.Prepare(connection, sql, policy, cancellationToken);
        }
        catch
        {
            await connection.DisposeAsync();
            throw;
        }
    }

    /// <summary>Removes comments and whitespace; what is left after the first statement must be empty.</summary>
    private static bool IsOnlyComments(string tail) => CommentRegex().Replace(tail, string.Empty).Trim().Length == 0;

    [GeneratedRegex(@"--[^\n]*(\n|$)|/\*.*?\*/", RegexOptions.Singleline | RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 100)]
    private static partial Regex CommentRegex();

    /// <summary>A prepared, authorized statement on its own connection.</summary>
    private sealed class GuardedQuery : IAsyncDisposable
    {
        private readonly SqliteConnection _connection;
        private readonly sqlite3_stmt _statement;
        private readonly Stopwatch _clock;
        private readonly GuardPolicy _policy;
        private readonly CancellationToken _cancellationToken;

        private GuardedQuery(SqliteConnection connection, sqlite3_stmt statement, Stopwatch clock, GuardPolicy policy, CancellationToken cancellationToken)
        {
            _connection = connection;
            _statement = statement;
            _clock = clock;
            _policy = policy;
            _cancellationToken = cancellationToken;
            Columns = [.. Enumerable.Range(0, raw.sqlite3_column_count(statement)).Select(index => raw.sqlite3_column_name(statement, index).utf8_to_string())];
        }

        public IReadOnlyList<string> Columns { get; }

        public static GuardedQuery Prepare(SqliteConnection connection, string sql, GuardPolicy policy, CancellationToken cancellationToken)
        {
            var handle = connection.Handle!;
            var allowedTables = policy.AllowedTables.ToHashSet(StringComparer.OrdinalIgnoreCase);
            var denied = new List<GuardDecision>();
            raw.sqlite3_set_authorizer(handle, (_, action, first, second, _, _) => Authorize(action, first.utf8_to_string(), second.utf8_to_string(), allowedTables, denied), null);
            var clock = Stopwatch.StartNew();
            raw.sqlite3_progress_handler(handle, ProgressInstructions, _ => clock.Elapsed > policy.Timeout || cancellationToken.IsCancellationRequested ? 1 : 0, null);

            var code = raw.sqlite3_prepare_v2(handle, sql, out var statement, out var tail);
            try
            {
                Check(handle, code, statement, tail, denied);
            }
            catch
            {
                statement?.Dispose();
                throw;
            }

            return new GuardedQuery(connection, statement, clock, policy, cancellationToken);
        }

        /// <summary>Refuses a statement the authorizer denied, that is not valid, or that is followed by another statement.</summary>
        private static void Check(sqlite3 handle, int code, sqlite3_stmt? statement, string? tail, List<GuardDecision> denied)
        {
            if (code == raw.SQLITE_AUTH || denied.Count > 0)
            {
                throw new GuardRejectedException(GuardErrorKind.NotAllowed, DeniedMessage(denied), denied);
            }

            if (code != raw.SQLITE_OK || statement is null || statement.IsInvalid)
            {
                throw new GuardRejectedException(GuardErrorKind.Invalid, code == raw.SQLITE_OK ? "Enter a query." : raw.sqlite3_errmsg(handle).utf8_to_string());
            }

            if (!IsOnlyComments(tail ?? string.Empty))
            {
                throw new GuardRejectedException(GuardErrorKind.MultipleStatements, "Only one statement is allowed.");
            }
        }

        public IReadOnlyList<object?>? Next()
        {
            var code = raw.sqlite3_step(_statement);
            if (code == raw.SQLITE_ROW)
            {
                return [.. Enumerable.Range(0, Columns.Count).Select(Value)];
            }

            if (code == raw.SQLITE_DONE)
            {
                return null;
            }

            if (code == raw.SQLITE_INTERRUPT && !_cancellationToken.IsCancellationRequested)
            {
                throw new GuardRejectedException(GuardErrorKind.Timeout, $"The query ran longer than {_policy.Timeout.TotalSeconds:0.#} seconds.", []);
            }

            _cancellationToken.ThrowIfCancellationRequested();
            throw new GuardRejectedException(GuardErrorKind.Invalid, raw.sqlite3_errmsg(_connection.Handle!).utf8_to_string(), []);
        }

        public async ValueTask DisposeAsync()
        {
            _clock.Stop();
            _statement.Dispose();
            await _connection.DisposeAsync();
        }

        private static int Authorize(int action, string? first, string? second, HashSet<string> allowedTables, List<GuardDecision> denied)
        {
            var allowed = IsAllowed(action, first, second, allowedTables);
            if (!allowed)
            {
                var target = action == raw.SQLITE_READ ? $"{first}.{second}" : second ?? first;
                denied.Add(new GuardDecision(ActionNames.GetValueOrDefault(action, $"ACTION {action}"), target, false));
            }

            return allowed ? raw.SQLITE_OK : raw.SQLITE_DENY;
        }

        private static bool IsAllowed(int action, string? first, string? second, HashSet<string> allowedTables) => action switch
        {
            raw.SQLITE_SELECT => true,
            raw.SQLITE_READ => first is not null && allowedTables.Contains(first),
            raw.SQLITE_FUNCTION => second is not null && AllowedFunctions.Contains(second),
            _ => false,
        };

        private static string DeniedMessage(List<GuardDecision> denied)
        {
            var first = denied.FirstOrDefault();
            return first?.Action switch
            {
                "READ" => $"The query reads {first.Target?.Split('.')[0]}, which it may not use.",
                "FUNCTION" => $"The function {first.Target} is not allowed.",
                null => "The query is not allowed.",
                _ => $"{first.Action} is not allowed; only reading queries can run.",
            };
        }

        private object? Value(int index) => raw.sqlite3_column_type(_statement, index) switch
        {
            raw.SQLITE_INTEGER => raw.sqlite3_column_int64(_statement, index),
            raw.SQLITE_FLOAT => raw.sqlite3_column_double(_statement, index),
            raw.SQLITE_TEXT => raw.sqlite3_column_text(_statement, index).utf8_to_string(),
            raw.SQLITE_BLOB => raw.sqlite3_column_blob(_statement, index).ToArray(),
            _ => null,
        };
    }
}
