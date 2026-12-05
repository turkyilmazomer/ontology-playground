import { pipelineStages, type PipelineEvent, type PipelineStage } from '../api/types';

export type StageStatus = 'pending' | 'running' | 'completed' | 'failed';

export interface StageState {
  status: StageStatus;
  counts: Record<string, number>;
}

export type RunStatus = 'running' | 'completed' | 'failed';

export interface PipelineState {
  status: RunStatus;
  lastSequence: number;
  stages: Record<PipelineStage, StageState>;
  error: string | null;
}

export function initialPipelineState(): PipelineState {
  const stages = Object.fromEntries(
    pipelineStages.map((stage) => [stage, { status: 'pending', counts: {} } satisfies StageState]),
  ) as Record<PipelineStage, StageState>;
  return { status: 'running', lastSequence: 0, stages, error: null };
}

/** State for a run that finished before this page loaded (resumed session); counts are not replayed. */
export function completedPipelineState(): PipelineState {
  const state = initialPipelineState();
  const stages = Object.fromEntries(
    pipelineStages.map((stage) => [stage, { status: 'completed', counts: {} } satisfies StageState]),
  ) as Record<PipelineStage, StageState>;
  return { ...state, status: 'completed', stages };
}

function updateStage(state: PipelineState, stage: PipelineStage, update: Partial<StageState>): PipelineState {
  return { ...state, stages: { ...state.stages, [stage]: { ...state.stages[stage], ...update } } };
}

/**
 * Applies one pipeline event. Events at or below the last seen sequence are ignored,
 * so a replayed stream (for example after an EventSource reconnect) is harmless.
 */
export function pipelineReducer(state: PipelineState, event: PipelineEvent): PipelineState {
  if (event.sequence <= state.lastSequence) {
    return state;
  }
  const next = { ...state, lastSequence: event.sequence };
  const stage = event.stage;

  switch (event.type) {
    case 'stage.started':
      return stage ? updateStage(next, stage, { status: 'running' }) : next;
    case 'stage.artifact':
      return stage ? updateStage(next, stage, { counts: event.counts ?? {} }) : next;
    case 'stage.completed':
      return stage ? updateStage(next, stage, { status: 'completed' }) : next;
    case 'stage.failed': {
      const failed = { ...next, status: 'failed' as const, error: event.message };
      return stage ? updateStage(failed, stage, { status: 'failed' }) : failed;
    }
    case 'pipeline.completed':
      return { ...next, status: 'completed' };
  }
}
