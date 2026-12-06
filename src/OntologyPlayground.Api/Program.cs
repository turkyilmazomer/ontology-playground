using System.Text.Json;
using System.Text.Json.Serialization;
using OntologyPlayground.Api.Endpoints;
using OntologyPlayground.Application;
using OntologyPlayground.Application.Pipeline;
using OntologyPlayground.Application.Suggestions;
using OntologyPlayground.Domain.Guided;
using OntologyPlayground.Infrastructure;
using OntologyPlayground.Infrastructure.Llm;
using OntologyPlayground.Infrastructure.Samples;
using OntologyPlayground.Infrastructure.Semantics;
using OntologyPlayground.Infrastructure.Sessions;
using OntologyPlayground.Infrastructure.Sqlite;
using OntologyPlayground.ServiceDefaults;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

// Do not advertise the server implementation in response headers.
builder.WebHost.ConfigureKestrel(options => options.AddServerHeader = false);

builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase)));
builder.Services.AddProblemDetails();

builder.Services.Configure<IngestOptions>(builder.Configuration.GetSection(IngestOptions.SectionName));
builder.Services.Configure<SessionStorageOptions>(builder.Configuration.GetSection(SessionStorageOptions.SectionName));
builder.Services.Configure<SampleOptions>(builder.Configuration.GetSection(SampleOptions.SectionName));
builder.Services.Configure<LlmOptions>(builder.Configuration.GetSection(LlmOptions.SectionName));
builder.Services.PostConfigure<SampleOptions>(options =>
    options.Path = Path.GetFullPath(options.Path, builder.Environment.ContentRootPath));

var baseIri = builder.Configuration["Ontology:BaseIri"] ?? PipelineSettings.DefaultBaseIri;
var policySection = builder.Configuration.GetSection("Suggestions");
var stepPolicies = policySection.GetSection("Steps").GetChildren()
    .Where(child => Enum.TryParse<GuidedStepKind>(child.Key, out _) && Enum.TryParse<StepPolicy>(child.Value, out _))
    .ToDictionary(child => Enum.Parse<GuidedStepKind>(child.Key), child => Enum.Parse<StepPolicy>(child.Value!));
var threshold = policySection.GetValue("ConfidenceThreshold", SuggestionPolicySettings.DefaultThreshold);
builder.Services.AddApplication(new PipelineSettings(baseIri), new SuggestionPolicySettings(threshold, stepPolicies));
builder.Services.AddInfrastructure();
builder.Services.AddSemantics();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseDefaultFiles();
app.UseStaticFiles();

app.MapDefaultEndpoints();
app.MapSampleEndpoints();
app.MapSessionEndpoints();
app.MapGuidedEndpoints();
app.MapLlmEndpoints();
app.MapApiFallback();
app.MapFallbackToFile("index.html");

await app.RunAsync();
