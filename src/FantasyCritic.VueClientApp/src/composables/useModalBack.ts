import { nextTick, onScopeDispose, watch, type Ref } from 'vue';

import { addModalHistoryEntry, removeModalHistoryEntry, type ModalHistoryEntry } from '@/utilities/modalHistory';

// Takes a modal back a step, resolving once it has.
export type ModalBackHandler = () => void | Promise<void>;

// Has Back act on a modal that's full screen rather than leave the page under it: a step back if the modal is more than
// one level deep, which is when getOnBack returns a handler, and otherwise closed. Takes the modal's v-model.
export function useModalBack(open: Ref<boolean>, isFullScreen: Ref<boolean>, getOnBack: () => ModalBackHandler | null): void {
  // The modal's own history entry, then one for being deeper in it.
  const entries: ModalHistoryEntry[] = [];

  function addEntry(goBack: ModalBackHandler): void {
    const entry = addModalHistoryEntry(async () => {
      const index = entries.indexOf(entry);
      if (index === -1) {
        return;
      }
      entries.splice(index, 1);
      await goBack();
      // A modal three levels deep is still more than one deep after a step back, and needs an entry again.
      await nextTick();
      updateEntries();
    });
    entries.push(entry);
  }

  function updateEntries(): void {
    let needed = 0;
    if (open.value && isFullScreen.value) {
      needed = getOnBack() ? 2 : 1;
    }

    if (needed > 0 && entries.length === 0) {
      addEntry(() => {
        open.value = false;
      });
    }
    if (needed > 1 && entries.length === 1) {
      addEntry(() => getOnBack()?.());
    }
    removeEntriesAfter(needed);
  }

  function removeEntriesAfter(count: number): void {
    entries.splice(count).reverse().forEach(removeModalHistoryEntry);
  }

  watch([open, isFullScreen, () => getOnBack() !== null], updateEntries);
  onScopeDispose(() => removeEntriesAfter(0));
}
