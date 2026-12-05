import { render, screen } from '@testing-library/react';
import { describe, expect, it } from 'vitest';
import { initialPipelineState, pipelineReducer } from '../state/pipelineReducer';
import { PipelineProgress } from './PipelineProgress';

describe('PipelineProgress', () => {
  it('lists every stage with its status and artifact summary', () => {
    const state = pipelineReducer(
      pipelineReducer(initialPipelineState(), {
        sequence: 1, type: 'stage.artifact', stage: 'schema', timestamp: '', artifact: 'schema', counts: { tables: 11, declaredForeignKeys: 11 }, message: null,
      }),
      { sequence: 2, type: 'stage.completed', stage: 'schema', timestamp: '', artifact: null, counts: null, message: null },
    );

    render(<PipelineProgress pipeline={state} connectionLost={false} />);

    expect(screen.getAllByRole('listitem')).toHaveLength(6);
    expect(screen.getByText('11 tables · 11 declared FKs')).toBeInTheDocument();
    expect(screen.getByText('(done)', { exact: false })).toBeInTheDocument();
  });

  it('shows the failure message', () => {
    const failed = pipelineReducer(initialPipelineState(), {
      sequence: 1, type: 'stage.failed', stage: 'ingest', timestamp: '', artifact: null, counts: null, message: 'Too big.',
    });

    render(<PipelineProgress pipeline={failed} connectionLost={false} />);

    expect(screen.getByRole('alert')).toHaveTextContent('The pipeline failed: Too big.');
  });
});
