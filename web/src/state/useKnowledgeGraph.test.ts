import { renderHook, waitFor } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { useKnowledgeGraph } from './useKnowledgeGraph';

const api = vi.hoisted(() => ({ fetchKnowledgeGraph: vi.fn(), fetchQuality: vi.fn() }));
vi.mock('../api/knowledgeGraph', async (importOriginal) => ({ ...(await importOriginal<object>()), ...api }));

const completed = { status: 'completed', stages: [], ontologyTriples: 1, assertedTriples: 2, inferredTriples: 3, totalTriples: 6, limit: 10, limitReached: false, limitStage: null, message: null };

afterEach(() => {
  vi.clearAllMocks();
  vi.useRealTimers();
});

describe('useKnowledgeGraph', () => {
  it('polls while the build runs and loads the quality report once it completed', async () => {
    vi.useFakeTimers({ shouldAdvanceTime: true });
    api.fetchKnowledgeGraph.mockResolvedValueOnce({ ...completed, status: 'running' }).mockResolvedValue(completed);
    api.fetchQuality.mockResolvedValue({ groups: [] });

    const { result } = renderHook(() => useKnowledgeGraph('s1', 'defineMetrics'));

    await waitFor(() => {
      expect(result.current.state?.status).toBe('running');
    });
    await vi.advanceTimersByTimeAsync(1600);
    await waitFor(() => {
      expect(result.current.quality).toEqual({ groups: [] });
    });
    expect(result.current.state?.status).toBe('completed');
    expect(api.fetchKnowledgeGraph).toHaveBeenCalledTimes(2);
  });

  it('keeps no quality report when it is not available and reports errors', async () => {
    api.fetchKnowledgeGraph.mockResolvedValueOnce(completed).mockRejectedValueOnce(new Error('Offline'));
    api.fetchQuality.mockRejectedValue(new Error('not built'));

    const { result } = renderHook(() => useKnowledgeGraph('s1', null));

    await waitFor(() => {
      expect(result.current.state?.status).toBe('completed');
    });
    expect(result.current.quality).toBeNull();
    result.current.reload();
    await waitFor(() => {
      expect(result.current.error).toBe('Offline');
    });
  });

  it('does nothing without a session', () => {
    const { result } = renderHook(() => useKnowledgeGraph(null, null));

    expect(result.current.state).toBeNull();
    expect(api.fetchKnowledgeGraph).not.toHaveBeenCalled();
  });
});
