import { useEffect, useState } from 'react';
import { fetchInstances, fetchWhy, type InstanceGraph, type Why } from '../api/knowledgeGraph';

function messageOf(error: unknown): string {
  return error instanceof Error ? error.message : String(error);
}

/** Individuals of the selected class, loaded only while the Instances view is shown. */
export function useInstances(sessionId: string | null, classId: string | null, enabled: boolean) {
  const [loaded, setLoaded] = useState<{ key: string; graph: InstanceGraph } | null>(null);
  const [error, setError] = useState<string | null>(null);
  const key = sessionId && classId && enabled ? `${sessionId}:${classId}` : null;

  useEffect(() => {
    if (!key || !sessionId || !classId) return;
    const controller = new AbortController();
    fetchInstances(sessionId, classId, controller.signal)
      .then((graph) => {
        setLoaded({ key, graph });
        setError(null);
      })
      .catch((reason: unknown) => {
        if (!controller.signal.aborted) setError(messageOf(reason));
      });
    return () => {
      controller.abort();
    };
  }, [key, sessionId, classId]);

  return { instances: key && loaded?.key === key ? loaded.graph : null, error };
}

/** The explanation of one inferred triple. */
export function useWhy(sessionId: string | null, tripleId: string | null) {
  const [loaded, setLoaded] = useState<{ key: string; why: Why } | null>(null);
  const [error, setError] = useState<{ key: string; message: string } | null>(null);
  const key = sessionId && tripleId ? `${sessionId}:${tripleId}` : null;

  useEffect(() => {
    if (!key || !sessionId || !tripleId) return;
    const controller = new AbortController();
    fetchWhy(sessionId, tripleId, controller.signal)
      .then((why) => {
        setLoaded({ key, why });
      })
      .catch((reason: unknown) => {
        if (!controller.signal.aborted) setError({ key, message: messageOf(reason) });
      });
    return () => {
      controller.abort();
    };
  }, [key, sessionId, tripleId]);

  const why = key && loaded?.key === key ? loaded.why : null;
  const message = key && error?.key === key ? error.message : null;
  return { why, error: message, loading: key !== null && why === null && message === null };
}
