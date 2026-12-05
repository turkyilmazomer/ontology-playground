var builder = DistributedApplication.CreateBuilder(args);

var api = builder.AddDotnetProject("api", "../OntologyPlayground.Api/OntologyPlayground.Api.csproj")
    .WithHttpHealthCheck("/health");

builder.AddViteApp("web", "../../web")
    .WithReference(api)
    .WaitFor(api)
    .WithExternalHttpEndpoints();

await builder.Build().RunAsync();
