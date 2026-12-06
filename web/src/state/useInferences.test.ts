import { renderHook, waitFor } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { useInstances, useWhy } from './useInferences';

const api = vi.hoisted(() => ({ fetchInstances: vi.fn(), fetchWhy: vi.fn() }));
vi.mock('../api/knowledgeGraph', async (importOriginal) => ({ ...(await importOriginal<object>()), ...api }));

afterEach(() => {
  vi.clearAllMocks();
});

describe('useInstances and useWhy', () => {
  it('loads instances only when enabled', async () => {
    api.fetchInstances.mockResolvedValue({ classId: 'Employee', total: 8, nodes: [], edges: [] });

    const { result, rerender } = renderHook(({ enabled }) => useInstances('s1', 'Employee', enabled), { initialProps: { enabled: false } });
    expect(api.fetchInstances).not.toHaveBeenCalled();
    rerender({ enabled: true });

    await waitFor(() => {
      expect(result.current.instances?.total).toBe(8);
    });
    expect(api.fetchInstances).toHaveBeenCalledWith('s1', 'Employee', expect.any(AbortSignal));
  });

  it('reports instance errors', async () => {
    api.fetchInstances.mockRejectedValue(new Error('Not built'));

    const { result } = renderHook(() => useInstances('s1', 'Employee', true));

    await waitFor(() => {
      expect(result.current.error).toBe('Not built');
    });
  });

  it('loads an explanation and reports errors', async () => {
    api.fetchWhy.mockResolvedValueOnce({ rule: 'prp-trp' }).mockRejectedValueOnce(new Error('No inferred triple has this id.'));

    const { result, rerender } = renderHook<ReturnType<typeof useWhy>, { id: string | null }>(({ id }) => useWhy('s1', id), { initialProps: { id: 't1' } });
    expect(result.current.loading).toBe(true);
    await waitFor(() => {
      expect(result.current.why).toEqual({ rule: 'prp-trp' });
    });
    rerender({ id: 't2' });
    await waitFor(() => {
      expect(result.current.error).toBe('No inferred triple has this id.');
    });
    rerender({ id: null });
    expect(result.current.loading).toBe(false);
  });
});
