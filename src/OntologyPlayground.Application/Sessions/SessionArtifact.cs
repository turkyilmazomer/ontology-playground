namespace OntologyPlayground.Application.Sessions;

/// <summary>Artifacts a pipeline run stores in the session workspace.</summary>
public enum SessionArtifact
{
    /// <summary>The schema with declared and inferred foreign keys.</summary>
    Schema,

    /// <summary>Column profiles.</summary>
    Profiles,

    /// <summary>The ontology model.</summary>
    Ontology,

    /// <summary>The ontology serialized as Turtle.</summary>
    OntologyTurtle,

    /// <summary>Guided flow state (current step, decisions).</summary>
    Guided,

    /// <summary>AI suggestions (precomputed or generated) and how they were produced.</summary>
    Suggestions,
}
