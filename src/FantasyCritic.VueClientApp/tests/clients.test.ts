import { afterEach, describe, expect, it, vi } from 'vitest';
import { accountClient, isNoAnswer } from '@/api/clients';
import { useRequest } from '@/composables/useRequest';

describe('a request the server never answers', () => {
  afterEach(() => {
    vi.unstubAllGlobals();
  });

  it("shows the caller's message", async () => {
    vi.stubGlobal('fetch', () => Promise.reject(new TypeError('Failed to fetch')));
    const request = useRequest();

    const result = await request.makeRequest(() => accountClient.currentUser(), 'Failed to load.');

    expect(result).toEqual({ ok: false });
    expect(request.errorInfo).toBe('Failed to load.');
  });

  it('can be told from one the server refused', async () => {
    vi.stubGlobal('fetch', () => Promise.reject(new TypeError('Failed to fetch')));
    expect(isNoAnswer(await accountClient.currentUser().catch((x) => x))).toBe(true);

    vi.stubGlobal('fetch', () => Promise.resolve(new Response('', { status: 400 })));
    expect(isNoAnswer(await accountClient.currentUser().catch((x) => x))).toBe(false);
  });
});
