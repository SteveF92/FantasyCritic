export type SlideDirection = 'forward' | 'back';

let latestTransition: ViewTransition | null = null;

// Slides an element's old contents out and its new ones in, as a phone does between pages. The browser animates pictures
// of the two, so the update is free to replace or hide what it likes. The animation itself is in _modal.scss. Without
// support for it, or for someone who asked for less motion, it only updates. Resolves once the update is done.
export async function slideTransition(element: HTMLElement, direction: SlideDirection, update: () => Promise<void>): Promise<void> {
  if (!('startViewTransition' in document) || window.matchMedia('(prefers-reduced-motion: reduce)').matches) {
    await update();
    return;
  }

  const root = document.documentElement;
  element.style.viewTransitionName = 'slide';
  root.dataset.slide = direction;
  const transition = document.startViewTransition(update);

  const cleanUp = (): void => {
    // Another slide may have started before this one ended.
    if (latestTransition === transition) {
      element.style.viewTransitionName = '';
      delete root.dataset.slide;
    }
  };
  latestTransition = transition;
  transition.finished.then(cleanUp, cleanUp);
  // It rejects if the browser skips the animation, which isn't an error: the update still happens.
  transition.ready.catch(() => {});

  await transition.updateCallbackDone;
}
