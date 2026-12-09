import { onScopeDispose, ref, type Ref } from 'vue';

// Whether the media query matches, kept up to date as the window changes. For a page whose order, not only its look,
// differs by screen size, which CSS can't do without the reading order and the visual order disagreeing.
export function useMediaQuery(query: string): Ref<boolean> {
  const mediaQueryList = window.matchMedia(query);
  const matches = ref(mediaQueryList.matches);

  function update(event: MediaQueryListEvent): void {
    matches.value = event.matches;
  }

  mediaQueryList.addEventListener('change', update);
  onScopeDispose(() => mediaQueryList.removeEventListener('change', update));
  return matches;
}
