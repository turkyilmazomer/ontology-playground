using Microsoft.Extensions.DependencyInjection;
using OntologyPlayground.Application.Ports;

namespace OntologyPlayground.Infrastructure.Semantics;

/// <summary>Registers RDF adapters.</summary>
public static class DependencyInjection
{
    /// <summary>Adds the Turtle ontology projector.</summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The same service collection.</returns>
    public static IServiceCollection AddSemantics(this IServiceCollection services)
    {
        services.AddSingleton<IOntologyProjector, TurtleOntologyProjector>();
        return services;
    }
}
