import { reactive, ref } from 'vue';

import { getApiErrorMessage } from '@/utilities/apiError';

export type RequestResult<T> = { ok: true; value: T } | { ok: false };

export function useRequest() {
  const isBusy = ref(false);
  const errorInfo = ref('');
  let latestRequestID = 0;

  async function makeRequest<T>(request: () => Promise<T>, errorMessageFallback: string): Promise<RequestResult<T>> {
    const requestID = ++latestRequestID;
    const isLatest = () => requestID === latestRequestID;

    isBusy.value = true;
    errorInfo.value = '';
    try {
      const value = await request();
      if (isLatest()) {
        return { ok: true, value };
      }
      return { ok: false };
    } catch (error) {
      // Rethrows anything that isn't an API error, so it runs even for an overtaken request
      const message = getApiErrorMessage(error, errorMessageFallback);
      if (isLatest()) {
        errorInfo.value = message;
      }
      return { ok: false };
    } finally {
      if (isLatest()) {
        isBusy.value = false;
      }
    }
  }

  function reset(): void {
    latestRequestID++;
    isBusy.value = false;
    errorInfo.value = '';
  }

  // setup() only unwraps refs at its top level; reactive() lets `submit: useRequest()` read as `this.submit.isBusy`
  return reactive({ isBusy, errorInfo, makeRequest, reset });
}
