using OntologyPlayground.Application.Ports;
using OntologyPlayground.Domain;
using OntologyPlayground.Domain.Guided;
using OntologyPlayground.Domain.Guided.Rules;
using OntologyPlayground.Domain.Schema;

namespace OntologyPlayground.Application.Guided;

/// <summary>Suggestions from the deterministic rules (C1–C3, N1–N4, R1–R6).</summary>
public sealed class DeterministicSuggestionEngine : ISuggestionEngine
{
    /// <inheritdoc />
    public Suggestion Suggest(GuidedStepKind stepKind, GuidedItem item, SchemaModel schema, GuidedSessionState state)
    {
        var outcome = stepKind switch
        {
            GuidedStepKind.ClassifyTables => ClassificationRules.Suggest(schema, item.Table!),
            GuidedStepKind.NameConcepts => NamingRules.Suggest(item.Table!.Name),
            GuidedStepKind.DefineRelationships when item.Kind == GuidedItemKind.LinkTable =>
                RelationshipRules.SuggestForLinkTable(item.Table!, item.LinkKeys, state),
            GuidedStepKind.DefineRelationships => RelationshipRules.SuggestForForeignKey(item.ForeignKey!, state),
            _ => throw new ArgumentOutOfRangeException(nameof(stepKind), stepKind, "No suggestions for this step yet."),
        };

        return new Suggestion(
            $"{stepKind}:{item.TargetId}",
            stepKind,
            item.TargetId,
            outcome.Value,
            new Provenance(ProvenanceKind.Suggested, null, [new Evidence(outcome.RuleId, outcome.Reason)], null));
    }
}
