import { createWebHistory, type RouterHistory } from 'vue-router';

// A full screen modal looks like a page, so Back closes it, or takes it back a step. Each has history entries of its own,
// copies of its page's with a key added, and going back off one does what it's for. The router never hears of these
// moves: the entries share their page's URL and its position in the router's history.

export interface ModalHistoryEntry {
  // Higher than every earlier entry's, a reload's before this one too, so the higher of two is further forward.
  key: number;
  // Told whether the browser has animated the move itself, as iOS does for a swipe from the screen's edge.
  goBack: (browserAnimated: boolean) => void | Promise<void>;
}

// The open modals' entries, the latest last.
let entries: ModalHistoryEntry[] = [];
let lastKey = 0;
// The browser goes back some time after it's asked to, and an entry added before then would be the one it leaves.
let lastChange: Promise<void> = Promise.resolve();
let onOwnMove: (() => void) | null = null;

function queueChange(change: () => void | Promise<void>): Promise<void> {
  lastChange = lastChange.then(change);
  return lastChange;
}

function leaveEntries(count: number): Promise<void> {
  return new Promise((resolve) => {
    onOwnMove = resolve;
    window.history.go(-count);
  });
}

export function addModalHistoryEntry(goBack: ModalHistoryEntry['goBack']): ModalHistoryEntry {
  lastKey = Math.max(Date.now(), lastKey + 1);
  const entry = { key: lastKey, goBack };
  queueChange(() => {
    entries.push(entry);
    window.history.pushState({ ...window.history.state, modalKey: entry.key }, '');
  });
  return entry;
}

// For a modal that closed or went back some other way than by Back. After Back its entry is already gone, and this does
// nothing.
export function removeModalHistoryEntry(entry: ModalHistoryEntry): Promise<void> {
  return queueChange(async () => {
    const isTop = entries.at(-1) === entry;
    entries = entries.filter((x) => x !== entry);
    if (isTop) {
      await leaveEntries(1);
    }
  });
}

// For the router to call before it leaves a page. A link in a modal leaves from the page's own entry, or coming back
// would land on the modal's, with no modal.
export function removeAllModalHistoryEntries(): Promise<void> {
  return queueChange(async () => {
    const count = entries.length;
    entries = [];
    if (count > 0) {
      await leaveEntries(count);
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

  // A modal's entry has its page's position and URL. A link within the page (#id) has the position too, but not the URL.
  if (event.state?.position !== routerHistory.state.position || event.state.current !== routerHistory.state.current) {
    // To another page, or another part of this one, for the router. Another page takes the modals with it.
    entries = [];
    return;
  }

  event.stopImmediatePropagation();
  // The entry moved to may be one whose modal has gone. Those past it have been left, and after a move forward there are none.
  const movedTo = event.state.modalKey ?? 0;
  const left = entries.filter((x) => x.key > movedTo);
  entries = entries.filter((x) => x.key <= movedTo);
  left.reverse().forEach((x) => x.goBack(event.hasUAVisualTransition ?? false));
}

export function createWebHistoryWithModals(): RouterHistory {
  // Added before the router's history adds its own listener, to run first and keep these moves from it. The window's
  // listeners run in the order they were added, even a capturing one.
  window.addEventListener('popstate', (event) => onPopState(event, routerHistory));
  const routerHistory = createWebHistory();
  return routerHistory;
}
