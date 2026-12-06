using System.Text.RegularExpressions;
using OntologyPlayground.Domain.Guided;
using OntologyPlayground.Domain.Ontology;
using OntologyPlayground.Domain.Schema;

namespace OntologyPlayground.Application.Guided;

/// <summary>Validates and normalizes answers. Messages are user-safe.</summary>
internal static partial class AnswerValidator
{
    private const int MaxLabelLength = 80;
    private const int MaxDescriptionLength = 300;
    private const int MaxSynonyms = 10;
    private const int LinkKeyCount = 2;

    /// <summary>Validates an answer; returns an error message, or null when valid.</summary>
    public static string? Validate(GuidedStepKind step, GuidedItem item, DecisionValue value, SchemaModel schema)
    {
        if (!value.FitsStep(step))
        {
            return "The answer does not match this step.";
        }

        return step switch
        {
            GuidedStepKind.ClassifyTables => ValidateRole(item, value.Role!.Value, schema),
            GuidedStepKind.NameConcepts => ValidateName(value.Name!),
            _ => ValidateRelationship(item, value.Relationship!),
        };
    }

    /// <summary>Trims text, removes empty and duplicate synonyms, and orders characteristics.</summary>
    public static DecisionValue Normalize(DecisionValue value) => value switch
    {
        { Name: { } name } => value with
        {
            Name = new NameValue(
                name.Label.Trim(),
                string.IsNullOrWhiteSpace(name.Description) ? null : name.Description.Trim(),
                [.. name.Synonyms.Select(synonym => synonym.Trim()).Where(synonym => synonym.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase)]),
        },
        { Relationship: { } relationship } => value with
        {
            Relationship = relationship with
            {
                Name = relationship.Name.Trim(),
                Inverse = string.IsNullOrWhiteSpace(relationship.Inverse) ? null : relationship.Inverse.Trim(),
                Characteristics = [.. relationship.Characteristics.Distinct().Order()],
            },
        },
        _ => value,
    };

    private static string? ValidateRole(GuidedItem item, TableRole role, SchemaModel schema)
    {
        if (role != TableRole.LinkTable || GuidedItemCatalog.LinkKeys(schema, item.Table!).Count == LinkKeyCount)
        {
            return null;
        }

        var keys = schema.ForeignKeys.Count(foreignKey => string.Equals(foreignKey.FromTable, item.TargetId, StringComparison.OrdinalIgnoreCase));
        return $"A link table needs two foreign keys; {item.TargetId} has {keys}.";
    }

    private static string? ValidateName(NameValue name)
    {
        if (string.IsNullOrWhiteSpace(name.Label) || name.Label.Trim().Length > MaxLabelLength)
        {
            return $"Enter a label of 1 to {MaxLabelLength} characters.";
        }

        if (name.Description is { Length: > MaxDescriptionLength })
        {
            return $"Keep the description under {MaxDescriptionLength} characters.";
        }

        return name.Synonyms.Count > MaxSynonyms || name.Synonyms.Any(synonym => synonym.Trim().Length > MaxLabelLength)
            ? $"Use at most {MaxSynonyms} synonyms of up to {MaxLabelLength} characters."
            : null;
    }

    private static string? ValidateRelationship(GuidedItem item, RelationshipValue relationship)
    {
        if (!NameRegex().IsMatch(relationship.Name.Trim()) || (relationship.Inverse is { } inverse && inverse.Trim().Length > 0 && !NameRegex().IsMatch(inverse.Trim())))
        {
            return "Relationship names must start with a letter and contain only letters, digits and underscores (up to 64 characters).";
        }

        if (relationship.Characteristics.Contains(PropertyCharacteristic.Transitive) && relationship.Characteristics.Contains(PropertyCharacteristic.Functional))
        {
            return "OWL 2 DL does not allow a transitive relationship to be functional. Keep it functional and use “Also infer indirect chain” instead.";
        }

        return relationship.InferChain && !IsSelfReferencing(item)
            ? "An indirect chain only makes sense when a relationship points back to the same concept."
            : null;
    }

    private static bool IsSelfReferencing(GuidedItem item) => item.Kind switch
    {
        GuidedItemKind.ForeignKey => item.ForeignKey!.IsSelfReference,
        GuidedItemKind.LinkTable => string.Equals(item.LinkKeys[0].ToTable, item.LinkKeys[1].ToTable, StringComparison.OrdinalIgnoreCase),
        _ => false,
    };

    /// <summary>Returns whether a relationship name is valid (letter first, then letters, digits or underscores; up to 64).</summary>
    public static bool IsValidRelationshipName(string name) => NameRegex().IsMatch(name.Trim());

    [GeneratedRegex("^[A-Za-z][A-Za-z0-9_]{0,63}$", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 100)]
    private static partial Regex NameRegex();
}
