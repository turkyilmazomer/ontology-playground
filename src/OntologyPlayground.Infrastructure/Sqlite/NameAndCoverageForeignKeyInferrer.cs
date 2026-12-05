using System.Globalization;
using Microsoft.Data.Sqlite;
using OntologyPlayground.Application.Ingest;
using OntologyPlayground.Application.Ports;
using OntologyPlayground.Domain;
using OntologyPlayground.Domain.Naming;
using OntologyPlayground.Domain.Ontology;
using OntologyPlayground.Domain.Schema;

namespace OntologyPlayground.Infrastructure.Sqlite;

/// <summary>
/// Infers undeclared foreign keys in two steps: a column's name must match a table with a single-column primary key
/// (same key name, or the table name plus <c>id</c>/<c>key</c>/<c>code</c>/<c>no</c>), and at least
/// <see cref="CoverageThreshold"/> of its non-null values must exist in that key.
/// </summary>
internal sealed class NameAndCoverageForeignKeyInferrer : IForeignKeyInferrer
{
    /// <summary>Minimum share of non-null values that must exist in the referenced key.</summary>
    public const double CoverageThreshold = 0.95;

    private const string GenericKeyName = "id";
    private const int RatioDecimals = 4;
    private static readonly string[] KeySuffixes = ["id", "key", "code", "no"];
    private static readonly XsdDatatype[] KeyCompatibleTypes = [XsdDatatype.XsdInteger, XsdDatatype.XsdString, XsdDatatype.XsdDecimal];

    public async Task<IReadOnlyList<ForeignKeyInfo>> InferAsync(IngestedDatabase database, SchemaModel schema, CancellationToken cancellationToken)
    {
        var declaredColumns = schema.ForeignKeys
            .SelectMany(foreignKey => foreignKey.FromColumns.Select(column => (foreignKey.FromTable, Column: column)))
            .ToHashSet(TableColumnComparer.Instance);
        var targets = schema.Tables
            .Select(table => (Table: table, Key: table.GetPrimaryKey()))
            .Where(target => target.Key.Count == 1)
            .Select(target => new Target(target.Table, target.Key[0]))
            .ToList();

        await using var connection = await SqliteDatabase.OpenReadOnlyAsync(database.Path, cancellationToken);
        var inferred = new List<ForeignKeyInfo>();
        foreach (var table in schema.Tables)
        {
            foreach (var column in CandidateColumns(table, declaredColumns))
            {
                var best = await FindBestTargetAsync(connection, table, column, targets, cancellationToken);
                if (best is not null)
                {
                    inferred.Add(best);
                }
            }
        }

        return inferred;
    }

    private static IEnumerable<ColumnInfo> CandidateColumns(TableInfo table, HashSet<(string Table, string Column)> declaredColumns)
    {
        var primaryKey = table.GetPrimaryKey();
        return table.Columns.Where(column =>
            !declaredColumns.Contains((table.Name, column.Name))
            && !(primaryKey.Count == 1 && primaryKey[0] == column)
            && KeyCompatibleTypes.Contains(SqlTypeMapper.ToXsd(column.DeclaredType)));
    }

    private static async Task<ForeignKeyInfo?> FindBestTargetAsync(
        SqliteConnection connection,
        TableInfo table,
        ColumnInfo column,
        List<Target> targets,
        CancellationToken cancellationToken)
    {
        ForeignKeyInfo? best = null;
        var bestCoverage = 0d;
        foreach (var target in targets.Where(target => !ReferenceEquals(target.Table, table)))
        {
            var rule = MatchName(column.Name, target);
            if (rule is null)
            {
                continue;
            }

            var (nonNull, matched) = await MeasureCoverageAsync(connection, table, column, target, cancellationToken);
            var coverage = nonNull == 0 ? 0 : (double)matched / nonNull;
            if (coverage >= CoverageThreshold && coverage > bestCoverage)
            {
                bestCoverage = coverage;
                best = CreateForeignKey(table, column, target, rule, coverage, nonNull, matched);
            }
        }

        return best;
    }

    private static NameRule? MatchName(string columnName, Target target)
    {
        var column = NameNormalizer.Normalize(columnName);
        var key = NameNormalizer.Normalize(target.Key.Name);
        if (key != GenericKeyName && column == key)
        {
            return new NameRule("same-key-name", $"Column name matches the primary key '{target.Table.Name}.{target.Key.Name}'.");
        }

        var tableName = NameNormalizer.Normalize(target.Table.Name);
        var singular = NameNormalizer.Singularize(tableName);
        var matchesTablePlusSuffix = KeySuffixes.Any(suffix => column == singular + suffix || column == tableName + suffix);
        return matchesTablePlusSuffix
            ? new NameRule("table-name-plus-suffix", $"Column name is the table name '{target.Table.Name}' plus a key suffix.")
            : null;
    }

    private static async Task<(long NonNull, long Matched)> MeasureCoverageAsync(
        SqliteConnection connection,
        TableInfo table,
        ColumnInfo column,
        Target target,
        CancellationToken cancellationToken)
    {
        var c = SqliteDatabase.Quote(column.Name);
        var k = SqliteDatabase.Quote(target.Key.Name);
        var sql = $"""
            SELECT COUNT(*), COUNT(r.{k})
            FROM {SqliteDatabase.Quote(table.Name)} AS s
            LEFT JOIN {SqliteDatabase.Quote(target.Table.Name)} AS r ON r.{k} = s.{c}
            WHERE s.{c} IS NOT NULL;
            """;
        await using var command = SqliteDatabase.CreateCommand(connection, sql);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        await reader.ReadAsync(cancellationToken);
        return (reader.GetInt64(0), reader.GetInt64(1));
    }

    private static ForeignKeyInfo CreateForeignKey(
        TableInfo table,
        ColumnInfo column,
        Target target,
        NameRule rule,
        double coverage,
        long nonNull,
        long matched)
    {
        var rounded = Math.Round(coverage, RatioDecimals);
        var percent = rounded.ToString("P1", CultureInfo.InvariantCulture);
        var evidence = new Evidence[]
        {
            new(rule.Kind, rule.Description),
            new("value-coverage", $"{matched} of {nonNull} non-null values ({percent}) exist in '{target.Table.Name}.{target.Key.Name}'.", rounded),
        };

        return new ForeignKeyInfo(
            ForeignKeyInfo.CreateId(table.Name, [column.Name], target.Table.Name, [target.Key.Name]),
            table.Name,
            [column.Name],
            target.Table.Name,
            [target.Key.Name],
            new Provenance(ProvenanceKind.Inferred, rounded, evidence, "No declared foreign key; inferred from the column name and value coverage."));
    }

    private sealed record Target(TableInfo Table, ColumnInfo Key);

    private sealed record NameRule(string Kind, string Description);

    private sealed class TableColumnComparer : IEqualityComparer<(string Table, string Column)>
    {
        public static readonly TableColumnComparer Instance = new();

        public bool Equals((string Table, string Column) x, (string Table, string Column) y) =>
            StringComparer.OrdinalIgnoreCase.Equals(x.Table, y.Table) && StringComparer.OrdinalIgnoreCase.Equals(x.Column, y.Column);

        public int GetHashCode((string Table, string Column) obj) =>
            HashCode.Combine(StringComparer.OrdinalIgnoreCase.GetHashCode(obj.Table), StringComparer.OrdinalIgnoreCase.GetHashCode(obj.Column));
    }
}
