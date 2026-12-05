using OntologyPlayground.Domain.Ontology;

namespace OntologyPlayground.Api.Contracts;

/// <summary>An ontology for the graph view.</summary>
/// <param name="BaseIri">Namespace IRI.</param>
/// <param name="Classes">Classes.</param>
/// <param name="ObjectProperties">Relationships.</param>
/// <param name="DataProperties">Attributes.</param>
public sealed record OntologyDto(
    string BaseIri,
    IReadOnlyList<ClassDto> Classes,
    IReadOnlyList<ObjectPropertyDto> ObjectProperties,
    IReadOnlyList<DataPropertyDto> DataProperties)
{
    /// <summary>Maps an ontology.</summary>
    /// <param name="ontology">The ontology.</param>
    /// <returns>The DTO.</returns>
    public static OntologyDto From(OntologyModel ontology) => new(
        ontology.BaseIri,
        [.. ontology.Classes.Select(item => new ClassDto(
            item.Id,
            item.Label,
            item.SourceTable,
            ProvenanceDto.From(item.Provenance),
            item.Role,
            item.Description,
            item.Synonyms ?? []))],
        [.. ontology.ObjectProperties.Select(item => new ObjectPropertyDto(
            item.Id,
            item.Label,
            item.DomainClassId,
            item.RangeClassId,
            item.SourceForeignKeyId,
            item.Characteristics,
            ProvenanceDto.From(item.Provenance),
            item.Source,
            item.InverseName,
            item.SuperPropertyIds ?? []))],
        [.. ontology.DataProperties.Select(item => new DataPropertyDto(
            item.Id,
            item.Label,
            item.DomainClassId,
            item.SourceTable,
            item.SourceColumn,
            item.Range,
            ProvenanceDto.From(item.Provenance)))]);
}

/// <summary>A class.</summary>
/// <param name="Id">Local name.</param>
/// <param name="Label">Label.</param>
/// <param name="SourceTable">Source table.</param>
/// <param name="Provenance">Provenance.</param>
/// <param name="Role">Concept or enumeration.</param>
/// <param name="Description">Description, if named in step 2.</param>
/// <param name="Synonyms">Synonyms.</param>
public sealed record ClassDto(
    string Id,
    string Label,
    string SourceTable,
    ProvenanceDto Provenance,
    TableRole Role,
    string? Description,
    IReadOnlyList<string> Synonyms);

/// <summary>An object property.</summary>
/// <param name="Id">Local name.</param>
/// <param name="Label">Label.</param>
/// <param name="Domain">Subject class id.</param>
/// <param name="Range">Object class id.</param>
/// <param name="SourceForeignKeyId">Source foreign key.</param>
/// <param name="Characteristics">OWL characteristics.</param>
/// <param name="Provenance">Provenance.</param>
/// <param name="Source">Foreign key, link table or chain.</param>
/// <param name="InverseName">Inverse relationship name, if any.</param>
/// <param name="SuperProperties">Properties this one is a sub-property of.</param>
public sealed record ObjectPropertyDto(
    string Id,
    string Label,
    string Domain,
    string Range,
    string SourceForeignKeyId,
    IReadOnlyList<PropertyCharacteristic> Characteristics,
    ProvenanceDto Provenance,
    ObjectPropertySource Source,
    string? InverseName,
    IReadOnlyList<string> SuperProperties);

/// <summary>A data property.</summary>
/// <param name="Id">Local name.</param>
/// <param name="Label">Label.</param>
/// <param name="Domain">Owning class id.</param>
/// <param name="SourceTable">Source table.</param>
/// <param name="SourceColumn">Source column.</param>
/// <param name="Range">XSD datatype.</param>
/// <param name="Provenance">Provenance.</param>
public sealed record DataPropertyDto(
    string Id,
    string Label,
    string Domain,
    string SourceTable,
    string SourceColumn,
    XsdDatatype Range,
    ProvenanceDto Provenance);
