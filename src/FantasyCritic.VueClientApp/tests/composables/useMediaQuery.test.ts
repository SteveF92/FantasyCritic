import { afterEach, describe, expect, it, vi } from 'vitest';
import { effectScope } from 'vue';
import { useMediaQuery } from '@/composables/useMediaQuery';

// jsdom has no matchMedia, so a fake one the test can change
function fakeMatchMedia(initiallyMatches: boolean) {
  const listeners = new Set<(event: MediaQueryListEvent) => void>();
  const mediaQueryList = {
    matches: initiallyMatches,
    addEventListener: (_type: string, listener: (event: MediaQueryListEvent) => void) => listeners.add(listener),
    removeEventListener: (_type: string, listener: (event: MediaQueryListEvent) => void) => listeners.delete(listener)
  };
  vi.stubGlobal(
    'matchMedia',
    vi.fn(() => mediaQueryList)
  );
  return {
    change(matches: boolean) {
      listeners.forEach((listener) => listener({ matches } as MediaQueryListEvent));
    },
    listenerCount: () => listeners.size
  };
}

describe('useMediaQuery', () => {
  afterEach(() => {
    vi.unstubAllGlobals();
  });

  it('starts with whether the query matches', () => {
    fakeMatchMedia(true);
    const scope = effectScope();

    const matches = scope.run(() => useMediaQuery('(min-width: 992px)'))!;

    expect(matches.value).toBe(true);
    scope.stop();
  });

  it('follows the query as it changes', () => {
    const media = fakeMatchMedia(false);
    const scope = effectScope();
    const matches = scope.run(() => useMediaQuery('(min-width: 992px)'))!;

    media.change(true);
    expect(matches.value).toBe(true);

    media.change(false);
    expect(matches.value).toBe(false);
    scope.stop();
  });

  it('stops listening when its scope ends', () => {
    const media = fakeMatchMedia(false);
    const scope = effectScope();
    scope.run(() => useMediaQuery('(min-width: 992px)'));
    expect(media.listenerCount()).toBe(1);

    scope.stop();

    expect(media.listenerCount()).toBe(0);
  });
});
