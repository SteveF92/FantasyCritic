import { describe, expect, it } from 'vitest';
import { ApiException } from '@/api/clients';
import { useRequest } from '@/composables/useRequest';

function badRequest(message: string): ApiException {
  return new ApiException('Bad Request', 400, message, { 'content-type': 'text/plain; charset=utf-8' }, null);
}

function serverError(): ApiException {
  return new ApiException('Internal Server Error', 500, '<html>stack trace</html>', { 'content-type': 'text/html' }, null);
}

// A request the test settles itself, so it can look at the state while the request is in flight
function deferred<T>() {
  let resolve!: (value: T) => void;
  let reject!: (error: unknown) => void;
  const promise = new Promise<T>((res, rej) => {
    resolve = res;
    reject = rej;
  });
  return { request: () => promise, resolve, reject };
}

describe('useRequest', () => {
  it('is busy while a request runs', async () => {
    const request = useRequest();
    const call = deferred<string>();

    const pending = request.makeRequest(call.request, 'Failed.');
    expect(request.isBusy).toBe(true);

    call.resolve('done');
    await pending;
    expect(request.isBusy).toBe(false);
  });

  it('returns the value of a request that succeeds', async () => {
    const request = useRequest();

    const result = await request.makeRequest(() => Promise.resolve(42), 'Failed.');

    expect(result).toEqual({ ok: true, value: 42 });
    expect(request.errorInfo).toBe('');
  });

  it("shows the server's message for a request that fails", async () => {
    const request = useRequest();

    const result = await request.makeRequest(() => Promise.reject(badRequest('You cannot have a blank name.')), 'Failed.');

    expect(result).toEqual({ ok: false });
    expect(request.errorInfo).toBe('You cannot have a blank name.');
    expect(request.isBusy).toBe(false);
  });

  it('shows the fallback when the server has no message', async () => {
    const request = useRequest();

    await request.makeRequest(() => Promise.reject(serverError()), 'Failed to change the name.');

    expect(request.errorInfo).toBe('Failed to change the name.');
  });

  it('clears the last error when a new request starts', async () => {
    const request = useRequest();
    await request.makeRequest(() => Promise.reject(badRequest('First failure.')), 'Failed.');
    const call = deferred<void>();

    const pending = request.makeRequest(call.request, 'Failed.');
    expect(request.errorInfo).toBe('');

    call.resolve();
    await pending;
  });

  it("rethrows an error that isn't from the API", async () => {
    const request = useRequest();
    const bug = new TypeError('x is undefined');

    await expect(request.makeRequest(() => Promise.reject(bug), 'Failed.')).rejects.toBe(bug);
    expect(request.isBusy).toBe(false);
  });

  it('ignores a success that a newer request overtook', async () => {
    const request = useRequest();
    const first = deferred<string>();
    const second = deferred<string>();

    const firstPending = request.makeRequest(first.request, 'Failed.');
    const secondPending = request.makeRequest(second.request, 'Failed.');
    first.resolve('old');

    expect(await firstPending).toEqual({ ok: false });
    expect(request.isBusy).toBe(true);

    second.resolve('new');
    expect(await secondPending).toEqual({ ok: true, value: 'new' });
    expect(request.isBusy).toBe(false);
  });

  it('ignores a failure that a newer request overtook', async () => {
    const request = useRequest();
    const first = deferred<string>();
    const second = deferred<string>();

    const firstPending = request.makeRequest(first.request, 'Failed.');
    const secondPending = request.makeRequest(second.request, 'Failed.');
    second.resolve('new');
    await secondPending;
    first.reject(badRequest('Old failure.'));

    expect(await firstPending).toEqual({ ok: false });
    expect(request.errorInfo).toBe('');
  });

  it("still rethrows an overtaken request's error that isn't from the API", async () => {
    const request = useRequest();
    const first = deferred<string>();
    const bug = new TypeError('x is undefined');

    const firstPending = request.makeRequest(first.request, 'Failed.');
    request.reset();
    first.reject(bug);

    await expect(firstPending).rejects.toBe(bug);
  });

  it('reset clears the error and the busy state', async () => {
    const request = useRequest();
    await request.makeRequest(() => Promise.reject(badRequest('Failure.')), 'Failed.');
    const call = deferred<string>();
    void request.makeRequest(call.request, 'Failed.');

    request.reset();

    expect(request.isBusy).toBe(false);
    expect(request.errorInfo).toBe('');
    call.resolve('done');
  });

  it('reset drops a request in flight', async () => {
    const request = useRequest();
    const call = deferred<string>();

    const pending = request.makeRequest(call.request, 'Failed.');
    request.reset();
    call.reject(badRequest('Failure after the modal closed.'));

    expect(await pending).toEqual({ ok: false });
    expect(request.errorInfo).toBe('');
    expect(request.isBusy).toBe(false);
  });
});
