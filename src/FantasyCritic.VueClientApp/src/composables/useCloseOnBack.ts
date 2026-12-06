import { onScopeDispose, watch, type Ref } from 'vue';

import { addModalHistoryEntry, removeModalHistoryEntry, type ModalHistoryEntry } from '@/utilities/modalHistory';

// Where fullscreen="md" makes a modal full screen.
const fullScreenQuery = '(max-width: 767.98px)';

// Has Back close a modal that opened full screen, rather than leave the page under it. Takes the modal's v-model.
export function useCloseOnBack(open: Ref<boolean>): void {
  let entry: ModalHistoryEntry | null = null;

  function removeEntry(): void {
    if (entry) {
      removeModalHistoryEntry(entry);
      entry = null;
    }
  }

  watch(open, (isOpen) => {
    if (!isOpen) {
      removeEntry();
    } else if (window.matchMedia(fullScreenQuery).matches) {
      entry = addModalHistoryEntry(() => (open.value = false));
    }
  });
  onScopeDispose(removeEntry);
}
