namespace OntologyPlayground.Domain;

/// <summary>A single piece of evidence supporting a fact.</summary>
/// <param name="Kind">Machine-readable evidence kind, for example <c>declared-foreign-key</c> or <c>value-coverage</c>.</param>
/// <param name="Description">Human-readable explanation.</param>
/// <param name="Value">Optional numeric value (for example a coverage ratio between 0 and 1).</param>
public sealed record Evidence(string Kind, string Description, double? Value = null);
