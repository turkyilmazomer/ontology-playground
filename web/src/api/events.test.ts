import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import type { PipelineEvent } from './types';
import { subscribeToPipelineEvents } from './events';

class FakeEventSource {
  static readonly CLOSED = 2;
  static instances: FakeEventSource[] = [];
  readyState = 1;
  onerror: (() => void) | null = null;
  readonly listeners = new Map<string, (message: MessageEvent<string>) => void>();

  constructor(readonly url: string) {
    FakeEventSource.instances.push(this);
  }

  addEventListener(type: string, listener: (message: MessageEvent<string>) => void) {
    this.listeners.set(type, listener);
  }

  close() {
    this.readyState = FakeEventSource.CLOSED;
  }

  emit(event: PipelineEvent) {
    this.listeners.get(event.type)?.(new MessageEvent(event.type, { data: JSON.stringify(event) }));
  }
}

function pipelineEvent(type: PipelineEvent['type']): PipelineEvent {
  return { sequence: 1, type, stage: null, timestamp: '', artifact: null, counts: null, message: null };
}

beforeEach(() => {
  FakeEventSource.instances = [];
  vi.stubGlobal('EventSource', FakeEventSource);
});

afterEach(() => {
  vi.unstubAllGlobals();
});

describe('subscribeToPipelineEvents', () => {
  it('forwards events and closes after the terminal event', () => {
    const onEvent = vi.fn();
    subscribeToPipelineEvents('abc', onEvent, vi.fn());
    const source = FakeEventSource.instances[0];

    source?.emit(pipelineEvent('stage.started'));
    expect(source?.readyState).toBe(1);
    source?.emit(pipelineEvent('pipeline.completed'));

    expect(source?.url).toBe('/api/sessions/abc/events');
    expect(onEvent).toHaveBeenCalledTimes(2);
    expect(source?.readyState).toBe(FakeEventSource.CLOSED);
  });

  it('reports a connection error only when the browser gave up', () => {
    const onConnectionError = vi.fn();
    subscribeToPipelineEvents('abc', vi.fn(), onConnectionError);
    const source = FakeEventSource.instances[0];

    source?.onerror?.();
    expect(onConnectionError).not.toHaveBeenCalled();

    source?.close();
    source?.onerror?.();
    expect(onConnectionError).toHaveBeenCalledOnce();
  });

  it('returns a function that closes the stream', () => {
    const close = subscribeToPipelineEvents('abc', vi.fn(), vi.fn());

    close();

    expect(FakeEventSource.instances[0]?.readyState).toBe(FakeEventSource.CLOSED);
  });
});
