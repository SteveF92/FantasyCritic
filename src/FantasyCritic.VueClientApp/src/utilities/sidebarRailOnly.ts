import { inject, ref, type InjectionKey, type Ref } from 'vue';

// Whether a sidebarLayout's sidebar is drawn as its collapsed rail: icons alone, and each group a single icon. It isn't
// in the open sidebar, nor in the phone's sheet.
export const sidebarRailOnlyKey: InjectionKey<Ref<boolean>> = Symbol('sidebarRailOnly');

export function useSidebarRailOnly(): Ref<boolean> {
  return inject(sidebarRailOnlyKey, ref(false));
}

// Opens a sidebarLayout's collapsed rail into the full sidebar, as its toggle does.
export const sidebarExpandKey: InjectionKey<() => void> = Symbol('sidebarExpand');

export function useSidebarExpand(): () => void {
  return inject(sidebarExpandKey, () => {});
}
