import type { PipelineEvent, PipelineEventType } from './types';

const eventTypes: readonly PipelineEventType[] = [
  'stage.started',
  'stage.artifact',
  'stage.completed',
  'stage.failed',
  'pipeline.completed',
];

/**
 * Subscribes to a session's pipeline events over Server-Sent Events.
 * The connection is closed after a terminal event; returns a function that closes it early.
 */
export function subscribeToPipelineEvents(
  sessionId: string,
  onEvent: (event: PipelineEvent) => void,
  onConnectionError: () => void,
): () => void {
  const source = new EventSource(`/api/sessions/${encodeURIComponent(sessionId)}/events`);

  const handle = (message: MessageEvent<string>) => {
    const event = JSON.parse(message.data) as PipelineEvent;
    onEvent(event);
    if (event.type === 'pipeline.completed' || event.type === 'stage.failed') {
      source.close();
    }
  };

  for (const type of eventTypes) {
    source.addEventListener(type, handle);
  }
  source.onerror = () => {
    if (source.readyState === EventSource.CLOSED) {
      onConnectionError();
    }
  };

  return () => {
    source.close();
  };
}
