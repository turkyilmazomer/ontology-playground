namespace OntologyPlayground.Infrastructure.Semantics;

/// <summary>Ontology Playground's own annotation vocabulary (provenance and source mapping).</summary>
internal static class PlaygroundVocabulary
{
    public const string Prefix = "opg";
    public const string Namespace = "https://example.org/ontology-playground/vocab#";

    public const string SourceTable = Namespace + "sourceTable";
    public const string SourceColumn = Namespace + "sourceColumn";
    public const string SourceForeignKey = Namespace + "sourceForeignKey";
    public const string Provenance = Namespace + "provenance";
    public const string Confidence = Namespace + "confidence";
    public const string DomainScheme = Namespace + "domainScheme";
    public const string RangeScheme = Namespace + "rangeScheme";

    public static readonly string[] AnnotationProperties = [SourceTable, SourceColumn, SourceForeignKey, Provenance, Confidence];

    /// <summary>Declared only when the ontology contains enumerations (keeps direct-mapping output unchanged).</summary>
    public static readonly string[] SchemeAnnotationProperties = [DomainScheme, RangeScheme];
}
