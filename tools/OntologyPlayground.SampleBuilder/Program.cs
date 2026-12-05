using Microsoft.Data.Sqlite;
using OntologyPlayground.SampleBuilder;

const string Usage = """
    OntologyPlayground.SampleBuilder

    Usage:
      sample-builder <command> [--repo <path>] [--update-checksum]

    Commands:
      build-northwind   Build samples/northwind/db.sqlite from the vendored create.sql and verify its SHA-256.
      fetch-chinook     Download the pinned Chinook release asset to samples/chinook/db.sqlite and verify its SHA-256.
      verify-samples    Verify every committed sample database against its .sha256 file.

    Options:
      --repo <path>       Repository root (default: nearest parent containing OntologyPlayground.slnx).
      --update-checksum   Write the computed checksum instead of failing on mismatch (use deliberately).
    """;

using var cancellation = new CancellationTokenSource();
Console.CancelKeyPress += (_, eventArgs) =>
{
    eventArgs.Cancel = true;
    cancellation.Cancel();
};

if (!CommandLine.TryParse(args, out var command))
{
    Console.WriteLine(Usage);
    return ExitCodes.Usage;
}

try
{
    var repository = RepositoryLocator.Resolve(command.RepositoryRoot);
    return command.Name switch
    {
        "build-northwind" => await NorthwindBuilder.RunAsync(repository, command.UpdateChecksum, cancellation.Token),
        "fetch-chinook" => await ChinookFetcher.RunAsync(repository, command.UpdateChecksum, cancellation.Token),
        "verify-samples" => await SampleVerifier.RunAsync(repository, cancellation.Token),
        _ => PrintUsage(Usage),
    };
}
catch (Exception exception) when (exception is InvalidOperationException or SqliteException or HttpRequestException or IOException)
{
    await Console.Error.WriteLineAsync($"error: {exception.Message}");
    return ExitCodes.Failure;
}

static int PrintUsage(string usage)
{
    Console.WriteLine(usage);
    return ExitCodes.Usage;
}
