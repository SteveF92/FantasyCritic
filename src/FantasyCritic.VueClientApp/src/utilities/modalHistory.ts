import { createWebHistory, type RouterHistory } from 'vue-router';

// A full screen modal looks like a page, so Back closes it. Each one open has a history entry of its own, a copy of its
// page's with a key added, and going back off that entry closes it. The router never hears of these moves: the entries
// share their page's URL and its position in the router's history.

export interface ModalHistoryEntry {
  key: string;
  close: () => void;
}

// The open modals' entries, the topmost modal last.
let entries: ModalHistoryEntry[] = [];
let nextKey = 1;
// The browser goes back some time after it's asked to, and an entry added before then would be the one it leaves.
let lastChange: Promise<void> = Promise.resolve();
let onOwnMove: (() => void) | null = null;

function queueChange(change: () => void | Promise<void>): Promise<void> {
  lastChange = lastChange.then(change);
  return lastChange;
}

function goBack(steps: number): Promise<void> {
  return new Promise((resolve) => {
    onOwnMove = resolve;
    window.history.go(-steps);
  });
}

export function addModalHistoryEntry(close: () => void): ModalHistoryEntry {
  const entry = { key: `${Date.now()}-${nextKey++}`, close };
  queueChange(() => {
    entries.push(entry);
    window.history.pushState({ ...window.history.state, modalKey: entry.key }, '');
  });
  return entry;
}

// For a modal closed some other way than by Back. After Back its entry is already gone, and this does nothing.
export function removeModalHistoryEntry(entry: ModalHistoryEntry): Promise<void> {
  return queueChange(async () => {
    const isTop = entries.at(-1) === entry;
    entries = entries.filter((x) => x !== entry);
    if (isTop) {
      await goBack(1);
    }
  });
}

// For the router to call before it leaves a page. A link in a modal leaves from the page's own entry, or coming back
// would land on the modal's, with no modal.
export function removeAllModalHistoryEntries(): Promise<void> {
  return queueChange(async () => {
    const steps = entries.length;
    entries = [];
    if (steps > 0) {
      await goBack(steps);
    }
  });
}

function onPopState(event: PopStateEvent, routerHistory: RouterHistory): void {
  if (onOwnMove) {
    event.stopImmediatePropagation();
    onOwnMove();
    onOwnMove = null;
    return;
  }

  if (event.state?.position !== routerHistory.state.position) {
    // To another page, which takes the modals with it.
    entries = [];
    return;
  }

  event.stopImmediatePropagation();
  const openCount = entries.findIndex((x) => x.key === event.state.modalKey) + 1;
  const closing = entries.slice(openCount);
  entries = entries.slice(0, openCount);
  closing.reverse().forEach((x) => x.close());
}

export function createWebHistoryWithModals(): RouterHistory {
  // Added before the router's history adds its own listener, to run first and keep these moves from it. The window's
  // listeners run in the order they were added, even a capturing one.
  window.addEventListener('popstate', (event) => onPopState(event, routerHistory));
  const routerHistory = createWebHistory();
  return routerHistory;
}
