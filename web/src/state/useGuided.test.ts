import { act, renderHook, waitFor } from '@testing-library/react';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import type { SessionOverview, StepItem, StepView } from '../api/guided';
import { useGuided } from './useGuided';

const api = vi.hoisted(() => ({
  fetchOverview: vi.fn(),
  fetchStep: vi.fn(),
  submitDecision: vi.fn(),
  revealSuggestion: vi.fn(),
  completeStep: vi.fn(),
  addMetric: vi.fn(),
}));
vi.mock('../api/guided', async (importOriginal) => ({ ...(await importOriginal<object>()), ...api }));

function overview(currentStep: SessionOverview['currentStep']): SessionOverview {
  return {
    sessionId: 's1', sampleId: 'chinook', pipelineStatus: 'completed', hasWalkthrough: true, currentStep,
    steps: [
      { step: 'classifyTables', status: currentStep === 'classifyTables' ? 'current' : 'completed' },
      { step: 'nameConcepts', status: currentStep === 'nameConcepts' ? 'current' : 'locked' },
      { step: 'defineRelationships', status: 'locked' },
      { step: 'defineMetrics', status: 'unavailable' },
      { step: 'askQuestions', status: 'unavailable' },
      { step: 'breakIt', status: 'unavailable' },
    ],
  };
}

function view(step: StepView['step'], status: StepItem['status']): StepView {
  return {
    step, status: 'current', intro: null,
    counter: { basis: 'walkthrough', matched: 0, compared: 0, skipped: 0, answered: status === 'pending' ? 0 : 1, total: 1 },
    items: [{ targetId: 'Genre', kind: 'table', status, table: null, relationship: null, answer: null, firstAnswerMatched: null, reveal: null }],
  };
}

beforeEach(() => {
  vi.resetAllMocks();
  api.fetchOverview.mockResolvedValue(overview('classifyTables'));
  api.fetchStep.mockResolvedValue(view('classifyTables', 'pending'));
});

describe('useGuided', () => {
  it('loads the current step once the session is ready', async () => {
    const { result } = renderHook(() => useGuided('s1', true, vi.fn()));

    await waitFor(() => {
      expect(result.current.step?.step).toBe('classifyTables');
    });
    expect(result.current.overview?.currentStep).toBe('classifyTables');
    expect(api.fetchStep).toHaveBeenCalledWith('s1', 'classifyTables', expect.any(AbortSignal));
  });

  it('stays idle until the ontology is ready', () => {
    const { result } = renderHook(() => useGuided('s1', false, vi.fn()));

    expect(result.current.step).toBeNull();
    expect(api.fetchOverview).not.toHaveBeenCalled();
  });

  it('submits a decision for the selected item, reloads the step and refreshes the ontology', async () => {
    const onOntologyChanged = vi.fn();
    api.submitDecision.mockResolvedValue(view('classifyTables', 'decided').items[0]);
    const { result } = renderHook(() => useGuided('s1', true, onOntologyChanged));
    await waitFor(() => {
      expect(result.current.step).not.toBeNull();
    });

    act(() => {
      result.current.selectItem('Genre');
    });
    api.fetchStep.mockResolvedValue(view('classifyTables', 'decided'));
    await act(() => result.current.decide({ role: 'enumeration' }));

    expect(api.submitDecision).toHaveBeenCalledWith('s1', 'classifyTables', 'Genre', { role: 'enumeration' });
    expect(result.current.selectedItem?.status).toBe('decided');
    expect(onOntologyChanged).toHaveBeenCalledOnce();
  });

  it('completes a step and moves to the next one', async () => {
    const { result } = renderHook(() => useGuided('s1', true, vi.fn()));
    await waitFor(() => {
      expect(result.current.step).not.toBeNull();
    });
    api.completeStep.mockResolvedValue(view('classifyTables', 'decided'));
    api.fetchOverview.mockResolvedValue(overview('nameConcepts'));
    api.fetchStep.mockResolvedValue(view('nameConcepts', 'pending'));

    await act(() => result.current.complete());

    await waitFor(() => {
      expect(result.current.step?.step).toBe('nameConcepts');
    });
  });

  it('reports API errors', async () => {
    api.revealSuggestion.mockRejectedValue(new Error('This step is completed and read-only.'));
    const { result } = renderHook(() => useGuided('s1', true, vi.fn()));
    await waitFor(() => {
      expect(result.current.step).not.toBeNull();
    });
    act(() => {
      result.current.selectItem('Genre');
    });

    await act(() => result.current.skip());

    expect(result.current.error).toBe('This step is completed and read-only.');
  });

  it('adds a metric of the user\'s own and selects it', async () => {
    api.fetchOverview.mockResolvedValue({ ...overview('nameConcepts'), currentStep: 'defineMetrics' });
    api.fetchStep.mockResolvedValue({ ...view('defineMetrics', 'pending'), items: [] });
    api.addMetric.mockResolvedValue({ targetId: 'custom-1' });
    const { result } = renderHook(() => useGuided('s1', true, vi.fn()));
    await waitFor(() => {
      expect(result.current.step).not.toBeNull();
    });

    act(() => {
      result.current.selectItem('__new-metric__');
    });
    expect(result.current.addingMetric).toBe(true);
    await act(() => result.current.addMetric({ label: 'Rows', description: null, grain: 'Track', expression: 'COUNT(*)', format: 'number' }));

    expect(api.addMetric).toHaveBeenCalledWith('s1', expect.objectContaining({ label: 'Rows' }));
    expect(result.current.addingMetric).toBe(false);
  });
});
