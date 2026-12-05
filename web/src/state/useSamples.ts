import { useEffect, useState } from 'react';
import { fetchSamples } from '../api/client';
import type { Sample } from '../api/types';

/** Loads the sample list once. */
export function useSamples() {
  const [samples, setSamples] = useState<Sample[] | null>(null);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    const controller = new AbortController();
    fetchSamples(controller.signal)
      .then(setSamples)
      .catch((reason: unknown) => {
        if (!controller.signal.aborted) setError(reason instanceof Error ? reason.message : String(reason));
      });
    return () => {
      controller.abort();
    };
  }, []);

  return { samples, error };
}
