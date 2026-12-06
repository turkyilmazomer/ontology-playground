import { afterEach, describe, expect, it, vi } from 'vitest';
import { addMetric, checkMetric } from './guided';
import { fetchArtifact, fetchInstances, fetchKnowledgeGraph, fetchQuality, fetchWhy } from './knowledgeGraph';

function json(body: unknown, status = 200) {
  return new Response(JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } });
}

afterEach(() => {
  vi.unstubAllGlobals();
});

describe('knowledge graph api', () => {
  it('reads status, quality, instances and explanations from the session', async () => {
    const fetchMock = vi.fn().mockImplementation(() => Promise.resolve(json({ status: 'completed' })));
    vi.stubGlobal('fetch', fetchMock);

    await fetchKnowledgeGraph('s 1');
    await fetchQuality('s 1');
    await fetchInstances('s 1', 'Order Details');
    await fetchWhy('s 1', 'abc');

    expect(fetchMock.mock.calls.map((call) => call[0] as string)).toEqual([
      '/api/sessions/s%201/knowledge-graph',
      '/api/sessions/s%201/quality',
      '/api/sessions/s%201/instances/Order%20Details',
      '/api/sessions/s%201/inferences/abc/why',
    ]);
  });

  it('reads artifacts as text and reports problems with their title', async () => {
    vi.stubGlobal('fetch', vi.fn().mockResolvedValue(new Response('@prefix rr: <x>.', { status: 200 })));
    await expect(fetchArtifact('s', 'mapping.ttl')).resolves.toBe('@prefix rr: <x>.');

    vi.stubGlobal('fetch', vi.fn().mockResolvedValue(json({ title: 'The knowledge graph is not built yet.' }, 409)));
    await expect(fetchQuality('s')).rejects.toThrow('The knowledge graph is not built yet.');
  });

  it('checks and adds metrics with a JSON body', async () => {
    const fetchMock = vi.fn().mockImplementation(() => Promise.resolve(json({ value: 1, sql: 'SELECT', error: null })));
    vi.stubGlobal('fetch', fetchMock);

    await checkMetric('s', 'InvoiceLine', 'COUNT(*)');
    await addMetric('s', { label: 'Lines', description: null, grain: 'InvoiceLine', expression: 'COUNT(*)', format: 'number' });

    const [checkUrl, checkInit] = fetchMock.mock.calls[0] as [string, RequestInit];
    const [addUrl, addInit] = fetchMock.mock.calls[1] as [string, RequestInit];
    expect(checkUrl).toBe('/api/sessions/s/metrics/check');
    expect(JSON.parse(checkInit.body as string)).toEqual({ grain: 'InvoiceLine', expression: 'COUNT(*)' });
    expect(addUrl).toBe('/api/sessions/s/metrics');
    expect(JSON.parse(addInit.body as string)).toMatchObject({ label: 'Lines', format: 'number' });
  });
});
