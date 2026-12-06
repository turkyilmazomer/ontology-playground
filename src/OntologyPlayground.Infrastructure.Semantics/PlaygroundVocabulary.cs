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

    public const string Metric = Namespace + "Metric";
    public const string Expression = Namespace + "expression";
    public const string Grain = Namespace + "grain";
    public const string Format = Namespace + "format";
    public const string Value = Namespace + "value";
    public const string UsesProperty = Namespace + "usesProperty";
    public const string ConstraintId = Namespace + "constraintId";
    public const string ConstraintSource = Namespace + "constraintSource";
    public const string InferredFromData = Namespace + "inferredFromData";

    public static readonly string[] MetricProperties = [Expression, Grain, Format, Value, UsesProperty];

    public static readonly string[] AnnotationProperties = [SourceTable, SourceColumn, SourceForeignKey, Provenance, Confidence];

    /// <summary>Declared only when the ontology contains enumerations (keeps direct-mapping output unchanged).</summary>
    public static readonly string[] SchemeAnnotationProperties = [DomainScheme, RangeScheme];
}
