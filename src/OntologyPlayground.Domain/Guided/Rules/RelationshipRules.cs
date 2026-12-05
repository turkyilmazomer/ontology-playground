using OntologyPlayground.Domain.Ontology;
using OntologyPlayground.Domain.Schema;

namespace OntologyPlayground.Domain.Guided.Rules;

/// <summary>
/// Step 3 rules: R1 name — strip an Id/ID/_id/Key suffix and prefix "has", otherwise keep the column name in camelCase;
/// R2 direction — the foreign key's direction; R3 functional — every non-self-referencing foreign key is single-valued;
/// R4 transitive — a self-referencing foreign key is proposed as transitive (and not functional);
/// R5 link table — many-to-many from the first key's target to the second, named "has" + the target's label, no characteristics;
/// R6 enumeration — when the target is an enumeration, the range is its concept scheme. No inverse name is proposed.
/// </summary>
public static class RelationshipRules
{
    private static readonly string[] IdentifierSuffixes = ["_id", "_ID", "Id", "ID", "_key", "Key"];

    /// <summary>Proposes a relationship for a foreign key.</summary>
    /// <param name="foreignKey">The foreign key.</param>
    /// <param name="state">The guided state (target roles).</param>
    /// <returns>The proposal.</returns>
    public static RuleOutcome SuggestForForeignKey(ForeignKeyInfo foreignKey, GuidedSessionState state)
    {
        var column = string.Join(string.Empty, foreignKey.FromColumns);
        var (name, nameReason) = NameFromColumn(column);
        var (characteristics, rule, characteristicReason) = foreignKey.IsSelfReference
            ? ([PropertyCharacteristic.Transitive], "R4", "It references its own table, so it is proposed as transitive (a chain).")
            : ((IReadOnlyList<PropertyCharacteristic>)[PropertyCharacteristic.Functional], "R3", "Each row holds one value, so it is proposed as functional.");
        var reason = $"{nameReason} {characteristicReason}{EnumerationNote(foreignKey.ToTable, state)}";
        return new RuleOutcome(
            new DecisionValue(Relationship: new RelationshipValue(name, RelationshipDirection.Forward, characteristics, false, null)),
            $"R1-{rule}",
            reason);
    }

    /// <summary>Proposes a many-to-many relationship for a link table (rule R5).</summary>
    /// <param name="table">The link table.</param>
    /// <param name="keys">Its two foreign keys in primary key order.</param>
    /// <param name="state">The guided state (target roles).</param>
    /// <returns>The proposal.</returns>
    public static RuleOutcome SuggestForLinkTable(TableInfo table, IReadOnlyList<ForeignKeyInfo> keys, GuidedSessionState state)
    {
        var range = keys[1].ToTable;
        var name = "has" + Pascal(NamingRules.Label(range));
        var reason = $"'{table.Name}' links {keys[0].ToTable} and {range}: a many-to-many relationship, so neither direction is functional.{EnumerationNote(range, state)}";
        return new RuleOutcome(
            new DecisionValue(Relationship: new RelationshipValue(name, RelationshipDirection.Forward, [], false, null)),
            "R5",
            reason);
    }

    private static (string Name, string Reason) NameFromColumn(string column)
    {
        var suffix = IdentifierSuffixes.FirstOrDefault(candidate => column.Length > candidate.Length && column.EndsWith(candidate, StringComparison.Ordinal));
        if (suffix is null)
        {
            return (Camel(column), $"'{column}' does not end in an id suffix, so its name is kept.");
        }

        var stem = column[..^suffix.Length];
        return ("has" + Pascal(stem), $"'{column}' minus its id suffix gives '{stem}'.");
    }

    private static string EnumerationNote(string targetTable, GuidedSessionState state) =>
        state.RoleOf(targetTable) == TableRole.Enumeration
            ? $" The target {targetTable} is an enumeration, so the range is its concept scheme (R6)."
            : string.Empty;

    private static string Pascal(string text) =>
        string.Concat(NamingRules.SplitWords(text).Select(word => char.ToUpperInvariant(word[0]) + word[1..]));

    private static string Camel(string text)
    {
        var pascal = Pascal(text);
        return pascal.Length == 0 ? text : char.ToLowerInvariant(pascal[0]) + pascal[1..];
    }
}
