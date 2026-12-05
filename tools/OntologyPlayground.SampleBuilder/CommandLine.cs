namespace OntologyPlayground.SampleBuilder;

internal sealed record CommandLine(string Name, string? RepositoryRoot, bool UpdateChecksum)
{
    public static bool TryParse(IReadOnlyList<string> args, out CommandLine command)
    {
        command = new CommandLine(string.Empty, null, false);
        if (args.Count == 0 || args[0].StartsWith('-'))
        {
            return false;
        }

        string? repository = null;
        var updateChecksum = false;
        var options = new Queue<string>(args.Skip(1));
        while (options.TryDequeue(out var option))
        {
            switch (option)
            {
                case "--update-checksum":
                    updateChecksum = true;
                    break;
                case "--repo" when options.TryDequeue(out var value):
                    repository = value;
                    break;
                default:
                    return false;
            }
        }

        command = new CommandLine(args[0], repository, updateChecksum);
        return true;
    }
}

internal static class ExitCodes
{
    public const int Success = 0;
    public const int Failure = 1;
    public const int Usage = 2;
}
