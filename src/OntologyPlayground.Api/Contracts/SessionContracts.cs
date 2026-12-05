namespace OntologyPlayground.Api.Contracts;

/// <summary>Request to start a session from a sample.</summary>
/// <param name="SampleId">The sample identifier.</param>
public sealed record CreateSessionRequest(string SampleId);

/// <summary>A created session.</summary>
/// <param name="SessionId">The session identifier.</param>
public sealed record CreateSessionResponse(string SessionId);
