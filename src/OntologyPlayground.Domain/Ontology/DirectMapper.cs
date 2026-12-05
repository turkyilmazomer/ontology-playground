using OntologyPlayground.Domain.Naming;
using OntologyPlayground.Domain.Schema;

namespace OntologyPlayground.Domain.Ontology;

/// <summary>
/// Maps a relational schema to an ontology in the spirit of the W3C Direct Mapping:
/// every table becomes a class, every column a data property and every foreign key an object property.
/// The output is deterministic for a given schema.
/// </summary>
public static class DirectMapper
{
    /// <summary>Maps a schema to an ontology.</summary>
    /// <param name="schema">The schema (declared and inferred foreign keys).</param>
    /// <param name="baseIri">The ontology namespace IRI; must end with <c>/</c> or <c>#</c>.</param>
    /// <returns>The ontology.</returns>
    public static OntologyModel Map(SchemaModel schema, string baseIri)
    {
        if (!baseIri.EndsWith('/') && !baseIri.EndsWith('#'))
        {
            throw new ArgumentException("Base IRI must end with '/' or '#'.", nameof(baseIri));
        }

        var minter = new IriMinter();
        var tables = schema.Tables.OrderBy(table => table.Name, StringComparer.Ordinal).ToList();
        var classIds = tables.ToDictionary(table => table.Name, table => minter.ForClass(table.Name), StringComparer.OrdinalIgnoreCase);

        var classes = tables.Select(table => new OntClass(
                classIds[table.Name],
                table.Name,
                table.Name,
                Provenance.Direct(new Evidence("table", $"Table '{table.Name}' with {table.Columns.Count} columns."))))
            .ToList();

        var dataProperties = tables.SelectMany(table => table.Columns.Select(column => new OntDataProperty(
                minter.ForDataProperty(classIds[table.Name], column.Name),
                column.Name,
                classIds[table.Name],
                table.Name,
                column.Name,
                SqlTypeMapper.ToXsd(column.DeclaredType),
                Provenance.Direct(new Evidence("column", $"Column '{table.Name}.{column.Name}' ({DescribeType(column)}).")))))
            .ToList();

        var objectProperties = schema.ForeignKeys
            .Where(foreignKey => classIds.ContainsKey(foreignKey.FromTable) && classIds.ContainsKey(foreignKey.ToTable))
            .OrderBy(foreignKey => foreignKey.Id, StringComparer.Ordinal)
            .Select(foreignKey => new OntObjectProperty(
                minter.ForObjectProperty(classIds[foreignKey.FromTable], foreignKey.FromColumns),
                $"{foreignKey.FromTable} → {foreignKey.ToTable}",
                classIds[foreignKey.FromTable],
                classIds[foreignKey.ToTable],
                foreignKey.Id,
                [],
                foreignKey.Provenance))
            .ToList();

        return new OntologyModel(baseIri, classes, objectProperties, dataProperties, []);
    }

    private static string DescribeType(ColumnInfo column) =>
        column.DeclaredType.Length == 0 ? "no declared type" : column.DeclaredType;
}
