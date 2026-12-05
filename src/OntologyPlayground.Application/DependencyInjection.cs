using Microsoft.Extensions.DependencyInjection;
using OntologyPlayground.Application.Guided;
using OntologyPlayground.Application.Pipeline;
using OntologyPlayground.Application.Ports;
using OntologyPlayground.Application.UseCases;

namespace OntologyPlayground.Application;

/// <summary>Registers application services.</summary>
public static class DependencyInjection
{
    /// <summary>Adds use cases and the ontology pipeline.</summary>
    /// <param name="services">The service collection.</param>
    /// <param name="settings">Pipeline settings.</param>
    /// <returns>The same service collection.</returns>
    public static IServiceCollection AddApplication(this IServiceCollection services, PipelineSettings settings)
    {
        services.AddSingleton(settings);
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<PipelineAdapters>();
        services.AddScoped<OntologyPipeline>();
        services.AddScoped<ListSamples>();
        services.AddScoped<CreateSessionFromSample>();
        services.AddScoped<GetSessionSchema>();
        services.AddScoped<GetSessionOntology>();
        services.AddScoped<StreamSessionEvents>();

        services.AddSingleton<ISuggestionEngine, DeterministicSuggestionEngine>();
        services.AddSingleton<SessionLocks>();
        services.AddScoped<GuidedSessionService>();
        services.AddScoped<GetSessionOverview>();
        services.AddScoped<GetStepItems>();
        services.AddScoped<SubmitDecision>();
        services.AddScoped<RevealSuggestion>();
        services.AddScoped<CompleteStep>();
        return services;
    }
}
