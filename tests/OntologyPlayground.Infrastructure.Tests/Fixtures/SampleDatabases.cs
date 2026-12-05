using OntologyPlayground.Application.Ingest;
using OntologyPlayground.Tests.Shared;

namespace OntologyPlayground.Infrastructure.Tests.Fixtures;

/// <summary>The bundled sample databases, opened read-only from the repository.</summary>
public static class SampleDatabases
{
    public const string Northwind = "northwind";
    public const string Chinook = "chinook";

    public static TheoryData<string> All => new() { Chinook, Northwind };

    public static IngestedDatabase Ingested(string sampleId)
    {
        var path = RepositoryPaths.SampleDatabase(sampleId);
        return new IngestedDatabase(path, new FileInfo(path).Length, 0);
    }
}
