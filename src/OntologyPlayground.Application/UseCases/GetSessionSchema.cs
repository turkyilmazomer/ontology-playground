using OntologyPlayground.Application.Pipeline;
using OntologyPlayground.Application.Ports;
using OntologyPlayground.Application.Sessions;

namespace OntologyPlayground.Application.UseCases;

/// <summary>Reads a session's schema and column profiles.</summary>
public sealed class GetSessionSchema(ISessionStore store)
{
    /// <summary>Reads the schema.</summary>
    /// <param name="sessionId">The session.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The schema with profiles, or a status explaining why it is unavailable.</returns>
    public Task<SessionQueryResult<SessionSchema>> ExecuteAsync(SessionId sessionId, CancellationToken cancellationToken) =>
        SessionArtifactReader.ReadAsync<SessionSchema>(store, sessionId, SessionArtifact.Schema, cancellationToken);
}
