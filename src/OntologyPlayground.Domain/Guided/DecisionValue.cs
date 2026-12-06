using OntologyPlayground.Domain.Ontology;

namespace OntologyPlayground.Domain.Guided;

/// <summary>Direction of a relationship relative to its source (foreign key or link table key order).</summary>
public enum RelationshipDirection
{
    /// <summary>From the referencing table to the referenced table (for link tables: first key target to second).</summary>
    Forward,

    /// <summary>The opposite direction.</summary>
    Reverse,
}

/// <summary>A step 2 answer.</summary>
/// <param name="Label">Business label.</param>
/// <param name="Description">Optional one-sentence description.</param>
/// <param name="Synonyms">Other words for the concept.</param>
/// <param name="ColumnLabels">Optional readable labels for columns ("Use as attribute labels"); not scored.</param>
public sealed record NameValue(
    string Label,
    string? Description,
    IReadOnlyList<string> Synonyms,
    IReadOnlyDictionary<string, string>? ColumnLabels = null);

/// <summary>A step 3 answer.</summary>
/// <param name="Name">Relationship name (becomes the property's local name).</param>
/// <param name="Direction">Direction.</param>
/// <param name="Characteristics">OWL characteristics.</param>
/// <param name="InferChain">Also create a transitive chain property that this one is a sub-property of.</param>
/// <param name="Inverse">Optional name of the inverse relationship.</param>
public sealed record RelationshipValue(
    string Name,
    RelationshipDirection Direction,
    IReadOnlyList<PropertyCharacteristic> Characteristics,
    bool InferChain,
    string? Inverse);

/// <summary>An answer to one guided item; exactly one member is set, matching the step.</summary>
/// <param name="Role">Step 1 answer.</param>
/// <param name="Name">Step 2 answer.</param>
/// <param name="Relationship">Step 3 answer.</param>
public sealed record DecisionValue(TableRole? Role = null, NameValue? Name = null, RelationshipValue? Relationship = null)
{
    /// <summary>Gets a value indicating whether the value has the shape a step expects.</summary>
    /// <param name="step">The step.</param>
    /// <returns><see langword="true"/> when exactly the step's member is set.</returns>
    public bool FitsStep(GuidedStepKind step)
    {
        var set = (Role is not null ? 1 : 0) + (Name is not null ? 1 : 0) + (Relationship is not null ? 1 : 0);
        var stepMember = step switch
        {
            GuidedStepKind.ClassifyTables => Role is not null,
            GuidedStepKind.NameConcepts => Name is not null,
            GuidedStepKind.DefineRelationships => Relationship is not null,
            _ => false,
        };
        return set == 1 && stepMember;
    }
}
