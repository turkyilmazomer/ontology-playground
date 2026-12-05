using OntologyPlayground.Domain.Schema;

namespace OntologyPlayground.Domain.Guided;

/// <summary>Kinds of guided items.</summary>
public enum GuidedItemKind
{
    /// <summary>A table (steps 1 and 2).</summary>
    Table,

    /// <summary>A foreign key (step 3).</summary>
    ForeignKey,

    /// <summary>A link table, which becomes a many-to-many relationship (step 3).</summary>
    LinkTable,
}

/// <summary>One item to decide in a step.</summary>
/// <param name="TargetId">Item identifier: table name, <c>Table.Column</c> for a foreign key, or the link table name.</param>
/// <param name="Kind">Item kind.</param>
/// <param name="Table">The table (tables and link tables).</param>
/// <param name="ForeignKey">The foreign key (foreign key items).</param>
/// <param name="LinkKeys">The two foreign keys of a link table, in primary key order.</param>
public sealed record GuidedItem(
    string TargetId,
    GuidedItemKind Kind,
    TableInfo? Table,
    ForeignKeyInfo? ForeignKey,
    IReadOnlyList<ForeignKeyInfo> LinkKeys);
