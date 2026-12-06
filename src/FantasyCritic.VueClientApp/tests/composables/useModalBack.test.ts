import { beforeEach, describe, expect, it, vi } from 'vitest';
import { effectScope, nextTick, ref } from 'vue';
import { useModalBack, type ModalBackHandler } from '@/composables/useModalBack';
import type { ModalHistoryEntry } from '@/utilities/modalHistory';

// The browser's entries for the modal, the latest last
let history: ModalHistoryEntry[] = [];

vi.mock('@/utilities/modalHistory', () => ({
  addModalHistoryEntry: (goBack: ModalHistoryEntry['goBack']) => {
    const entry = { key: String(history.length), goBack };
    history.push(entry);
    return entry;
  },
  removeModalHistoryEntry: (entry: ModalHistoryEntry) => {
    expect(history.at(-1)).toBe(entry);
    history.pop();
  }
}));

async function pressBack(browserAnimated = false): Promise<void> {
  await history.pop()!.goBack(browserAnimated);
  await nextTick();
}

function startModal({ fullScreen = true } = {}) {
  const open = ref(false);
  const isFullScreen = ref(fullScreen);
  const level = ref(1);
  const animatedSteps: boolean[] = [];
  const stepBack: ModalBackHandler = () => {
    animatedSteps.push(browserAnimated.value);
    level.value--;
  };
  const scope = effectScope();
  const browserAnimated = scope.run(() => useModalBack(open, isFullScreen, () => (level.value > 1 ? stepBack : null)))!;
  return { open, isFullScreen, level, scope, animatedSteps, browserAnimated };
}

describe('useModalBack', () => {
  beforeEach(() => {
    history = [];
  });

  it('leaves Back alone for a modal that is not full screen', async () => {
    const { open, level } = startModal({ fullScreen: false });

    open.value = true;
    level.value = 2;
    await nextTick();

    expect(history).toHaveLength(0);
  });

  it('closes a modal one level deep', async () => {
    const { open } = startModal();
    open.value = true;
    await nextTick();

    await pressBack();

    expect(open.value).toBe(false);
    expect(history).toHaveLength(0);
  });

  it('goes back a level at a time, then closes', async () => {
    const { open, level } = startModal();
    open.value = true;
    await nextTick();
    level.value = 2;
    await nextTick();
    level.value = 3;
    await nextTick();

    await pressBack();
    expect([level.value, open.value]).toEqual([2, true]);
    await pressBack();
    expect([level.value, open.value]).toEqual([1, true]);
    await pressBack();
    expect(open.value).toBe(false);
    expect(history).toHaveLength(0);
  });

  it('says while it goes back a step that the browser has animated it', async () => {
    const { open, level, animatedSteps, browserAnimated } = startModal();
    open.value = true;
    level.value = 3;
    await nextTick();

    await pressBack(true);
    await pressBack(false);

    expect(animatedSteps).toEqual([true, false]);
    expect(browserAnimated.value).toBe(false);

    await pressBack(true);
    expect(open.value).toBe(false);
    expect(browserAnimated.value).toBe(true);
  });

  it('keeps only the entry that closes it after the modal goes back a level itself', async () => {
    const { open, level } = startModal();
    open.value = true;
    level.value = 2;
    await nextTick();
    expect(history).toHaveLength(2);

    level.value = 1;
    await nextTick();

    expect(history).toHaveLength(1);
    await pressBack();
    expect(open.value).toBe(false);
  });

  it('removes its entries when it closes, stops being full screen or goes away', async () => {
    const { open, isFullScreen, level, scope } = startModal();
    level.value = 2;
    open.value = true;
    await nextTick();
    expect(history).toHaveLength(2);

    open.value = false;
    await nextTick();
    expect(history).toHaveLength(0);

    open.value = true;
    await nextTick();
    isFullScreen.value = false;
    await nextTick();
    expect(history).toHaveLength(0);

    isFullScreen.value = true;
    await nextTick();
    expect(history).toHaveLength(2);
    scope.stop();
    expect(history).toHaveLength(0);
  });
});
