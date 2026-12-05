using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace OntologyPlayground.Api.IntegrationTests;

/// <summary>
/// Test host for the API with a temporary web root that contains a minimal SPA <c>index.html</c>.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    public const string IndexMarker = "ontology-playground-test-index";

    private readonly DirectoryInfo _webRoot = Directory.CreateTempSubdirectory("op-webroot-");

    public ApiFactory() =>
        File.WriteAllText(
            Path.Combine(_webRoot.FullName, "index.html"),
            $"<!DOCTYPE html><html><body>{IndexMarker}</body></html>");

    protected override void ConfigureWebHost(IWebHostBuilder builder) =>
        builder.UseWebRoot(_webRoot.FullName).UseEnvironment("Testing");

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        DeleteWebRoot();
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        DeleteWebRoot();
    }

    private void DeleteWebRoot()
    {
        _webRoot.Refresh();
        if (_webRoot.Exists)
        {
            _webRoot.Delete(recursive: true);
        }
    }
}
