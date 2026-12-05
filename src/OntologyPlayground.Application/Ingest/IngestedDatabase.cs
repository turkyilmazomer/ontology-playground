namespace OntologyPlayground.Application.Ingest;

/// <summary>A database file that passed ingest checks and may be read.</summary>
/// <param name="Path">Path of the validated file.</param>
/// <param name="FileBytes">File size in bytes.</param>
/// <param name="TableCount">Number of user tables.</param>
public sealed record IngestedDatabase(string Path, long FileBytes, int TableCount);
