using OntologyPlayground.Api.Endpoints;
using OntologyPlayground.ServiceDefaults;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

// Do not advertise the server implementation in response headers.
builder.WebHost.ConfigureKestrel(options => options.AddServerHeader = false);

var app = builder.Build();

app.UseDefaultFiles();
app.UseStaticFiles();

app.MapDefaultEndpoints();
app.MapApiFallback();
app.MapFallbackToFile("index.html");

await app.RunAsync();
