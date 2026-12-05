import { useCallback, useEffect, useReducer, useRef } from 'react';
import { createSession, fetchOntology, fetchSchema } from '../api/client';
import { subscribeToPipelineEvents } from '../api/events';
import type { Ontology, PipelineEvent, Sample, Schema } from '../api/types';
import { initialPipelineState, pipelineReducer, type PipelineState } from './pipelineReducer';

export interface SessionState {
  sample: Sample | null;
  sessionId: string | null;
  pipeline: PipelineState | null;
  schema: Schema | null;
  ontology: Ontology | null;
  error: string | null;
  connectionLost: boolean;
}

type Action =
  | { type: 'start'; sample: Sample }
  | { type: 'created'; sessionId: string }
  | { type: 'event'; event: PipelineEvent }
  | { type: 'loaded'; schema: Schema; ontology: Ontology }
  | { type: 'error'; message: string }
  | { type: 'connectionLost' }
  | { type: 'reset' };

const emptyState: SessionState = {
  sample: null,
  sessionId: null,
  pipeline: null,
  schema: null,
  ontology: null,
  error: null,
  connectionLost: false,
};

export function sessionReducer(state: SessionState, action: Action): SessionState {
  switch (action.type) {
    case 'start':
      return { ...emptyState, sample: action.sample, pipeline: initialPipelineState() };
    case 'created':
      return { ...state, sessionId: action.sessionId };
    case 'event':
      return state.pipeline ? { ...state, pipeline: pipelineReducer(state.pipeline, action.event) } : state;
    case 'loaded':
      return { ...state, schema: action.schema, ontology: action.ontology };
    case 'error':
      return { ...state, error: action.message };
    case 'connectionLost':
      return state.pipeline?.status === 'running' ? { ...state, connectionLost: true } : state;
    case 'reset':
      return emptyState;
  }
}

function errorMessage(error: unknown): string {
  return error instanceof Error ? error.message : String(error);
}

/** Drives one Explore session: create → stream pipeline events → load schema and ontology. */
export function useSession() {
  const [state, dispatch] = useReducer(sessionReducer, emptyState);
  const teardown = useRef<(() => void) | null>(null);

  const stop = useCallback(() => {
    teardown.current?.();
    teardown.current = null;
  }, []);

  const start = useCallback(
    (sample: Sample) => {
      stop();
      dispatch({ type: 'start', sample });
      const controller = new AbortController();
      let unsubscribe: (() => void) | null = null;
      teardown.current = () => {
        controller.abort();
        unsubscribe?.();
      };

      const loadResults = async (sessionId: string) => {
        const [schema, ontology] = await Promise.all([
          fetchSchema(sessionId, controller.signal),
          fetchOntology(sessionId, controller.signal),
        ]);
        dispatch({ type: 'loaded', schema, ontology });
      };

      const run = async () => {
        const sessionId = await createSession(sample.id, controller.signal);
        dispatch({ type: 'created', sessionId });
        unsubscribe = subscribeToPipelineEvents(
          sessionId,
          (event) => {
            dispatch({ type: 'event', event });
            if (event.type === 'pipeline.completed') {
              loadResults(sessionId).catch((error: unknown) => {
                if (!controller.signal.aborted) dispatch({ type: 'error', message: errorMessage(error) });
              });
            }
          },
          () => {
            dispatch({ type: 'connectionLost' });
          },
        );
      };

      run().catch((error: unknown) => {
        if (!controller.signal.aborted) dispatch({ type: 'error', message: errorMessage(error) });
      });
    },
    [stop],
  );

  const reset = useCallback(() => {
    stop();
    dispatch({ type: 'reset' });
  }, [stop]);

  useEffect(() => stop, [stop]);

  return { state, start, reset };
}
