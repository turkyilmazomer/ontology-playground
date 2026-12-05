using System.Runtime.CompilerServices;
using EmptyFiles;

namespace OntologyPlayground.Infrastructure.Tests;

public static class ModuleInitializer
{
    /// <summary>
    /// Stores Verify snapshots in Snapshots/ next to the project (committed; *.received.* files are ignored)
    /// and registers Turtle as a text format so snapshot diffs are readable.
    /// </summary>
    [ModuleInitializer]
    public static void Initialize()
    {
        FileExtensions.AddTextExtension("ttl");
        Verifier.DerivePathInfo((_, projectDirectory, type, method) =>
            new PathInfo(Path.Combine(projectDirectory, "Snapshots"), type.Name, method.Name));
    }
}
