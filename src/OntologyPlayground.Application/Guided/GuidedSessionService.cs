using OntologyPlayground.Application.Pipeline;
using OntologyPlayground.Application.Ports;
using OntologyPlayground.Application.Sessions;
using OntologyPlayground.Application.Suggestions;
using OntologyPlayground.Domain;
using OntologyPlayground.Domain.Guided;
using OntologyPlayground.Domain.Ontology;
using OntologyPlayground.Domain.Suggestions;

namespace OntologyPlayground.Application.Guided;

/// <summary>Loads guided context, applies answers and keeps the ontology artifacts in step with the decisions.</summary>
public sealed class GuidedSessionService(
    ISessionStore store,
    SuggestionMerger suggestions,
    IWalkthroughRepository walkthroughs,
    IOntologyProjector projector,
    PipelineSettings settings,
    SessionLocks locks)
{
    private readonly StepViewBuilder _views = new(suggestions);

    /// <summary>Returns a step view.</summary>
    /// <param name="sessionId">The session.</param>
    /// <param name="step">The step.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The step view or a failure.</returns>
    public async Task<GuidedResult<StepView>> GetStepAsync(SessionId sessionId, GuidedStepKind step, CancellationToken cancellationToken)
    {
        var (outcome, context) = await LoadAsync(sessionId, cancellationToken);
        if (context is null)
        {
            return GuidedResult.Failure<StepView>(outcome);
        }

        var status = StepViewBuilder.StatusOf(context.State, step);
        return status is StepStatus.Locked or StepStatus.Unavailable
            ? GuidedResult.Failure<StepView>(GuidedOutcome.StepNotAvailable)
            : GuidedResult.Success(_views.BuildStep(context, step));
    }

    /// <summary>Records the user's answer for an item and returns the revealed item.</summary>
    /// <param name="sessionId">The session.</param>
    /// <param name="step">The step.</param>
    /// <param name="targetId">The item.</param>
    /// <param name="answer">The answer.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The item view with its suggestion and notes, or a failure.</returns>
    public Task<GuidedResult<StepItemView>> SubmitAsync(SessionId sessionId, GuidedStepKind step, string targetId, DecisionValue answer, CancellationToken cancellationToken) =>
        MutateItemAsync(sessionId, step, targetId, (context, item) =>
        {
            var error = AnswerValidator.Validate(step, item, answer, context.Schema.Schema);
            if (error is not null)
            {
                return (null, error);
            }

            var value = AnswerValidator.Normalize(answer);
            var pair = suggestions.Suggest(step, item, context.Schema.Schema, context.State, context.Llm);
            var accepted = DecisionMatcher.Match(step, value, pair.Rule.ProposedValue).IsMatch
                || (pair.Llm is not null && DecisionMatcher.Match(step, value, pair.Llm.ProposedValue).IsMatch);
            var kind = accepted ? ProvenanceKind.UserAccepted : ProvenanceKind.UserEdited;
            var existing = context.State.Find(step, targetId);
            var provenance = new Provenance(kind, null, [new Evidence("guided-decision", $"Decided by the user in step {step}.")], null);
            return (new Decision(step, targetId, value, existing?.FirstValue ?? value, existing?.Skipped ?? false, provenance), null);
        }, cancellationToken);

    /// <summary>Shows the suggestion without an answer: the item is marked skipped and the suggestion is applied.</summary>
    /// <param name="sessionId">The session.</param>
    /// <param name="step">The step.</param>
    /// <param name="targetId">The item.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The item view with its suggestion and notes, or a failure.</returns>
    public Task<GuidedResult<StepItemView>> RevealAsync(SessionId sessionId, GuidedStepKind step, string targetId, CancellationToken cancellationToken) =>
        MutateItemAsync(sessionId, step, targetId, (context, item) =>
        {
            if (context.State.Find(step, targetId) is not null)
            {
                return (null, null);
            }

            return (SkippedDecision(context, step, item), null);
        }, cancellationToken);

    /// <summary>Completes the current step when every item is answered or skipped.</summary>
    /// <param name="sessionId">The session.</param>
    /// <param name="step">The step.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The completed step's view, or a failure.</returns>
    public async Task<GuidedResult<StepView>> CompleteAsync(SessionId sessionId, GuidedStepKind step, CancellationToken cancellationToken)
    {
        using var gate = await locks.AcquireAsync(sessionId, cancellationToken);
        var (outcome, context) = await LoadAsync(sessionId, cancellationToken);
        if (context is null)
        {
            return GuidedResult.Failure<StepView>(outcome);
        }

        var stepOutcome = CheckCurrent(context.State, step);
        if (stepOutcome != GuidedOutcome.Ok)
        {
            return GuidedResult.Failure<StepView>(stepOutcome);
        }

        var remaining = GuidedItemCatalog.ItemsFor(step, context.Schema.Schema, context.State)
            .Count(item => context.State.Find(step, item.TargetId) is null);
        if (remaining > 0)
        {
            return GuidedResult.Failure<StepView>(GuidedOutcome.StepIncomplete, $"{remaining} item(s) still need an answer.");
        }

        var completed = context with { State = context.State.CompleteCurrentStep() };
        await SaveAsync(completed, cancellationToken);
        return GuidedResult.Success(_views.BuildStep(completed, step));
    }

    /// <summary>Returns the overview used to resume a session (starting the guided flow once the pipeline completed).</summary>
    /// <param name="sessionId">The session.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The overview, or a failure.</returns>
    public async Task<GuidedResult<SessionOverview>> GetOverviewAsync(SessionId sessionId, CancellationToken cancellationToken)
    {
        var workspace = await store.FindAsync(sessionId, cancellationToken);
        if (workspace is null)
        {
            return GuidedResult.Failure<SessionOverview>(GuidedOutcome.SessionNotFound);
        }

        var hasWalkthrough = workspace.SampleId is not null && walkthroughs.Find(workspace.SampleId) is not null;
        GuidedSessionState? state = null;
        if (workspace.Status == SessionStatus.Completed)
        {
            state = await store.ReadArtifactAsync<GuidedSessionState>(sessionId, SessionArtifact.Guided, cancellationToken) ?? GuidedSessionState.Start();
        }

        var steps = Enum.GetValues<GuidedStepKind>()
            .Select(step => new StepSummary(step, state is null ? StepStatus.Locked : StepViewBuilder.StatusOf(state, step)))
            .ToList();
        return GuidedResult.Success(new SessionOverview(sessionId.Value, workspace.SampleId, workspace.Status, hasWalkthrough, state?.CurrentStep, steps));
    }

    private async Task<GuidedResult<StepItemView>> MutateItemAsync(
        SessionId sessionId,
        GuidedStepKind step,
        string targetId,
        Func<GuidedContext, GuidedItem, (Decision? Decision, string? Error)> decide,
        CancellationToken cancellationToken)
    {
        using var gate = await locks.AcquireAsync(sessionId, cancellationToken);
        var (outcome, context) = await LoadAsync(sessionId, cancellationToken);
        if (context is null)
        {
            return GuidedResult.Failure<StepItemView>(outcome);
        }

        var stepOutcome = CheckCurrent(context.State, step);
        if (stepOutcome != GuidedOutcome.Ok)
        {
            return GuidedResult.Failure<StepItemView>(stepOutcome);
        }

        var item = GuidedItemCatalog.ItemsFor(step, context.Schema.Schema, context.State)
            .FirstOrDefault(candidate => string.Equals(candidate.TargetId, targetId, StringComparison.Ordinal));
        if (item is null)
        {
            return GuidedResult.Failure<StepItemView>(GuidedOutcome.ItemNotFound);
        }

        var (decision, error) = decide(context, item);
        if (error is not null)
        {
            return GuidedResult.Failure<StepItemView>(GuidedOutcome.InvalidAnswer, error);
        }

        if (decision is not null)
        {
            context = context with { State = context.State.WithDecision(decision) };
            await SaveAsync(context, cancellationToken);
        }

        return GuidedResult.Success(_views.BuildItem(context, step, item));
    }

    /// <summary>
    /// Auto mode: answers every remaining item of the available steps with the suggestion the policy applies (as if
    /// "show suggestion" were used) and completes each step.
    /// </summary>
    /// <param name="sessionId">The session.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The overview after Auto mode, or a failure.</returns>
    public async Task<GuidedResult<SessionOverview>> AutoAsync(SessionId sessionId, CancellationToken cancellationToken)
    {
        using (await locks.AcquireAsync(sessionId, cancellationToken))
        {
            var (outcome, loaded) = await LoadAsync(sessionId, cancellationToken);
            if (loaded is null)
            {
                return GuidedResult.Failure<SessionOverview>(outcome);
            }

            var context = loaded;
            while (GuidedSessionState.AvailableSteps.Contains(context.State.CurrentStep))
            {
                var step = context.State.CurrentStep;
                foreach (var item in GuidedItemCatalog.ItemsFor(step, context.Schema.Schema, context.State).Where(item => context.State.Find(step, item.TargetId) is null))
                {
                    context = context with { State = context.State.WithDecision(SkippedDecision(context, step, item)) };
                }

                context = context with { State = context.State.CompleteCurrentStep() };
            }

            await SaveAsync(context, cancellationToken);
        }

        return await GetOverviewAsync(sessionId, cancellationToken);
    }

    /// <summary>Rebuilds the ontology artifacts from the current schema, suggestions and decisions.</summary>
    /// <param name="sessionId">The session.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task that completes when the ontology is stored.</returns>
    public async Task RebuildAsync(SessionId sessionId, CancellationToken cancellationToken)
    {
        using (await locks.AcquireAsync(sessionId, cancellationToken))
        {
            var (_, context) = await LoadAsync(sessionId, cancellationToken);
            if (context is not null)
            {
                await SaveAsync(context, cancellationToken);
            }
        }
    }

    private Decision SkippedDecision(GuidedContext context, GuidedStepKind step, GuidedItem item)
    {
        var applied = suggestions.Suggest(step, item, context.Schema.Schema, context.State, context.Llm);
        var rationale = applied.AppliedSource == SuggestionSource.Llm
            ? "AI suggestion applied without user review."
            : "Rule suggestion applied without user review.";
        var provenance = applied.Applied.Provenance with { Rationale = rationale };
        return new Decision(step, item.TargetId, applied.Applied.ProposedValue, applied.Applied.ProposedValue, true, provenance);
    }

    private static GuidedOutcome CheckCurrent(GuidedSessionState state, GuidedStepKind step) => StepViewBuilder.StatusOf(state, step) switch
    {
        StepStatus.Current => GuidedOutcome.Ok,
        StepStatus.Completed => GuidedOutcome.StepReadOnly,
        _ => GuidedOutcome.StepNotAvailable,
    };

    private async Task<(GuidedOutcome Outcome, GuidedContext? Context)> LoadAsync(SessionId sessionId, CancellationToken cancellationToken)
    {
        var workspace = await store.FindAsync(sessionId, cancellationToken);
        if (workspace is null)
        {
            return (GuidedOutcome.SessionNotFound, null);
        }

        var schema = workspace.Status == SessionStatus.Completed
            ? await store.ReadArtifactAsync<SessionSchema>(sessionId, SessionArtifact.Schema, cancellationToken)
            : null;
        if (schema is null)
        {
            return (GuidedOutcome.NotReady, null);
        }

        var state = await store.ReadArtifactAsync<GuidedSessionState>(sessionId, SessionArtifact.Guided, cancellationToken) ?? GuidedSessionState.Start();
        var walkthrough = workspace.SampleId is null ? null : walkthroughs.Find(workspace.SampleId);
        var llm = await store.ReadArtifactAsync<LlmSuggestionSet>(sessionId, SessionArtifact.Suggestions, cancellationToken);
        return (GuidedOutcome.Ok, new GuidedContext(workspace, schema, state, walkthrough, llm));
    }

    private async Task SaveAsync(GuidedContext context, CancellationToken cancellationToken)
    {
        var sessionId = context.Workspace.Id;
        var ontology = OntologyBuilder.Build(context.Schema.Schema, context.State, settings.NamespaceFor(context.Workspace.SampleId ?? sessionId.Value));
        await store.WriteArtifactAsync(sessionId, SessionArtifact.Guided, context.State, cancellationToken);
        await store.WriteArtifactAsync(sessionId, SessionArtifact.Ontology, ontology, cancellationToken);
        await store.WriteTextArtifactAsync(sessionId, SessionArtifact.OntologyTurtle, projector.ToTurtle(ontology), cancellationToken);
    }
}
