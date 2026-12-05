using OntologyPlayground.Tests.Shared;

namespace OntologyPlayground.Application.Tests;

public sealed class ApplicationDependencyTests
{
    private const string ApplicationProject = "src/OntologyPlayground.Application/OntologyPlayground.Application.csproj";
    private static readonly string[] AllowedProjects = ["OntologyPlayground.Domain"];

    /// <summary>Only abstraction packages: Application must never depend on SQLite, RDF, ASP.NET or other infrastructure.</summary>
    private static readonly string[] AllowedPackages =
    [
        "Microsoft.Extensions.DependencyInjection.Abstractions",
        "Microsoft.Extensions.Logging.Abstractions",
    ];

    [Fact]
    public void Application_assembly_references_only_Domain_abstractions_and_the_base_class_library() =>
        ArchitectureAssertions.NonFrameworkReferences(ApplicationAssembly.Assembly)
            .ShouldAllBe(name => AllowedProjects.Contains(name) || AllowedPackages.Contains(name));

    [Fact]
    public void Application_project_references_only_Domain() =>
        ArchitectureAssertions.DeclaredProjectReferences(ApplicationProject).ShouldBe(AllowedProjects);

    [Fact]
    public void Application_project_declares_only_abstraction_packages() =>
        ArchitectureAssertions.DeclaredPackageReferences(ApplicationProject).ShouldBe(AllowedPackages);
}
