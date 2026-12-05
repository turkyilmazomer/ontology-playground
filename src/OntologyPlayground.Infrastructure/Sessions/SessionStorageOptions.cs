namespace OntologyPlayground.Infrastructure.Sessions;

/// <summary>Session storage and lifetime settings.</summary>
public sealed class SessionStorageOptions
{
    /// <summary>Configuration section name.</summary>
    public const string SectionName = "Sessions";

    /// <summary>Gets or sets the root folder; empty means <c>{temp}/ontology-playground/sessions</c>.</summary>
    public string Root { get; set; } = string.Empty;

    /// <summary>Gets or sets how long a session lives (PLAN.md: 24 hours).</summary>
    public TimeSpan TimeToLive { get; set; } = TimeSpan.FromHours(24);

    /// <summary>Gets or sets how often expired sessions are deleted.</summary>
    public TimeSpan CleanupInterval { get; set; } = TimeSpan.FromHours(1);

    /// <summary>Gets or sets the maximum number of queued pipeline runs.</summary>
    public int PipelineQueueCapacity { get; set; } = 64;

    /// <summary>Resolves the effective root folder.</summary>
    /// <returns>An absolute path.</returns>
    public string ResolveRoot() =>
        Path.GetFullPath(string.IsNullOrWhiteSpace(Root)
            ? Path.Combine(Path.GetTempPath(), "ontology-playground", "sessions")
            : Root);
}
