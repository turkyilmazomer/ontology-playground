import { describe, expect, it } from 'vitest';
import type { PipelineEvent } from '../api/types';
import { initialPipelineState, pipelineReducer } from './pipelineReducer';

function event(sequence: number, partial: Partial<PipelineEvent>): PipelineEvent {
  return { sequence, type: 'stage.started', stage: null, timestamp: '2026-01-01T00:00:00Z', artifact: null, counts: null, message: null, ...partial };
}

describe('pipelineReducer', () => {
  it('starts with every stage pending', () => {
    const state = initialPipelineState();

    expect(state.status).toBe('running');
    expect(Object.values(state.stages).every((stage) => stage.status === 'pending')).toBe(true);
  });

  it('tracks a stage through started, artifact and completed', () => {
    let state = initialPipelineState();
    state = pipelineReducer(state, event(1, { type: 'stage.started', stage: 'schema' }));
    expect(state.stages.schema.status).toBe('running');

    state = pipelineReducer(state, event(2, { type: 'stage.artifact', stage: 'schema', artifact: 'schema', counts: { tables: 11 } }));
    state = pipelineReducer(state, event(3, { type: 'stage.completed', stage: 'schema' }));

    expect(state.stages.schema).toEqual({ status: 'completed', counts: { tables: 11 } });
    expect(state.lastSequence).toBe(3);
  });

  it('marks the run failed with the server message', () => {
    const state = pipelineReducer(
      initialPipelineState(),
      event(1, { type: 'stage.failed', stage: 'ingest', message: 'The file is not a SQLite database.' }),
    );

    expect(state.status).toBe('failed');
    expect(state.stages.ingest.status).toBe('failed');
    expect(state.error).toBe('The file is not a SQLite database.');
  });

  it('completes the run', () => {
    expect(pipelineReducer(initialPipelineState(), event(1, { type: 'pipeline.completed' })).status).toBe('completed');
  });

  it('ignores replayed events (for example after a reconnect)', () => {
    const once = pipelineReducer(initialPipelineState(), event(1, { type: 'stage.started', stage: 'ingest' }));
    const completed = pipelineReducer(once, event(2, { type: 'stage.completed', stage: 'ingest' }));

    expect(pipelineReducer(completed, event(1, { type: 'stage.started', stage: 'ingest' }))).toBe(completed);
  });
});
