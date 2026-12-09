import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { effectScope } from 'vue';
import { useFitsOneLine } from '@/composables/useFitsOneLine';

// jsdom has no ResizeObserver, so a fake one the test can fire
class FakeResizeObserver {
  static instances: FakeResizeObserver[] = [];
  observed: Element[] = [];
  constructor(private readonly callback: () => void) {
    FakeResizeObserver.instances.push(this);
  }
  observe(element: Element) {
    this.observed.push(element);
    this.callback();
  }
  disconnect() {
    this.observed = [];
  }
  fire() {
    this.callback();
  }
}

// jsdom does no layout, so each item reports the top it is given
function makeRow(tops: number[]) {
  const container = document.createElement('div');
  const row = document.createElement('ul');
  row.className = 'nav';
  container.appendChild(row);
  const items = tops.map((top) => {
    const item = document.createElement('li');
    const state = { top, classSeen: [] as boolean[] };
    Object.defineProperty(item, 'offsetTop', {
      get: () => {
        state.classSeen.push(container.classList.contains('grid'));
        return state.top;
      }
    });
    row.appendChild(item);
    return state;
  });
  return { container, items };
}

describe('useFitsOneLine', () => {
  beforeEach(() => {
    FakeResizeObserver.instances = [];
    vi.stubGlobal('ResizeObserver', FakeResizeObserver);
  });

  afterEach(() => {
    vi.unstubAllGlobals();
  });

  it('fits when every item is on the first line', () => {
    const { container } = makeRow([0, 0, 0]);
    const scope = effectScope();

    const fits = scope.run(() => useFitsOneLine(() => container, '.nav', 'grid'))!;

    expect(fits.value).toBe(true);
    scope.stop();
  });

  it('does not fit when an item wraps, and follows the row as it resizes', () => {
    const { container, items } = makeRow([0, 0, 0]);
    const scope = effectScope();
    const fits = scope.run(() => useFitsOneLine(() => container, '.nav', 'grid'))!;

    items[2].top = 40;
    FakeResizeObserver.instances[0].fire();
    expect(fits.value).toBe(false);

    items[2].top = 0;
    FakeResizeObserver.instances[0].fire();
    expect(fits.value).toBe(true);
    scope.stop();
  });

  it('measures the row without the alternate class, then puts it back', () => {
    const { container, items } = makeRow([0, 40]);
    container.classList.add('grid');
    const scope = effectScope();

    scope.run(() => useFitsOneLine(() => container, '.nav', 'grid'));

    expect(items.flatMap((x) => x.classSeen)).not.toContain(true);
    expect(container.classList.contains('grid')).toBe(true);
    scope.stop();
  });

  it('stops observing when its scope ends', () => {
    const { container } = makeRow([0, 0]);
    const scope = effectScope();
    scope.run(() => useFitsOneLine(() => container, '.nav', 'grid'));
    expect(FakeResizeObserver.instances[0].observed).toEqual([container]);

    scope.stop();

    expect(FakeResizeObserver.instances[0].observed).toEqual([]);
  });
});
