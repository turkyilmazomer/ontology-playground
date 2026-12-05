// Sample builder CLI. Commands (aero seed, precomputed outputs) arrive in M3.
const string Usage = """
    OntologyPlayground.SampleBuilder

    Usage:
      sample-builder <command>

    Commands are not implemented yet (planned for M3):
      seed-aero      Generate the synthetic aviation SQLite database.
      precompute     Write LLM suggestion outputs under samples/{db}/precomputed/.
    """;

Console.WriteLine(Usage);
return args.Length == 0 ? 0 : 1;
