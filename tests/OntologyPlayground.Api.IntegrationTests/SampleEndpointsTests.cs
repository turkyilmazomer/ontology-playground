using System.Net.Http.Json;

namespace OntologyPlayground.Api.IntegrationTests;

public sealed class SampleEndpointsTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Lists_the_bundled_samples()
    {
        using var client = factory.CreateClient();

        var samples = await client.GetFromJsonAsync<List<SampleResponse>>(new Uri("/api/samples", UriKind.Relative), TestContext.Current.CancellationToken);

        samples.ShouldNotBeNull().Select(sample => sample.Id).ShouldBe(["chinook", "northwind"]);
        samples.ShouldAllBe(sample => sample.License == "MIT" && sample.Attribution.Length > 0);
    }

    private sealed record SampleResponse(string Id, string Title, string Description, string License, string Attribution);
}
