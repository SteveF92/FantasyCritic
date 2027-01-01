import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { createPinia, setActivePinia } from 'pinia';
import { ApiException, leagueClient } from '@/api/clients';
import type { LeagueYearViewModel, PublisherViewModel } from '@/api/clients';
import { usePublisherStore } from '@/store/publisherStore';
import { slotRequest } from '../slotRequest';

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

describe('publisherStore where a held game can go', () => {
  beforeEach(() => {
    setActivePinia(createPinia());
    vi.useFakeTimers({ now: new Date('2027-06-15T16:00:00Z'), toFake: ['Date'] });
  });

  afterEach(() => {
    vi.useRealTimers();
  });

  type Slots = NonNullable<ReturnType<typeof usePublisherStore>['editableGameSlots']>;

  const open = { cannotBeFilledStartingOnDate: '2027-07-01' };
  const closed = { cannotBeFilledStartingOnDate: '2027-06-15' };
  const notOpenYet = { canBeFilledStartingOnDate: '2027-07-01' };
  const waitsForDraft = { opensStartingWithDraftID: 'fall' };

  // Each slot is named for its place in the list. Games are named for the slot they start in.
  function storeWithSlots(slots: { settings?: object; counterPick?: boolean; empty?: boolean }[], fallDraftStarted = false) {
    const store = usePublisherStore();
    const gameSlots = slots.map(({ settings, counterPick = false, empty = false }, index) => ({
      leagueSlot: { ...slotRequest(), ...settings, leagueSlotID: `slot${index}`, counterPick },
      publisherGame: empty ? undefined : { publisherGameID: `game${index}` }
    })) as unknown as Slots;
    const leagueYear = { drafts: [{ draftID: 'fall', playStarted: fallDraftStarted }] } as unknown as LeagueYearViewModel;
    store._initializeInternal({ publisherID, gameSlots, formerGames: [] } as unknown as PublisherViewModel, leagueYear);
    store.enterMoveMode();
    return store;
  }

  function openTargets(store: ReturnType<typeof usePublisherStore>, heldIndex: number) {
    store.holdGame(store.editableGameSlots![heldIndex]);
    return store.editableGameSlots!.map((slot) => store.heldGameCanMoveTo(slot));
  }

  it.each([
    { kind: 'an open slot', settings: open, allowed: true },
    { kind: 'a closed slot', settings: closed, allowed: false },
    { kind: 'a slot before its opening date', settings: notOpenYet, allowed: false },
    { kind: 'a slot waiting for a draft', settings: waitsForDraft, allowed: false }
  ])('$kind: $allowed, empty or not, and no swap out of it either', ({ settings, allowed }) => {
    const store = storeWithSlots([{}, { settings, empty: true }, { settings }]);
    expect(openTargets(store, 0)).toEqual([true, allowed, allowed]);
    expect(openTargets(store, 2)).toEqual([allowed, allowed, true]);
  });

  it('opens a slot once its draft has started', () => {
    expect(openTargets(storeWithSlots([{}, { settings: waitsForDraft, empty: true }], true), 0)).toEqual([true, true]);
  });

  it('lets a game leave a closed slot and come back, but no other game take its place', () => {
    const store = storeWithSlots([{ settings: closed }, { empty: true }, {}]);
    expect(openTargets(store, 0)).toEqual([true, true, false]);
    store.moveGame(store.editableGameSlots![1]);

    expect(openTargets(store, 2)).toEqual([false, true, true]);
    expect(openTargets(store, 1)).toEqual([true, true, true]);
  });

  it('keeps counter picks and standard games apart', () => {
    expect(openTargets(storeWithSlots([{}, { counterPick: true, empty: true }]), 0)).toEqual([true, false]);
  });
});
