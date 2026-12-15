import { beforeEach, describe, expect, it, vi } from 'vitest';
import { createPinia, setActivePinia } from 'pinia';
import { ApiException, leagueClient } from '@/api/clients';
import type { LeagueYearViewModel, PublisherViewModel } from '@/api/clients';
import { usePublisherStore } from '@/store/publisherStore';

const publisherID = '11111111-1111-1111-1111-111111111111';

function publisher() {
  return { publisherID, gameSlots: [], formerGames: [] } as unknown as PublisherViewModel;
}

function leagueYearWithPublisher() {
  return { publishers: [publisher()] } as unknown as LeagueYearViewModel;
}

function storeWithPublisher() {
  const store = usePublisherStore();
  store.publisher = publisher();
  return store;
}

function badRequest(message: string) {
  return new ApiException('Bad Request', 400, message, { 'content-type': 'text/plain; charset=utf-8' }, null);
}

describe('publisherStore move errors', () => {
  beforeEach(() => {
    setActivePinia(createPinia());
    vi.restoreAllMocks();
    vi.spyOn(leagueClient, 'getLeagueYearForPublisher').mockResolvedValue(leagueYearWithPublisher());
  });

  it('shows the server message when a move fails', async () => {
    vi.spyOn(leagueClient, 'reorderPublisherGames').mockRejectedValue(badRequest('You cannot move that game.'));
    const store = storeWithPublisher();

    await store.confirmPositions();

    expect(store.moveGameError).toBe('You cannot move that game.');
  });

  it('keeps the positions when the server never answers', async () => {
    vi.spyOn(leagueClient, 'reorderPublisherGames').mockRejectedValue(new ApiException('TypeError: Failed to fetch', 0, '', {}, null));
    const store = storeWithPublisher();
    store.moveMode = true;
    store.desiredPositions = { slot0: 'game' };

    await store.confirmPositions();

    expect(store.moveGameError).toBe('Something went wrong.');
    expect(store.moveMode).toBe(true);
    expect(store.desiredPositions).toEqual({ slot0: 'game' });
  });

  it('clears the error when a later move succeeds', async () => {
    vi.spyOn(leagueClient, 'reorderPublisherGames').mockRejectedValueOnce(badRequest('You cannot move that game.')).mockResolvedValueOnce(undefined);
    const store = storeWithPublisher();

    await store.confirmPositions();
    await store.confirmPositions();

    expect(store.moveGameError).toBe('');
  });

  it('clears the error when the store is cleared for another page', () => {
    const store = storeWithPublisher();
    store.moveGameError = 'You cannot move that game.';

    store.clearPublisherStoreData();

    expect(store.moveGameError).toBe('');
  });
});

describe('publisherStore confirming positions', () => {
  beforeEach(() => {
    setActivePinia(createPinia());
    vi.restoreAllMocks();
  });

  it("sends every slot after a cancel, even when nothing has moved since", () => {
    const store = storeWithPublisher();
    store.editableGameSlots = [
      { leagueSlot: { leagueSlotID: 'slot0' }, publisherGame: { publisherGameID: 'game' } },
      { leagueSlot: { leagueSlotID: 'slot1' } }
    ] as typeof store.editableGameSlots;
    store.cleanGameSlots = store.editableGameSlots;
    store.enterMoveMode();
    store.cancelMoveMode();

    store.enterMoveMode();

    expect(store.desiredPositions).toEqual({ slot0: 'game', slot1: null });
  });

  it('leaves the page alone when the user has gone to another publisher', async () => {
    const store = storeWithPublisher();
    vi.spyOn(leagueClient, 'reorderPublisherGames').mockImplementation(async () => {
      store.clearPublisherStoreData();
    });
    const reload = vi.spyOn(leagueClient, 'getLeagueYearForPublisher');

    await store.confirmPositions();

    expect(reload).not.toHaveBeenCalled();
    expect(store.publisher).toBeNull();
  });
});
