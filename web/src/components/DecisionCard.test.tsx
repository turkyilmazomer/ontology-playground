import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';
import type { ItemReveal, StepItem } from '../api/guided';
import { DecisionCard } from './DecisionCard';

const none = { role: null, name: null, relationship: null };
const suggestedProvenance = { kind: 'suggested' as const, confidence: null, evidence: [{ kind: 'C1', description: 'Two foreign keys, no other columns.', value: null }], rationale: null };

const tableItem: StepItem = {
  targetId: 'PlaylistTrack',
  kind: 'table',
  status: 'pending',
  table: {
    name: 'PlaylistTrack', rowCount: 8715, role: 'concept', outgoing: ['PlaylistId → Playlist', 'TrackId → Track'], incoming: [],
    columns: [
      { name: 'PlaylistId', declaredType: 'INTEGER', primaryKey: true, foreignKey: true },
      { name: 'TrackId', declaredType: 'INTEGER', primaryKey: true, foreignKey: true },
    ],
  },
  relationship: null,
  answer: null,
  firstAnswerMatched: null,
  reveal: null,
};

const relationshipFacts = {
  kind: 'foreignKey' as const, fromTable: 'Employee', toTable: 'Employee', columns: ['ReportsTo'], fromLabel: 'Employee', toLabel: 'Employee',
  selfReference: true, targetIsEnumeration: false, inferred: false,
};

function revealed(reveal: Partial<ItemReveal>): ItemReveal {
  return {
    suggestion: { id: 's', step: 'classifyTables', targetId: 'PlaylistTrack', proposedValue: { ...none, role: 'linkTable' }, provenance: suggestedProvenance, rule: 'C1' },
    suggestionMatch: { isMatch: false, fields: [{ field: 'role', matched: false, missing: [], unexpected: [] }] },
    walkthrough: null,
    warnings: [],
    ...reveal,
  };
}

describe('DecisionCard', () => {
  it('shows facts and a form, but no suggestion, before the user decides', async () => {
    const onSubmit = vi.fn();
    const onSkip = vi.fn();
    render(<DecisionCard step="classifyTables" item={tableItem} editable busy={false} error={null} onSubmit={onSubmit} onSkip={onSkip} />);

    expect(screen.getByText('8,715 rows', { exact: false })).toBeInTheDocument();
    expect(screen.queryByText('Our suggestion')).not.toBeInTheDocument();

    await userEvent.click(screen.getByLabelText(/Link table/));
    await userEvent.click(screen.getByRole('button', { name: 'Submit my answer' }));
    await userEvent.click(screen.getByRole('button', { name: 'Show suggestion (skip)' }));

    expect(onSubmit).toHaveBeenCalledWith({ role: 'linkTable' });
    expect(onSkip).toHaveBeenCalledOnce();
  });

  it('reveals our suggestion, the walkthrough explanation and dropped-attribute warnings after deciding', () => {
    const item: StepItem = {
      ...tableItem,
      status: 'decided',
      answer: { ...none, role: 'concept' },
      firstAnswerMatched: false,
      reveal: revealed({
        walkthrough: {
          available: true, expected: { ...none, role: 'linkTable' }, explanation: 'Only two foreign keys.', assumptions: [],
          match: { isMatch: false, fields: [{ field: 'role', matched: false, missing: [], unexpected: [] }] },
        },
        warnings: [{ kind: 'droppedAttributes', columns: ['Quantity'] }],
      }),
    };

    render(<DecisionCard step="classifyTables" item={item} editable busy={false} error={null} onSubmit={vi.fn()} onSkip={vi.fn()} />);

    expect(screen.getByText('Our suggestion')).toBeInTheDocument();
    expect(screen.getByText('Two foreign keys, no other columns.', { exact: false })).toBeInTheDocument();
    expect(screen.getByText('Only two foreign keys.')).toBeInTheDocument();
    expect(screen.getByRole('alert')).toHaveTextContent('Quantity will be dropped');
    expect(screen.getByRole('button', { name: 'Update my answer' })).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Show suggestion (skip)' })).not.toBeInTheDocument();
  });

  it('says what is missing when the indirect chain was not chosen', () => {
    const item: StepItem = {
      targetId: 'Employee.ReportsTo',
      kind: 'foreignKey',
      status: 'decided',
      table: null,
      relationship: relationshipFacts,
      answer: { ...none, relationship: { name: 'reportsTo', direction: 'forward', characteristics: ['functional'], inferChain: false, inverse: null } },
      firstAnswerMatched: false,
      reveal: revealed({
        walkthrough: {
          available: true,
          expected: { ...none, relationship: { name: 'reportsTo', direction: 'forward', characteristics: ['functional'], inferChain: true, inverse: null } },
          explanation: 'Keep the direct manager and add a chain.',
          assumptions: [],
          match: {
            isMatch: false,
            fields: [
              { field: 'name', matched: true, missing: [], unexpected: [] },
              { field: 'direction', matched: true, missing: [], unexpected: [] },
              { field: 'characteristics', matched: false, missing: ['InferChain'], unexpected: [] },
            ],
          },
        },
      }),
    };

    render(<DecisionCard step="defineRelationships" item={item} editable busy={false} error={null} onSubmit={vi.fn()} onSkip={vi.fn()} />);

    expect(screen.getByText('Characteristics: Expected: Also infer indirect chain')).toBeInTheDocument();
    expect(screen.getByLabelText('Also infer indirect chain')).not.toBeChecked();
  });

  it('shows the no-note message and assumption notes on diverging paths', () => {
    const noNote: StepItem = {
      ...tableItem,
      status: 'decided',
      answer: { ...none, role: 'concept' },
      reveal: revealed({ walkthrough: { available: false, expected: null, explanation: null, match: null, assumptions: [] } }),
    };
    const { rerender } = render(<DecisionCard step="classifyTables" item={noNote} editable busy={false} error={null} onSubmit={vi.fn()} onSkip={vi.fn()} />);
    expect(screen.getByText('Your earlier choice differs from the walkthrough, so there is no note for this item.')).toBeInTheDocument();

    const assumed: StepItem = {
      ...noNote,
      reveal: revealed({
        walkthrough: {
          available: true, expected: { ...none, role: 'concept' }, explanation: 'Use the business word.',
          match: { isMatch: true, fields: [{ field: 'role', matched: true, missing: [], unexpected: [] }] },
          assumptions: [{ step: 'nameConcepts', targetId: 'MediaType', expected: 'File Format', actual: 'Media Type' }],
        },
      }),
    };
    rerender(<DecisionCard step="classifyTables" item={assumed} editable busy={false} error={null} onSubmit={vi.fn()} onSkip={vi.fn()} />);
    expect(screen.getByText('This note assumes MediaType is labelled “File Format”; you chose “Media Type”.')).toBeInTheDocument();
  });

  it('is read-only in a completed step', () => {
    render(<DecisionCard step="classifyTables" item={tableItem} editable={false} busy={false} error={null} onSubmit={vi.fn()} onSkip={vi.fn()} />);

    expect(screen.getByLabelText(/Concept/)).toBeDisabled();
    expect(screen.queryByRole('button', { name: 'Show suggestion (skip)' })).not.toBeInTheDocument();
  });
});
