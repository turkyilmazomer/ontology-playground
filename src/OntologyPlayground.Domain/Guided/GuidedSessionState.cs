using OntologyPlayground.Domain.Ontology;

namespace OntologyPlayground.Domain.Guided;

/// <summary>Progress through the guided flow: the current step, completed steps and all decisions.</summary>
/// <param name="CurrentStep">The step being worked on.</param>
/// <param name="CompletedSteps">Steps already completed (read-only).</param>
/// <param name="Decisions">All decisions, at most one per step and item.</param>
public sealed record GuidedSessionState(
    GuidedStepKind CurrentStep,
    IReadOnlyList<GuidedStepKind> CompletedSteps,
    IReadOnlyList<Decision> Decisions)
{
    /// <summary>The steps implemented so far; later steps are shown as not yet available.</summary>
    public static readonly IReadOnlyList<GuidedStepKind> AvailableSteps =
        [GuidedStepKind.ClassifyTables, GuidedStepKind.NameConcepts, GuidedStepKind.DefineRelationships, GuidedStepKind.DefineMetrics];

    /// <summary>Creates the initial state (step 1, no decisions).</summary>
    /// <returns>The state.</returns>
    public static GuidedSessionState Start() => new(GuidedStepKind.ClassifyTables, [], []);

    /// <summary>Returns whether a step is completed.</summary>
    /// <param name="step">The step.</param>
    /// <returns><see langword="true"/> when completed.</returns>
    public bool IsCompleted(GuidedStepKind step) => CompletedSteps.Contains(step);

    /// <summary>Finds the decision for an item.</summary>
    /// <param name="step">The step.</param>
    /// <param name="targetId">The item.</param>
    /// <returns>The decision, or <see langword="null"/>.</returns>
    public Decision? Find(GuidedStepKind step, string targetId) =>
        Decisions.FirstOrDefault(decision => decision.Step == step && string.Equals(decision.TargetId, targetId, StringComparison.Ordinal));

    /// <summary>Returns the decided role of a table (Concept when not decided).</summary>
    /// <param name="table">The table name.</param>
    /// <returns>The role.</returns>
    public TableRole RoleOf(string table) =>
        Find(GuidedStepKind.ClassifyTables, table)?.Value.Role ?? TableRole.Concept;

    /// <summary>Returns the decided name of a table, if any.</summary>
    /// <param name="table">The table name.</param>
    /// <returns>The step 2 answer, or <see langword="null"/>.</returns>
    public NameValue? NameOf(string table) => Find(GuidedStepKind.NameConcepts, table)?.Value.Name;

    /// <summary>Adds or replaces the decision for an item.</summary>
    /// <param name="decision">The decision.</param>
    /// <returns>The new state.</returns>
    public GuidedSessionState WithDecision(Decision decision) => this with
    {
        Decisions =
        [
            .. Decisions.Where(existing => existing.Step != decision.Step || !string.Equals(existing.TargetId, decision.TargetId, StringComparison.Ordinal)),
            decision,
        ],
    };

    /// <summary>Completes the current step and moves to the next one.</summary>
    /// <returns>The new state.</returns>
    public GuidedSessionState CompleteCurrentStep() => this with
    {
        CompletedSteps = [.. CompletedSteps, CurrentStep],
        CurrentStep = CurrentStep == GuidedStepKind.BreakIt ? CurrentStep : CurrentStep + 1,
    };
}
