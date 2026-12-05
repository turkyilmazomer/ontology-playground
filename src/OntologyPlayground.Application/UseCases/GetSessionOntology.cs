using OntologyPlayground.Application.Ports;
using OntologyPlayground.Application.Sessions;
using OntologyPlayground.Domain.Ontology;

namespace OntologyPlayground.Application.UseCases;

/// <summary>Reads a session's ontology model.</summary>
public sealed class GetSessionOntology(ISessionStore store)
{
    /// <summary>Reads the ontology.</summary>
    /// <param name="sessionId">The session.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The ontology, or a status explaining why it is unavailable.</returns>
    public Task<SessionQueryResult<OntologyModel>> ExecuteAsync(SessionId sessionId, CancellationToken cancellationToken) =>
        SessionArtifactReader.ReadAsync<OntologyModel>(store, sessionId, SessionArtifact.Ontology, cancellationToken);
}
