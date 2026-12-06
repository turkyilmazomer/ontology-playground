using Microsoft.Extensions.Logging.Abstractions;
using OntologyPlayground.Application.Guided;
using OntologyPlayground.Application.KnowledgeGraph;
using OntologyPlayground.Application.Pipeline;
using OntologyPlayground.Application.Ports;
using OntologyPlayground.Application.Sessions;
using OntologyPlayground.Application.Tests.Fakes;
using OntologyPlayground.Application.UseCases;
using OntologyPlayground.Domain.Guided;
using OntologyPlayground.Domain.Knowledge;
using OntologyPlayground.Domain.Mapping;
using OntologyPlayground.Domain.Ontology;
using OntologyPlayground.Domain.Schema;
using OntologyPlayground.Domain.Shapes;
using OntologyPlayground.Domain.Tests.Fixtures;

namespace OntologyPlayground.Application.Tests;

/// <summary>The knowledge graph build: stages, the triple limit at three points, failures, and the read use cases.</summary>
public sealed class KnowledgeGraphServiceTests
{
    private const string Base = "https://example.org/ontology-playground/chinook/";
    private readonly InMemorySessionStore _store = new();
    private readonly SessionId _sessionId = SessionId.New();
    private readonly FakeParts _parts = new();
    private static readonly IRuleCatalog Rules = new FakeRules();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Builds_every_stage_and_stores_the_results()
    {
        await StartAsync();

        await Service().BuildAsync(_sessionId, Token);

        var state = (KnowledgeGraphState)_store.Artifacts[(_sessionId, SessionArtifact.KnowledgeGraph)];
        state.Status.ShouldBe(KnowledgeGraphStatus.Completed);
        state.Stages.Select(stage => stage.Stage).ShouldBe(Enum.GetValues<KnowledgeGraphStage>());
        (state.OntologyTriples, state.AssertedTriples, state.InferredTriples, state.TotalTriples).ShouldBe((10L, 4L, 1L, 15L));
        state.LimitReached.ShouldBeFalse();
        _store.Artifacts[(_sessionId, SessionArtifact.Mapping)].ShouldBe("mapping");
        _store.Artifacts[(_sessionId, SessionArtifact.Shapes)].ShouldBe("shapes");
        ((QualityReport)_store.Artifacts[(_sessionId, SessionArtifact.Quality)]).Groups.ShouldBeEmpty();
        _store.Artifacts.ContainsKey((_sessionId, SessionArtifact.Instances)).ShouldBeTrue();
        _parts.Capacity.ShouldBe(KnowledgeGraphSettings.DefaultMaxTriples - 14);
    }

    [Fact]
    public async Task Does_not_materialize_when_the_estimate_is_above_the_limit()
    {
        await StartAsync();

        await Service(limit: 50).BuildAsync(_sessionId, Token);

        var state = (KnowledgeGraphState)_store.Artifacts[(_sessionId, SessionArtifact.KnowledgeGraph)];
        (state.Status, state.LimitReached, state.LimitStage).ShouldBe((KnowledgeGraphStatus.Completed, true, KnowledgeGraphStage.Materialization));
        state.Message.ShouldNotBeNull().ShouldContain("was not built");
        _parts.Materialized.ShouldBeFalse();
    }

    [Theory]
    [InlineData(true, false, KnowledgeGraphStage.Materialization)]
    [InlineData(false, true, KnowledgeGraphStage.Reasoning)]
    public async Task Reports_which_stage_the_limit_stopped(bool materializationTruncated, bool reasoningTruncated, KnowledgeGraphStage stage)
    {
        await StartAsync();
        _parts.MaterializationTruncated = materializationTruncated;
        _parts.ReasoningTruncated = reasoningTruncated;

        await Service().BuildAsync(_sessionId, Token);

        var state = (KnowledgeGraphState)_store.Artifacts[(_sessionId, SessionArtifact.KnowledgeGraph)];
        (state.LimitReached, state.LimitStage).ShouldBe((true, stage));
        ((QualityReport)_store.Artifacts[(_sessionId, SessionArtifact.Quality)]).PartialGraph.ShouldBeTrue();
    }

    [Fact]
    public async Task Stores_a_failure_instead_of_throwing()
    {
        await StartAsync();
        _parts.ReasonerFailure = new InvalidOperationException("boom");

        await Service().BuildAsync(_sessionId, Token);

        var state = (KnowledgeGraphState)_store.Artifacts[(_sessionId, SessionArtifact.KnowledgeGraph)];
        (state.Status, state.Message).ShouldBe((KnowledgeGraphStatus.Failed, "The knowledge graph could not be built. Please try again."));
    }

    [Fact]
    public async Task Does_nothing_before_step_three_is_completed()
    {
        await StartAsync(completed: [GuidedStepKind.ClassifyTables]);

        await Service().BuildAsync(_sessionId, Token);
        await Service().BuildAsync(SessionId.New(), Token);

        _store.Artifacts.ContainsKey((_sessionId, SessionArtifact.KnowledgeGraph)).ShouldBeFalse();
    }

    [Fact]
    public async Task The_status_is_queued_after_step_three_until_a_build_result_exists()
    {
        var status = new GetKnowledgeGraph(_store, KnowledgeGraphSettings.Default);
        (await status.ExecuteAsync(_sessionId, Token)).Outcome.ShouldBe(GuidedOutcome.SessionNotFound);
        await StartAsync(completed: [GuidedStepKind.ClassifyTables]);
        (await status.ExecuteAsync(_sessionId, Token)).Value!.Status.ShouldBe(KnowledgeGraphStatus.NotStarted);
        await _store.WriteArtifactAsync(_sessionId, SessionArtifact.Guided, Completed(), Token);
        (await status.ExecuteAsync(_sessionId, Token)).Value!.Status.ShouldBe(KnowledgeGraphStatus.Queued);

        await Service().BuildAsync(_sessionId, Token);

        (await status.ExecuteAsync(_sessionId, Token)).Value!.Status.ShouldBe(KnowledgeGraphStatus.Completed);
    }

    [Fact]
    public async Task The_quality_report_carries_the_walkthrough_notes()
    {
        await StartAsync();
        var group = new QualityGroup("Employee.03", ShapeSeverity.Warning, ConstraintSource.ProfileUsuallyFilled, true, "Employee", "Employee", "Employee", "Name", "Employee.Name", 0.98, 1, [new QualityRow("3", null)]);
        await _store.WriteArtifactAsync(_sessionId, SessionArtifact.Quality, new QualityReport(1, 3, [group], false), Token);
        var walkthrough = new Walkthrough("chinook", [], [new QualityNote("employee.name", "Names are optional here.")]);
        var quality = new GetQualityReport(_store, new FakeWalkthroughRepository(walkthrough));

        var report = (await quality.ExecuteAsync(_sessionId, Token)).Value!;

        report.Groups.Single().Note.ShouldBe("Names are optional here.");
        report.Warnings.ShouldBe(1);
        (await quality.ExecuteAsync(SessionId.New(), Token)).Outcome.ShouldBe(GuidedOutcome.SessionNotFound);
    }

    [Fact]
    public async Task Read_use_cases_are_not_ready_before_a_build()
    {
        await StartAsync();

        (await new GetQualityReport(_store, new FakeWalkthroughRepository(null)).ExecuteAsync(_sessionId, Token)).Message.ShouldBe("The knowledge graph is not built yet; it is built once step 3 is completed.");
        (await new GetInstances(_store).ExecuteAsync(_sessionId, "Employee", Token)).Outcome.ShouldBe(GuidedOutcome.NotReady);
        (await new ExplainInference(_store, Rules).ExecuteAsync(_sessionId, "x", Token)).Outcome.ShouldBe(GuidedOutcome.NotReady);
        (await new GetKnowledgeGraphArtifact(_store).ExecuteAsync(_sessionId, "mapping.ttl", Token)).Outcome.ShouldBe(GuidedOutcome.NotReady);
        (await new GetKnowledgeGraphArtifact(_store).ExecuteAsync(_sessionId, "secrets.txt", Token)).Message.ShouldBe("Unknown artifact.");
        (await new GetInstances(_store).ExecuteAsync(SessionId.New(), "Employee", Token)).Outcome.ShouldBe(GuidedOutcome.SessionNotFound);
        (await new ExplainInference(_store, Rules).ExecuteAsync(SessionId.New(), "x", Token)).Outcome.ShouldBe(GuidedOutcome.SessionNotFound);
        (await new GetKnowledgeGraphArtifact(_store).ExecuteAsync(SessionId.New(), "mapping.ttl", Token)).Outcome.ShouldBe(GuidedOutcome.SessionNotFound);
    }

    [Fact]
    public async Task After_a_build_the_artifacts_instances_and_explanations_can_be_read()
    {
        await StartAsync();
        await Service().BuildAsync(_sessionId, Token);
        var ontology = OntologyBuilder.Build(MusicSchema.Schema, Completed(), Base);
        await _store.WriteArtifactAsync(_sessionId, SessionArtifact.Ontology, ontology, Token);

        var artifact = await new GetKnowledgeGraphArtifact(_store).ExecuteAsync(_sessionId, "mapping.ttl", Token);
        var instances = await new GetInstances(_store).ExecuteAsync(_sessionId, "Employee", Token);
        var empty = await new GetInstances(_store).ExecuteAsync(_sessionId, "Nope", Token);
        var why = await new ExplainInference(_store, Rules).ExecuteAsync(_sessionId, _parts.Inference.Id, Token);
        var unknown = await new ExplainInference(_store, Rules).ExecuteAsync(_sessionId, "nope", Token);

        artifact.Value.ShouldBe("mapping");
        instances.Value!.Nodes.Count.ShouldBe(2);
        instances.Value.Edges.Select(edge => edge.Inferred).ShouldBe([false, true]);
        empty.Value!.Total.ShouldBe(0);
        unknown.Outcome.ShouldBe(GuidedOutcome.ItemNotFound);
        var view = why.Value!;
        view.Inference.RuleId.ShouldBe(InferenceRules.SubPropertyOf);
        view.Premises[0].Source.ShouldBe(new PremiseSource("Employee", "2", "ReportsTo"));
        view.Premises[1].Decision.ShouldBe(new DecisionReference(GuidedStepKind.DefineRelationships, "Employee.ReportsTo"));
        view.Labels[Base + "data/Employee/2"].ShouldBe("Nancy");
        view.Labels[Base + "Employee.reportsToChain"].ShouldBe("reportsToChain");
        view.RuleDefinition.ShouldBe("SELECT prp-spo1");
    }

    private KnowledgeGraphService Service(long limit = KnowledgeGraphSettings.DefaultMaxTriples) => new(
        _store,
        new KnowledgeGraphAdapters(_parts, _parts, _parts, _parts, _parts, new FakeSqlGuard()),
        new PipelineSettings(PipelineSettings.DefaultBaseIri),
        new KnowledgeGraphSettings(limit, TimeSpan.FromSeconds(5)),
        NullLogger<KnowledgeGraphService>.Instance);

    private static GuidedSessionState Completed() => new(
        GuidedStepKind.DefineMetrics,
        [GuidedStepKind.ClassifyTables, GuidedStepKind.NameConcepts, GuidedStepKind.DefineRelationships],
        [Answers.Decided(GuidedStepKind.DefineRelationships, "Employee.ReportsTo", Answers.Relationship("reportsTo", [PropertyCharacteristic.Functional], chain: true))]);

    private async Task StartAsync(GuidedStepKind[]? completed = null)
    {
        await _store.CreateFromSampleAsync(_sessionId, FakeSampleCatalog.Chinook, Token);
        var profiles = new[] { new TableProfile("Employee", 8, [new ColumnProfile("Name", 0, 8, null, null, [], ValuePattern.None)]) };
        await _store.WriteArtifactAsync(_sessionId, SessionArtifact.Schema, new SessionSchema(MusicSchema.Schema, profiles), Token);
        await _store.SetStatusAsync(_sessionId, SessionStatus.Completed, Token);
        var state = completed is null ? Completed() : new GuidedSessionState(completed[^1] + 1, completed, []);
        await _store.WriteArtifactAsync(_sessionId, SessionArtifact.Guided, state, Token);
    }

    /// <summary>Every knowledge graph port at once, with switches for truncation and failure.</summary>
    private sealed class FakeParts : IMappingGenerator, IShapeGenerator, IMaterializer, IReasoner, IShaclValidator
    {
        private static readonly GraphTriple Nancy = new(Base + "data/Employee/2", Base + "Employee.Name", GraphTerm.Literal("Nancy", RdfVocabulary.XsdString));
        private static readonly GraphTriple ReportsTo = new(Base + "data/Employee/2", Base + "Employee.reportsTo", GraphTerm.Iri(Base + "data/Employee/1"));
        private static readonly GraphTriple Axiom = new(Base + "Employee.reportsTo", RdfVocabulary.Rdfs + "subPropertyOf", GraphTerm.Iri(Base + "Employee.reportsToChain"));

        public bool MaterializationTruncated { get; set; }

        public bool ReasoningTruncated { get; set; }

        public Exception? ReasonerFailure { get; set; }

        public bool Materialized { get; private set; }

        public long Capacity { get; private set; }

        public InferredTriple Inference { get; } = new(
            new GraphTriple(Base + "data/Employee/2", Base + "Employee.reportsToChain", GraphTerm.Iri(Base + "data/Employee/1")),
            InferenceRules.SubPropertyOf,
            new Dictionary<string, string> { ["property"] = Base + "Employee.reportsToChain" },
            [new TriplePremise(ReportsTo, TripleOrigin.Asserted), new TriplePremise(Axiom, TripleOrigin.Ontology)],
            1);

        public string ToTurtle(MappingModel mapping) => "mapping";

        public string ToTurtle(ShapeModel shapes) => "shapes";

        public Task<MaterializationResult> MaterializeAsync(string databasePath, MappingModel mapping, long limit, CancellationToken cancellationToken)
        {
            Materialized = true;
            IReadOnlyList<GraphTriple> triples = MaterializationTruncated ? [ReportsTo, Nancy] : [ReportsTo, Nancy, Typed("1"), Typed("2")];
            return Task.FromResult(new MaterializationResult(triples, MaterializationTruncated));
        }

        public int CountOntologyTriples(OntologyModel ontology) => 10;

        public Task<ReasoningResult> ReasonAsync(OntologyModel ontology, IReadOnlyList<GraphTriple> asserted, long capacity, CancellationToken cancellationToken)
        {
            Capacity = capacity;
            return ReasonerFailure is null
                ? Task.FromResult(new ReasoningResult([Inference], 1, ReasoningTruncated))
                : Task.FromException<ReasoningResult>(ReasonerFailure);
        }

        private static GraphTriple Typed(string key) => new(Base + "data/Employee/" + key, RdfVocabulary.Type, GraphTerm.Iri(Base + "Employee"));

        public Task<ValidationOutcome> ValidateAsync(ShapeModel shapes, OntologyModel ontology, IReadOnlyList<GraphTriple> asserted, IReadOnlyList<InferredTriple> inferred, CancellationToken cancellationToken) =>
            Task.FromResult(new ValidationOutcome([], "report"));
    }

    private sealed class FakeRules : IRuleCatalog
    {
        public string? Definition(string ruleId) => $"SELECT {ruleId}";
    }
}
