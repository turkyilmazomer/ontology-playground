using OntologyPlayground.Domain.Guided;
using OntologyPlayground.Domain.Naming;
using OntologyPlayground.Domain.Schema;

namespace OntologyPlayground.Domain.Ontology;

/// <summary>
/// Builds the ontology from the schema and the user's guided decisions. Without decisions the result is the
/// direct mapping (every table a class, every column a data property, every foreign key an object property).
/// Decisions change roles (link tables become many-to-many relationships, enumerations become concept schemes),
/// labels, and relationship names, directions and characteristics. Class IRIs stay derived from table names.
/// </summary>
public static class OntologyBuilder
{
    private const string ChainSuffix = "Chain";

    /// <summary>Builds the ontology.</summary>
    /// <param name="schema">The schema with declared and inferred foreign keys.</param>
    /// <param name="state">Guided decisions, or <see langword="null"/> for the plain direct mapping.</param>
    /// <param name="baseIri">Namespace IRI ending with <c>/</c> or <c>#</c>.</param>
    /// <returns>The ontology.</returns>
    public static OntologyModel Build(SchemaModel schema, GuidedSessionState? state, string baseIri)
    {
        if (!baseIri.EndsWith('/') && !baseIri.EndsWith('#'))
        {
            throw new ArgumentException("Base IRI must end with '/' or '#'.", nameof(baseIri));
        }

        var guided = state ?? GuidedSessionState.Start();
        var minter = new IriMinter();
        var tables = schema.Tables
            .Where(table => guided.RoleOf(table.Name) != TableRole.LinkTable)
            .OrderBy(table => table.Name, StringComparer.Ordinal)
            .ToList();
        var classIds = tables.ToDictionary(table => table.Name, table => minter.ForClass(table.Name), StringComparer.OrdinalIgnoreCase);

        var classes = tables.Select(table => BuildClass(table, classIds[table.Name], guided)).ToList();
        var dataProperties = tables.SelectMany(table => table.Columns.Select(column => new OntDataProperty(
                minter.ForDataProperty(classIds[table.Name], column.Name),
                ColumnLabel(guided, table, column),
                classIds[table.Name],
                table.Name,
                column.Name,
                SqlTypeMapper.ToXsd(column.DeclaredType),
                Provenance.Direct(new Evidence("column", $"Column '{table.Name}.{column.Name}' ({DescribeType(column)})."))))).ToList();

        var relationships = new RelationshipBuilder(minter, classIds, guided);
        foreach (var item in GuidedItemCatalog.ItemsFor(GuidedStepKind.DefineRelationships, schema, guided)
                     .OrderBy(item => item.Kind)
                     .ThenBy(item => item.ForeignKey?.Id ?? item.TargetId, StringComparer.Ordinal))
        {
            relationships.Add(item);
        }

        return new OntologyModel(baseIri, classes, relationships.Properties, dataProperties, []);
    }

    private static OntClass BuildClass(TableInfo table, string classId, GuidedSessionState state)
    {
        var value = state.NameOf(table.Name);
        var description = string.IsNullOrWhiteSpace(value?.Description) ? null : value.Description;
        var synonyms = value is { Synonyms.Count: > 0 } ? value.Synonyms : null;
        return new OntClass(classId, value?.Label ?? table.Name, table.Name, ClassProvenance(table, state), state.RoleOf(table.Name), description, synonyms);
    }

    private static Provenance ClassProvenance(TableInfo table, GuidedSessionState state) =>
        state.Find(GuidedStepKind.NameConcepts, table.Name)?.Provenance
        ?? state.Find(GuidedStepKind.ClassifyTables, table.Name)?.Provenance
        ?? Provenance.Direct(new Evidence("table", $"Table '{table.Name}' with {table.Columns.Count} columns."));

    private static string ColumnLabel(GuidedSessionState state, TableInfo table, ColumnInfo column) =>
        state.NameOf(table.Name)?.ColumnLabels is { } labels
        && labels.TryGetValue(column.Name, out var label)
        && !string.IsNullOrWhiteSpace(label)
            ? label.Trim()
            : column.Name;

    private static string DescribeType(ColumnInfo column) =>
        column.DeclaredType.Length == 0 ? "no declared type" : column.DeclaredType;

    /// <summary>Accumulates object properties for foreign keys and link tables.</summary>
    private sealed class RelationshipBuilder(IriMinter minter, Dictionary<string, string> classIds, GuidedSessionState state)
    {
        public List<OntObjectProperty> Properties { get; } = [];

        public void Add(GuidedItem item)
        {
            var (fromTable, toTable, sourceId, source, provenance) = item.Kind == GuidedItemKind.LinkTable
                ? (item.LinkKeys[0].ToTable, item.LinkKeys[1].ToTable, item.TargetId, ObjectPropertySource.LinkTable, (Provenance?)null)
                : (item.ForeignKey!.FromTable, item.ForeignKey.ToTable, item.ForeignKey.Id, ObjectPropertySource.ForeignKey, item.ForeignKey.Provenance);
            if (!classIds.TryGetValue(fromTable, out var fromClass) || !classIds.TryGetValue(toTable, out var toClass))
            {
                return;
            }

            var decision = state.Find(GuidedStepKind.DefineRelationships, item.TargetId);
            if (decision?.Value.Relationship is { } value)
            {
                AddDecided(value, decision.Provenance, fromClass, toClass, sourceId, source);
                return;
            }

            AddDefault(item, fromClass, toClass, sourceId, source, provenance);
        }

        private void AddDefault(GuidedItem item, string fromClass, string toClass, string sourceId, ObjectPropertySource source, Provenance? provenance)
        {
            var isLink = item.Kind == GuidedItemKind.LinkTable;
            var id = minter.ForObjectProperty(fromClass, isLink ? [item.TargetId] : item.ForeignKey!.FromColumns);
            var label = isLink ? item.TargetId : $"{item.ForeignKey!.FromTable} → {item.ForeignKey.ToTable}";
            var origin = provenance ?? Provenance.Direct(new Evidence("link-table", $"Link table '{item.TargetId}'."));
            Properties.Add(new OntObjectProperty(id, label, fromClass, toClass, sourceId, [], origin, source));
        }

        private void AddDecided(RelationshipValue value, Provenance provenance, string fromClass, string toClass, string sourceId, ObjectPropertySource source)
        {
            var (domain, range) = value.Direction == RelationshipDirection.Forward ? (fromClass, toClass) : (toClass, fromClass);
            var id = minter.ForNamedProperty(domain, value.Name);
            string[] superProperties = [];
            if (value.InferChain)
            {
                var chainName = value.Name + ChainSuffix;
                var chainId = minter.ForNamedProperty(domain, chainName);
                Properties.Add(new OntObjectProperty(chainId, chainName, domain, range, sourceId, [PropertyCharacteristic.Transitive], provenance, ObjectPropertySource.Chain));
                superProperties = [chainId];
            }

            var inverseId = string.IsNullOrWhiteSpace(value.Inverse) ? null : minter.ForNamedProperty(range, value.Inverse);
            Properties.Add(new OntObjectProperty(
                id,
                value.Name,
                domain,
                range,
                sourceId,
                [.. value.Characteristics.Distinct().Order()],
                provenance,
                source,
                inverseId,
                inverseId is null ? null : value.Inverse,
                superProperties.Length == 0 ? null : superProperties));
        }
    }
}
