using OntologyPlayground.Domain.Ontology;

namespace OntologyPlayground.Application.Ports;

/// <summary>Projects an ontology model to RDF.</summary>
public interface IOntologyProjector
{
    /// <summary>Serializes the ontology as Turtle. The output is deterministic for a given model.</summary>
    /// <param name="ontology">The ontology.</param>
    /// <returns>Turtle text.</returns>
    string ToTurtle(OntologyModel ontology);
}
