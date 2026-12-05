namespace OntologyPlayground.Domain.Ontology;

/// <summary>An ontology class (a business concept).</summary>
/// <param name="Id">Local name relative to the ontology base IRI.</param>
/// <param name="Label">Human-readable label.</param>
/// <param name="SourceTable">The table the class was mapped from.</param>
/// <param name="Provenance">How the class was obtained.</param>
public sealed record OntClass(string Id, string Label, string SourceTable, Provenance Provenance);
