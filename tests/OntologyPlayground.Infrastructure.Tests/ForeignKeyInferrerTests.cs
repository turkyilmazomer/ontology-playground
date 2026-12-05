using OntologyPlayground.Domain;
using OntologyPlayground.Domain.Schema;
using OntologyPlayground.Infrastructure.Sqlite;
using OntologyPlayground.Infrastructure.Tests.Fixtures;

namespace OntologyPlayground.Infrastructure.Tests;

public sealed class ForeignKeyInferrerTests
{
    [Fact]
    public async Task Infers_exactly_the_expected_foreign_keys_from_names_and_value_coverage()
    {
        var inferred = await InferAsync();

        inferred.Select(foreignKey => foreignKey.Id).Order(StringComparer.Ordinal).ShouldBe(
        [
            "OrderLine.OrderId->orders.id",
            "OrderLine.ProductId->Product.ProductId",
            "orders.customer_id->customers.id",
        ]);
        inferred.ShouldAllBe(foreignKey => foreignKey.Provenance.Kind == ProvenanceKind.Inferred);
    }

    [Fact]
    public async Task Records_name_and_coverage_evidence()
    {
        var inferred = await InferAsync();

        var customer = inferred.Single(foreignKey => foreignKey.Id == "orders.customer_id->customers.id");
        customer.Provenance.Confidence.ShouldBe(1.0);
        customer.Provenance.Evidence.Select(evidence => evidence.Kind).ShouldBe(["table-name-plus-suffix", "value-coverage"]);
        customer.Provenance.Evidence[1].Description.ShouldContain("38 of 38 non-null values");

        var product = inferred.Single(foreignKey => foreignKey.Id == "OrderLine.ProductId->Product.ProductId");
        product.Provenance.Evidence[0].Kind.ShouldBe("same-key-name");
    }

    [Theory]
    [InlineData("region_id")]
    [InlineData("legacy_ref")]
    public async Task Does_not_infer_low_coverage_or_unmatched_names(string column)
    {
        var inferred = await InferAsync();

        inferred.ShouldNotContain(foreignKey => foreignKey.FromTable == "orders" && foreignKey.FromColumns.Contains(column));
    }

    [Fact]
    public async Task Does_not_repeat_declared_foreign_keys()
    {
        var inferred = await InferAsync();

        inferred.ShouldNotContain(foreignKey => foreignKey.FromTable == "shipments");
    }

    [Theory]
    [MemberData(nameof(SampleDatabases.All), MemberType = typeof(SampleDatabases))]
    public async Task Infers_nothing_new_when_all_foreign_keys_are_declared(string sampleId)
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var database = SampleDatabases.Ingested(sampleId);
        var schema = await new SqliteSchemaReader().ReadAsync(database, cancellationToken);

        var inferred = await new NameAndCoverageForeignKeyInferrer().InferAsync(database, schema, cancellationToken);

        inferred.ShouldBeEmpty();
    }

    private static async Task<IReadOnlyList<ForeignKeyInfo>> InferAsync()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var database = await TestDatabase.CreateAsync("no-foreign-keys.sql", cancellationToken);
        var schema = await new SqliteSchemaReader().ReadAsync(database.AsIngested(), cancellationToken);
        return await new NameAndCoverageForeignKeyInferrer().InferAsync(database.AsIngested(), schema, cancellationToken);
    }
}
