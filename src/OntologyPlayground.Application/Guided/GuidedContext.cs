using OntologyPlayground.Application.Pipeline;
using OntologyPlayground.Application.Sessions;
using OntologyPlayground.Domain.Guided;

namespace OntologyPlayground.Application.Guided;

/// <summary>Everything a guided operation needs about a session.</summary>
/// <param name="Workspace">The session.</param>
/// <param name="Schema">Schema and profiles.</param>
/// <param name="State">Guided state.</param>
/// <param name="Walkthrough">Walkthrough (Explore path) or null.</param>
internal sealed record GuidedContext(SessionWorkspace Workspace, SessionSchema Schema, GuidedSessionState State, Walkthrough? Walkthrough);
