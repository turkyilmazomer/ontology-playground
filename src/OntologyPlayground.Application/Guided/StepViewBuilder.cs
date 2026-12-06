using OntologyPlayground.Application.Suggestions;
using OntologyPlayground.Domain.Guided;
using OntologyPlayground.Domain.Guided.Rules;
using OntologyPlayground.Domain.Ontology;
using OntologyPlayground.Domain.Schema;

namespace OntologyPlayground.Application.Guided;

/// <summary>Builds step and item views: facts always, suggestion and notes only once an item is answered or skipped.</summary>
internal sealed class StepViewBuilder(SuggestionMerger suggestions)
{
    public static StepStatus StatusOf(GuidedSessionState state, GuidedStepKind step)
    {
        if (!GuidedSessionState.AvailableSteps.Contains(step))
        {
            return StepStatus.Unavailable;
        }

        if (state.IsCompleted(step))
        {
            return StepStatus.Completed;
        }

        return state.CurrentStep == step ? StepStatus.Current : StepStatus.Locked;
    }

    public StepView BuildStep(GuidedContext context, GuidedStepKind step)
    {
        var items = GuidedItemCatalog.ItemsFor(step, context.Schema.Schema, context.State)
            .Select(item => BuildItem(context, step, item))
            .ToList();
        var counter = new StepCounter(
            context.Walkthrough is null ? CounterBasis.Suggestion : CounterBasis.Walkthrough,
            items.Count(item => item.FirstAnswerMatched == true),
            items.Count(item => item.FirstAnswerMatched is not null),
            items.Count(item => item.Status == ItemStatus.Skipped),
            items.Count(item => item.Status != ItemStatus.Pending),
            items.Count);
        return new StepView(step, StatusOf(context.State, step), context.Walkthrough?.StepOf(step)?.Intro, counter, items);
    }

    public StepItemView BuildItem(GuidedContext context, GuidedStepKind step, GuidedItem item)
    {
        var schema = context.Schema.Schema;
        var state = context.State;
        var decision = state.Find(step, item.TargetId);
        var table = item.Kind == GuidedItemKind.ForeignKey ? null : TableFactsOf(schema, state, item.Table!);
        var relationship = step == GuidedStepKind.DefineRelationships ? RelationshipFactsOf(state, item) : null;
        if (decision is null)
        {
            return new StepItemView(item.TargetId, item.Kind, ItemStatus.Pending, table, relationship, null, null, null);
        }

        var (reveal, firstMatched) = Reveal(context, step, item, decision);
        var status = decision.Skipped ? ItemStatus.Skipped : ItemStatus.Decided;
        return new StepItemView(item.TargetId, item.Kind, status, table, relationship, decision.Value, firstMatched, reveal);
    }

    private (ItemReveal Reveal, bool? FirstMatched) Reveal(GuidedContext context, GuidedStepKind step, GuidedItem item, Decision decision)
    {
        var pair = suggestions.Suggest(step, item, context.Schema.Schema, context.State, context.Llm);
        var walkthroughItem = context.Walkthrough?.Find(step, item.TargetId);
        var reveal = new ItemReveal(
            pair.Rule,
            DecisionMatcher.Match(step, decision.Value, pair.Rule.ProposedValue),
            context.Walkthrough is null ? null : NoteOf(step, decision, walkthroughItem, context.State),
            WarningsOf(context.Schema.Schema, step, item, decision),
            pair.Llm,
            pair.Llm is null ? null : DecisionMatcher.Match(step, decision.Value, pair.Llm.ProposedValue),
            pair.AppliedSource);
        var expected = context.Walkthrough is null ? pair.Applied.ProposedValue : walkthroughItem?.Expected;
        bool? firstMatched = decision.Skipped || expected is null ? null : DecisionMatcher.Match(step, decision.FirstValue, expected).IsMatch;
        return (reveal, firstMatched);
    }

    private static WalkthroughNote NoteOf(GuidedStepKind step, Decision decision, WalkthroughItem? item, GuidedSessionState state)
    {
        if (item is null)
        {
            return new WalkthroughNote(false, null, null, null, []);
        }

        var assumptions = item.DependsOn
            .Select(assumption => (Assumption: assumption, Actual: assumption.Violation(state)))
            .Where(check => check.Actual is not null)
            .Select(check => new AssumptionNote(
                check.Assumption.Step,
                check.Assumption.TargetId,
                check.Assumption.Role?.ToString() ?? check.Assumption.Label ?? string.Empty,
                check.Actual!))
            .ToList();
        return new WalkthroughNote(true, item.Expected, item.Explanation, DecisionMatcher.Match(step, decision.Value, item.Expected), assumptions);
    }

    private static List<ItemWarning> WarningsOf(SchemaModel schema, GuidedStepKind step, GuidedItem item, Decision decision)
    {
        if (step != GuidedStepKind.ClassifyTables || decision.Value.Role != TableRole.LinkTable)
        {
            return [];
        }

        var keyColumns = GuidedItemCatalog.LinkKeys(schema, item.Table!).SelectMany(key => key.FromColumns).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var dropped = item.Table!.Columns.Select(column => column.Name).Where(column => !keyColumns.Contains(column)).ToList();
        return dropped.Count == 0 ? [] : [new ItemWarning("droppedAttributes", dropped)];
    }

    private static TableFacts TableFactsOf(SchemaModel schema, GuidedSessionState state, TableInfo table)
    {
        var outgoing = schema.ForeignKeys.Where(foreignKey => Same(foreignKey.FromTable, table.Name)).ToList();
        var foreignKeyColumns = outgoing.SelectMany(foreignKey => foreignKey.FromColumns).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return new TableFacts(
            table.Name,
            table.RowCount,
            [.. table.Columns.Select(column => new ColumnFacts(column.Name, column.DeclaredType, column.IsPrimaryKey, foreignKeyColumns.Contains(column.Name)))],
            [.. outgoing.Select(foreignKey => $"{string.Join(", ", foreignKey.FromColumns)} → {foreignKey.ToTable}")],
            [.. schema.ForeignKeys.Where(foreignKey => Same(foreignKey.ToTable, table.Name)).Select(GuidedItemCatalog.ForeignKeyTarget)],
            state.RoleOf(table.Name));
    }

    private static RelationshipFacts RelationshipFactsOf(GuidedSessionState state, GuidedItem item)
    {
        var (from, to, columns, inferred) = item.Kind == GuidedItemKind.LinkTable
            ? (item.LinkKeys[0].ToTable, item.LinkKeys[1].ToTable, item.LinkKeys.SelectMany(key => key.FromColumns).ToList(), false)
            : (item.ForeignKey!.FromTable, item.ForeignKey.ToTable, item.ForeignKey.FromColumns.ToList(), item.ForeignKey.IsInferred);
        return new RelationshipFacts(
            item.Kind,
            from,
            to,
            columns,
            LabelOf(state, from),
            LabelOf(state, to),
            Same(from, to),
            state.RoleOf(to) == TableRole.Enumeration,
            inferred);
    }

    private static string LabelOf(GuidedSessionState state, string table) => state.NameOf(table)?.Label ?? NamingRules.Label(table);

    private static bool Same(string left, string right) => string.Equals(left, right, StringComparison.OrdinalIgnoreCase);
}
