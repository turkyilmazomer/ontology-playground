namespace OntologyPlayground.Domain.Guided.Rules;

/// <summary>The value a rule proposes, with the rule's identifier and a human-readable reason.</summary>
/// <param name="Value">Proposed answer.</param>
/// <param name="RuleId">Rule identifier (for example <c>C1</c>, <c>N1</c>, <c>R4</c>).</param>
/// <param name="Reason">Why the rule fired, phrased with the table's facts.</param>
public sealed record RuleOutcome(DecisionValue Value, string RuleId, string Reason);
