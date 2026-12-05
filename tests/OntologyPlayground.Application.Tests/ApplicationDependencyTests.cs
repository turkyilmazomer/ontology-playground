using OntologyPlayground.Tests.Shared;

namespace OntologyPlayground.Application.Tests;

public sealed class ApplicationDependencyTests
{
    private const string ApplicationProject = "src/OntologyPlayground.Application/OntologyPlayground.Application.csproj";
    private static readonly string[] AllowedProjects = ["OntologyPlayground.Domain"];

    [Fact]
    public void Application_assembly_references_only_Domain_and_the_base_class_library() =>
        ArchitectureAssertions.NonFrameworkReferences(ApplicationAssembly.Assembly)
            .ShouldAllBe(name => AllowedProjects.Contains(name));

    [Fact]
    public void Application_project_references_only_Domain() =>
        ArchitectureAssertions.DeclaredProjectReferences(ApplicationProject).ShouldBe(AllowedProjects);
}
