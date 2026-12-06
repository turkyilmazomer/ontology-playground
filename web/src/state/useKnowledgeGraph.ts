import { useCallback, useEffect, useState } from 'react';
import { fetchKnowledgeGraph, fetchQuality, type KnowledgeGraphState, type QualityReport } from '../api/knowledgeGraph';

/** How often the status is polled while a build is queued or running. */
export const pollIntervalMs = 1500;

function messageOf(error: unknown): string {
  return error instanceof Error ? error.message : String(error);
}

/**
 * Knowledge graph status and quality report for a session. Polls while the build is queued or running; loads the
 * quality report once it completed. <paramref name="trigger"/> changes (for example the current step) restart polling.
 */
export function useKnowledgeGraph(sessionId: string | null, trigger: unknown) {
  const [loaded, setLoaded] = useState<{ sessionId: string; state: KnowledgeGraphState; quality: QualityReport | null } | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [tick, setTick] = useState(0);

  useEffect(() => {
    if (!sessionId) return;
    const controller = new AbortController();
    let timer: ReturnType<typeof setTimeout> | undefined;
    const load = async () => {
      try {
        const state = await fetchKnowledgeGraph(sessionId, controller.signal);
        const quality = state.status === 'completed' ? await fetchQuality(sessionId, controller.signal).catch(() => null) : null;
        setLoaded({ sessionId, state, quality });
        setError(null);
        if (state.status === 'queued' || state.status === 'running') timer = setTimeout(() => void load(), pollIntervalMs);
      } catch (reason: unknown) {
        if (!controller.signal.aborted) setError(messageOf(reason));
      }
    };
    void load();
    return () => {
      controller.abort();
      clearTimeout(timer);
    };
  }, [sessionId, trigger, tick]);

  const reload = useCallback(() => {
    setTick((value) => value + 1);
  }, []);

  const current = sessionId && loaded?.sessionId === sessionId ? loaded : null;
  return { state: current?.state ?? null, quality: current?.quality ?? null, error, reload };
}
