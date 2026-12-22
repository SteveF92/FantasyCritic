import { onBeforeUnmount, onMounted, ref, type Ref } from 'vue';
import { onBeforeRouteLeave, onBeforeRouteUpdate } from 'vue-router';

import { useConfirm } from '@/utilities/confirm';

// Asks before a page with unsaved changes is left, by a link, Back, or closing the tab. The page sets the ref it returns.
export function useUnsavedChanges(message: string, okTitle: string): Ref<boolean> {
  const hasUnsavedChanges = ref(false);
  const confirm = useConfirm();

  async function canLeave(): Promise<boolean> {
    return !hasUnsavedChanges.value || (await confirm(message, { title: 'Are you sure?', okTitle, cancelTitle: 'Cancel' }));
  }

  function warnBeforeUnload(event: BeforeUnloadEvent): void {
    if (hasUnsavedChanges.value) {
      event.preventDefault();
    }
  }

  onBeforeRouteLeave(canLeave);
  // The same page for something else, such as another league, loses the changes too. A change of query doesn't.
  onBeforeRouteUpdate((to, from) => to.path === from.path || canLeave());
  onMounted(() => window.addEventListener('beforeunload', warnBeforeUnload));
  onBeforeUnmount(() => window.removeEventListener('beforeunload', warnBeforeUnload));

  return hasUnsavedChanges;
}
