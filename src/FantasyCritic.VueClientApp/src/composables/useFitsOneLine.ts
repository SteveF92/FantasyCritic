import { ref, watch, type Ref } from 'vue';

// Whether the items of a wrapping flex row fit on one line, kept up to date as its container resizes or its items change.
// For a row that takes another layout, such as a grid, when it would wrap: CSS can't tell when a row wraps.
// The caller adds alternateClass to the container when this is false. It comes off while the row is measured, so the
// answer is about the row, not the other layout; it goes back before the browser paints, so nothing flickers.
export function useFitsOneLine(container: () => HTMLElement | null | undefined, rowSelector: string, alternateClass: string): Ref<boolean> {
  const fits = ref(true);

  function measure(element: HTMLElement): void {
    const items = Array.from(element.querySelector(rowSelector)?.children ?? []) as HTMLElement[];
    if (items.length === 0) {
      return;
    }

    const hadAlternateClass = element.classList.contains(alternateClass);
    element.classList.remove(alternateClass);
    const firstTop = items[0].offsetTop;
    fits.value = items.every((item) => item.offsetTop === firstTop);
    element.classList.toggle(alternateClass, hadAlternateClass);
  }

  watch(
    container,
    (element, _previous, onCleanup) => {
      if (!element) {
        return;
      }

      // A tab can come or go after the row is shown, as when archiving a league adds Archived Leagues.
      const resizeObserver = new ResizeObserver(() => measure(element));
      const mutationObserver = new MutationObserver(() => measure(element));
      resizeObserver.observe(element);
      const row = element.querySelector(rowSelector);
      if (row) {
        mutationObserver.observe(row, { childList: true, subtree: true, characterData: true });
      }

      onCleanup(() => {
        resizeObserver.disconnect();
        mutationObserver.disconnect();
      });
    },
    { immediate: true, flush: 'post' }
  );

  return fits;
}
