namespace OntologyPlayground.Domain.Ontology;

/// <summary>An object property (a relationship between two classes).</summary>
/// <param name="Id">Local name relative to the ontology base IRI.</param>
/// <param name="Label">Human-readable label.</param>
/// <param name="DomainClassId">Class of the subject.</param>
/// <param name="RangeClassId">Class of the object.</param>
/// <param name="SourceForeignKeyId">The foreign key the relationship was mapped from.</param>
/// <param name="Characteristics">OWL characteristics.</param>
/// <param name="Provenance">How the property was obtained (declared or inferred foreign key).</param>
public sealed record OntObjectProperty(
    string Id,
    string Label,
    string DomainClassId,
    string RangeClassId,
    string SourceForeignKeyId,
    IReadOnlyList<PropertyCharacteristic> Characteristics,
    Provenance Provenance);
