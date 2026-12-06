import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { afterEach, describe, expect, it, vi } from 'vitest';
import type { KnowledgeGraphState, QualityReport } from '../api/knowledgeGraph';
import { KnowledgeGraphPanel } from './KnowledgeGraphPanel';

function state(partial: Partial<KnowledgeGraphState>): KnowledgeGraphState {
  return {
    status: 'completed', stages: [], ontologyTriples: 800, assertedTriples: 79151, inferredTriples: 8727, totalTriples: 88678,
    limit: 200000, limitReached: false, limitStage: null, message: null, ...partial,
  };
}

const quality: QualityReport = {
  shapes: 13, constraints: 120, violations: 0, warnings: 21, partialGraph: false,
  groups: [{
    constraintId: 'Orders.08', severity: 'warning', source: 'profileUsuallyFilled', inferredFromData: true, classId: 'Orders', classLabel: 'Order',
    table: 'Orders', column: 'ShippedDate', path: 'Orders.ShippedDate', filledShare: 0.975, count: 21,
    rows: Array.from({ length: 12 }, (_, index) => ({ key: String(11000 + index), value: null })), note: 'These orders have not been shipped yet.',
  }],
};

afterEach(() => {
  vi.unstubAllGlobals();
});

describe('KnowledgeGraphPanel', () => {
  it('shows build progress, failures and the limit', () => {
    const { rerender } = render(<KnowledgeGraphPanel sessionId="s" state={state({ status: 'notStarted' })} quality={null} error={null} />);
    expect(screen.getByText(/once step 3 is completed/)).toBeInTheDocument();

    rerender(<KnowledgeGraphPanel sessionId="s" state={state({ status: 'running', stages: [{ stage: 'mapping', counts: {} }] })} quality={null} error={null} />);
    expect(screen.getByText('Building the knowledge graph: 1 of 5 stages…')).toBeInTheDocument();

    rerender(<KnowledgeGraphPanel sessionId="s" state={state({ status: 'failed', message: 'The knowledge graph could not be built.' })} quality={null} error="Offline" />);
    expect(screen.getAllByRole('alert').map((alert) => alert.textContent)).toEqual(['Offline', 'The knowledge graph could not be built.']);

    rerender(<KnowledgeGraphPanel sessionId="s" state={state({ limitReached: true, message: 'Some inferences are missing.' })} quality={null} error={null} />);
    expect(screen.getByText(/79,151 materialized \+ 8,727 inferred/)).toBeInTheDocument();
    expect(screen.getByRole('alert')).toHaveTextContent('Some inferences are missing.');
  });

  it('labels rules inferred from data and shows the walkthrough note and the rows', async () => {
    render(<KnowledgeGraphPanel sessionId="s" state={state({})} quality={quality} error={null} />);

    expect(screen.getByText('Violations: 0 · Warnings: 21 · Constraints checked: 120')).toBeInTheDocument();
    expect(screen.getByRole('heading', { name: 'Inferred from data' })).toBeInTheDocument();
    expect(screen.queryByRole('heading', { name: 'Declared rules' })).not.toBeInTheDocument();
    expect(screen.getByText('This rule was inferred from 95% of the data; missing values may have a real meaning.')).toBeInTheDocument();
    expect(screen.getByText('Usually filled (97.5% of rows) but empty here.')).toBeInTheDocument();
    expect(screen.getByText('These orders have not been shipped yet.')).toBeInTheDocument();
    await userEvent.click(screen.getByText('Rows in Orders'));
    expect(screen.getByText('and 11 more')).toBeInTheDocument();
  });

  it('opens a pipeline artifact', async () => {
    vi.stubGlobal('fetch', vi.fn().mockResolvedValue(new Response('map:Employee a rr:TriplesMap.', { status: 200 })));
    render(<KnowledgeGraphPanel sessionId="s" state={state({})} quality={{ ...quality, groups: [] }} error={null} />);

    expect(screen.getByText('No findings: the data satisfies every constraint.')).toBeInTheDocument();
    await userEvent.click(screen.getByRole('button', { name: 'mapping.ttl' }));

    expect(await screen.findByText('map:Employee a rr:TriplesMap.')).toBeInTheDocument();
    await userEvent.click(screen.getByRole('button', { name: 'Close' }));
    expect(screen.queryByRole('dialog')).not.toBeInTheDocument();
  });

  it('reports an artifact that cannot be loaded', async () => {
    vi.stubGlobal('fetch', vi.fn().mockResolvedValue(new Response(JSON.stringify({ title: 'Unknown artifact.' }), { status: 404 })));
    render(<KnowledgeGraphPanel sessionId="s" state={state({})} quality={null} error={null} />);

    await userEvent.click(screen.getByRole('button', { name: 'shapes.ttl' }));

    expect(await screen.findByRole('alert')).toHaveTextContent('Unknown artifact.');
  });
});
