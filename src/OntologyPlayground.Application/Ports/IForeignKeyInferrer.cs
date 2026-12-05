using OntologyPlayground.Application.Ingest;
using OntologyPlayground.Domain.Schema;

namespace OntologyPlayground.Application.Ports;

/// <summary>Finds foreign keys that are not declared in the schema.</summary>
public interface IForeignKeyInferrer
{
    /// <summary>Infers undeclared foreign keys.</summary>
    /// <param name="database">The validated database.</param>
    /// <param name="schema">Its schema with declared foreign keys.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>New foreign keys with <c>Inferred</c> provenance and evidence; never duplicates of declared ones.</returns>
    Task<IReadOnlyList<ForeignKeyInfo>> InferAsync(IngestedDatabase database, SchemaModel schema, CancellationToken cancellationToken);
}
