import { afterEach, beforeAll, describe, expect, it, vi } from 'vitest';
import { createRouter } from 'vue-router';
import { addModalHistoryEntry, createWebHistoryWithModals, removeAllModalHistoryEntries, removeModalHistoryEntry } from '@/utilities/modalHistory';

const page = { render: () => null };
const router = createRouter({
  history: createWebHistoryWithModals(),
  routes: [
    { path: '/', component: page },
    { path: '/league', component: page },
    { path: '/game', component: page }
  ]
});
const navigations: string[] = [];

async function goBack(): Promise<void> {
  window.history.back();
  // Long enough to move and for the router to navigate. Waiting for popstate won't do: a modal's is stopped.
  await new Promise((resolve) => setTimeout(resolve, 50));
}

async function openModal() {
  const close = vi.fn();
  const entry = addModalHistoryEntry(close);
  await vi.waitFor(() => expect(window.history.state.modalKey).toBe(entry.key));
  return { close, entry };
}

describe('modalHistory', () => {
  beforeAll(async () => {
    router.beforeResolve(removeAllModalHistoryEntries);
    router.afterEach((to) => {
      navigations.push(to.path);
    });
    await router.push('/');
  });

  afterEach(async () => {
    await router.push('/');
  });

  async function startOnLeague(): Promise<void> {
    await router.push('/league');
    navigations.length = 0;
  }

  it('closes the modal on Back, without the router navigating', async () => {
    await startOnLeague();
    const modal = await openModal();

    await goBack();

    expect(modal.close).toHaveBeenCalledOnce();
    expect(window.history.state.modalKey).toBeUndefined();
    expect(navigations).toEqual([]);

    await goBack();
    expect(router.currentRoute.value.path).toBe('/');
  });

  it('leaves no entry behind when the modal is closed another way', async () => {
    await startOnLeague();
    const modal = await openModal();

    await removeModalHistoryEntry(modal.entry);
    expect(modal.close).not.toHaveBeenCalled();
    expect(navigations).toEqual([]);

    await goBack();
    expect(router.currentRoute.value.path).toBe('/');
  });

  it('leaves Back from a link within the page to the router', async () => {
    await startOnLeague();
    window.location.hash = '#standings';
    await vi.waitFor(() => expect(router.currentRoute.value.hash).toBe('#standings'));

    await goBack();

    expect(router.currentRoute.value.fullPath).toBe('/league');
  });

  it('closes nothing on Forward to a step that has been left', async () => {
    await startOnLeague();
    const modal = await openModal();
    const step = await openModal();
    await goBack();
    expect(step.close).toHaveBeenCalledOnce();

    window.history.forward();
    await new Promise((resolve) => setTimeout(resolve, 50));

    expect(modal.close).not.toHaveBeenCalled();
  });

  it('closes one modal at a time when one opens over another', async () => {
    await startOnLeague();
    const lower = await openModal();
    const upper = await openModal();

    await goBack();
    expect(upper.close).toHaveBeenCalledOnce();
    expect(lower.close).not.toHaveBeenCalled();

    await goBack();
    expect(lower.close).toHaveBeenCalledOnce();
    expect(router.currentRoute.value.path).toBe('/league');
  });

  it('keeps a modal opened as another closes', async () => {
    await startOnLeague();
    const first = await openModal();

    removeModalHistoryEntry(first.entry);
    const second = await openModal();
    expect(second.close).not.toHaveBeenCalled();

    await goBack();
    expect(second.close).toHaveBeenCalledOnce();
    expect(router.currentRoute.value.path).toBe('/league');
  });

  it('comes straight back to the page after following a link in a modal', async () => {
    await startOnLeague();
    await openModal();

    await router.push('/game');
    expect(router.currentRoute.value.path).toBe('/game');

    await goBack();
    expect(router.currentRoute.value.path).toBe('/league');
    expect(window.history.state.modalKey).toBeUndefined();

    await goBack();
    expect(router.currentRoute.value.path).toBe('/');
  });

  it('closes a modal opened again after going forward onto the entry of one closed', async () => {
    await startOnLeague();
    await openModal();
    await goBack();
    window.history.forward();
    await vi.waitFor(() => expect(window.history.state.modalKey).toBeDefined());
    const modal = await openModal();

    await goBack();

    expect(modal.close).toHaveBeenCalledOnce();
    expect(navigations).toEqual([]);
  });
});
