import { afterEach, describe, expect, it, vi } from 'vitest';
import { ApiError, createSession, fetchSamples, fetchSchema } from './client';

function respond(status: number, body: unknown) {
  return vi.fn().mockResolvedValue(new Response(JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } }));
}

afterEach(() => {
  vi.unstubAllGlobals();
});

describe('api client', () => {
  it('fetches samples as JSON', async () => {
    const fetchMock = respond(200, [{ id: 'chinook' }]);
    vi.stubGlobal('fetch', fetchMock);

    await expect(fetchSamples()).resolves.toEqual([{ id: 'chinook' }]);
    const [url, init] = fetchMock.mock.calls[0] as [string, RequestInit];
    expect(url).toBe('/api/samples');
    expect(new Headers(init.headers).get('Accept')).toBe('application/json');
  });

  it('posts the sample id and returns the session id', async () => {
    const fetchMock = respond(202, { sessionId: 'abc' });
    vi.stubGlobal('fetch', fetchMock);

    await expect(createSession('chinook')).resolves.toBe('abc');
    const [, init] = fetchMock.mock.calls[0] as [string, RequestInit];
    expect(init.method).toBe('POST');
    expect(init.body).toBe(JSON.stringify({ sampleId: 'chinook' }));
  });

  it('raises ApiError with the problem title', async () => {
    vi.stubGlobal('fetch', respond(409, { title: 'The pipeline has not produced this artifact yet.' }));

    const error = await fetchSchema('abc').catch((reason: unknown) => reason);

    expect(error).toBeInstanceOf(ApiError);
    expect((error as ApiError).status).toBe(409);
    expect((error as ApiError).message).toBe('The pipeline has not produced this artifact yet.');
  });

  it('falls back to the status text when the error body is not JSON', async () => {
    vi.stubGlobal('fetch', vi.fn().mockResolvedValue(new Response('oops', { status: 500, statusText: 'Server Error' })));

    await expect(fetchSamples()).rejects.toThrow('Server Error');
  });
});
