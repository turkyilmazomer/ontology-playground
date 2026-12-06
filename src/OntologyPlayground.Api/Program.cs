using System.Text.Json;
using System.Text.Json.Serialization;
using OntologyPlayground.Api.Endpoints;
using OntologyPlayground.Application;
using OntologyPlayground.Application.Pipeline;
using OntologyPlayground.Application.KnowledgeGraph;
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
var knowledgeGraph = new KnowledgeGraphSettings(
    builder.Configuration.GetValue("KnowledgeGraph:MaxTriples", KnowledgeGraphSettings.DefaultMaxTriples),
    TimeSpan.FromSeconds(builder.Configuration.GetValue("KnowledgeGraph:QueryTimeoutSeconds", KnowledgeGraphSettings.DefaultQueryTimeoutSeconds)));
var guard = new SqlGuardSettings(
    TimeSpan.FromSeconds(builder.Configuration.GetValue("SqlGuard:TimeoutSeconds", SqlGuardSettings.DefaultTimeoutSeconds)),
    builder.Configuration.GetValue("SqlGuard:MaxRows", SqlGuardSettings.DefaultMaxRows));
builder.Services.AddApplication(new PipelineSettings(baseIri), new SuggestionPolicySettings(threshold, stepPolicies), knowledgeGraph, guard);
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
app.MapKnowledgeGraphEndpoints();
app.MapApiFallback();
app.MapFallbackToFile("index.html");

await app.RunAsync();
