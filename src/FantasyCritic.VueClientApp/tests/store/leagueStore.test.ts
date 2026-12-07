import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { createPinia, setActivePinia } from 'pinia';
import { leagueClient, type LeagueYearViewModel } from '@/api/clients';
import { useLeagueStore } from '@/store/leagueStore';

function finishedDraft(draftNumber: number) {
  return {
    draftNumber,
    playStatus: 'DraftFinal',
    scheduledDate: undefined,
    draftOrderSet: true,
    playStarted: true,
    draftIsActive: false,
    draftIsPaused: false,
    draftFinished: true,
    readyToSetDraftOrder: false
  };
}

function activeDraft(draftNumber: number) {
  return { ...finishedDraft(draftNumber), playStatus: 'Drafting', draftIsActive: true, draftFinished: false };
}

function pendingDraft(draftNumber: number, overrides = {}) {
  return { ...finishedDraft(draftNumber), playStatus: 'NotStartedDraft', draftOrderSet: false, playStarted: false, draftFinished: false, ...overrides };
}

function leagueYear(overrides = {}) {
  return {
    enableBids: true,
    underReview: false,
    supportedYear: { finished: false },
    settings: { pickupSystem: 'SecretBidding', tradingSystem: 'Standard', oneShotMode: false, hasSpecialSlots: false },
    drafts: [finishedDraft(1)],
    publishers: [],
    publicBiddingGames: null,
    ...overrides
  };
}

function storeWith(overrides = {}) {
  const store = useLeagueStore();
  store.leagueYear = leagueYear(overrides) as unknown as LeagueYearViewModel;
  return store;
}

beforeEach(() => {
  setActivePinia(createPinia());
});

describe('refreshLeagueYear', () => {
  const version = (leagueName: string) => leagueYear({ league: { leagueName } }) as unknown as LeagueYearViewModel;

  // Two refreshes at once, each answered when the test says.
  function refreshTwice() {
    const answers: { resolve: (value: LeagueYearViewModel) => void; reject: (error: Error) => void }[] = [];
    vi.spyOn(leagueClient, 'getLeagueYear').mockImplementation(() => new Promise((resolve, reject) => answers.push({ resolve, reject })));
    const store = storeWith();
    const refreshes = [store.refreshLeagueYear(), store.refreshLeagueYear()];
    return { store, answers, refreshes };
  }

  afterEach(() => {
    vi.restoreAllMocks();
  });

  it('takes each answer that comes in order', async () => {
    const { store, answers, refreshes } = refreshTwice();
    answers[0].resolve(version('first'));
    await refreshes[0];
    expect(store.requiredLeague.leagueName).toBe('first');
    answers[1].resolve(version('second'));
    await refreshes[1];
    expect(store.requiredLeague.leagueName).toBe('second');
  });

  it("ignores an answer that comes after a later request's", async () => {
    const { store, answers, refreshes } = refreshTwice();
    answers[1].resolve(version('second'));
    await refreshes[1];
    answers[0].resolve(version('first'));
    await refreshes[0];
    expect(store.requiredLeague.leagueName).toBe('second');
  });

  it("ignores a failure that comes after a later request's answer", async () => {
    const { store, answers, refreshes } = refreshTwice();
    answers[1].resolve(version('second'));
    await refreshes[1];
    answers[0].reject(new Error('offline'));
    await refreshes[0];
    expect(store.hasError).toBe(false);
  });
});

describe('league year errors', () => {
  afterEach(() => {
    vi.restoreAllMocks();
  });

  it('clears the error from a failed refresh when a later one works', async () => {
    const answer = leagueYear({ league: { leagueName: 'League' } }) as unknown as LeagueYearViewModel;
    vi.spyOn(leagueClient, 'getLeagueYear').mockRejectedValueOnce(new TypeError('Failed to fetch')).mockResolvedValueOnce(answer);
    const store = storeWith();

    await store.refreshLeagueYear();
    expect(store.hasError).toBe(true);

    await store.refreshLeagueYear();
    expect(store.hasError).toBe(false);
  });

  it('ignores an answer for a league that has been left', async () => {
    let resolve: (value: LeagueYearViewModel) => void = () => {};
    vi.spyOn(leagueClient, 'getLeagueYear').mockImplementation(() => new Promise((x) => (resolve = x)));
    const store = storeWith();
    const refresh = store.refreshLeagueYear();

    store.clearLeagueStoreData();
    resolve(leagueYear({ league: { leagueName: 'Left' } }) as unknown as LeagueYearViewModel);
    await refresh;

    expect(store.leagueYear).toBeNull();
  });
});

describe('playersWithoutPublishers', () => {
  it('is the players who have joined and have no publisher', () => {
    const joined = { userID: 'joined' };
    const players = [
      { user: { userID: 'has-publisher' }, publisher: { publisherID: 'first' } },
      { user: joined, publisher: null },
      { user: null, publisher: null, inviteID: 'invited' },
      { user: null, publisher: { publisherID: 'no-player' } }
    ];
    expect(storeWith({ players }).playersWithoutPublishers).toEqual([joined]);
  });
});

describe('disconnectablePublishers', () => {
  it("is the publishers with a player, other than the manager's", () => {
    const player = { publisherID: 'player', userID: 'player' };
    const publishers = [{ publisherID: 'manager', userID: 'manager' }, player, { publisherID: 'no-player', userID: null }];
    expect(storeWith({ publishers, league: { leagueManager: { userID: 'manager' } } }).disconnectablePublishers).toEqual([player]);
  });
});

describe('counterPickBiddingAllowed', () => {
  const semiPublicCounterPicks = { pickupSystem: 'SemiPublicBiddingSemiPublicCounterPicks' };

  it('is false before the first draft finishes', () => {
    expect(storeWith({ drafts: [pendingDraft(1)] }).counterPickBiddingAllowed).toBe(false);
  });

  it('is false during a draft', () => {
    expect(storeWith({ drafts: [finishedDraft(1), activeDraft(2)] }).counterPickBiddingAllowed).toBe(false);
  });

  it('is false when bids are disabled', () => {
    expect(storeWith({ enableBids: false }).counterPickBiddingAllowed).toBe(false);
  });

  it('is true for pickup systems without semi-public counter picks', () => {
    const store = storeWith({ settings: { pickupSystem: 'SemiPublicBidding' }, publicBiddingGames: { anyHiddenCounterPickBids: false } });
    expect(store.counterPickBiddingAllowed).toBe(true);
  });

  it('is true with semi-public counter picks before the public bidding reveal', () => {
    expect(storeWith({ settings: semiPublicCounterPicks, publicBiddingGames: null }).counterPickBiddingAllowed).toBe(true);
  });

  it('stays open after the reveal while something is already being counter picked', () => {
    expect(storeWith({ settings: semiPublicCounterPicks, publicBiddingGames: { anyHiddenCounterPickBids: true } }).counterPickBiddingAllowed).toBe(true);
  });

  it('is closed after the reveal while nothing is being counter picked', () => {
    expect(storeWith({ settings: semiPublicCounterPicks, publicBiddingGames: { anyHiddenCounterPickBids: false } }).counterPickBiddingAllowed).toBe(false);
  });
});

describe('dropsAllowed', () => {
  const noDrops = {
    oneShotMode: false,
    willReleaseDroppableGames: 0,
    willNotReleaseDroppableGames: 0,
    unrestrictedReleaseStatusDroppableGames: 0,
    unlimitedWillReleaseDroppableGames: false,
    unlimitedWillNotReleaseDroppableGames: false,
    unlimitedUnrestrictedReleaseStatusDroppableGames: false,
    grantSuperDrops: false
  };

  it('is false in a league with no drops, where super drops can still be used', () => {
    const store = storeWith({ settings: noDrops });
    expect(store.dropsAllowed).toBe(false);
    expect(store.superDropsAllowed).toBe(true);
  });

  it.each([
    { willReleaseDroppableGames: 1 },
    { willNotReleaseDroppableGames: 1 },
    { unrestrictedReleaseStatusDroppableGames: 1 },
    { unlimitedWillReleaseDroppableGames: true },
    { unlimitedWillNotReleaseDroppableGames: true },
    { unlimitedUnrestrictedReleaseStatusDroppableGames: true },
    { grantSuperDrops: true }
  ])('is true with %o', (setting) => {
    expect(storeWith({ settings: { ...noDrops, ...setting } }).dropsAllowed).toBe(true);
  });

  it('is false during a draft', () => {
    const store = storeWith({ settings: { ...noDrops, willReleaseDroppableGames: 1 }, drafts: [finishedDraft(1), activeDraft(2)] });
    expect(store.dropsAllowed).toBe(false);
    expect(store.superDropsAllowed).toBe(false);
  });
});

describe('pending draft getters', () => {
  // Midday, well away from a daylight saving change, so day arithmetic is unambiguous.
  beforeEach(() => {
    vi.useFakeTimers();
    vi.setSystemTime(new Date(2026, 5, 10, 12, 0));
  });

  afterEach(() => {
    vi.useRealTimers();
  });

  function withSecondDraft(overrides = {}) {
    return storeWith({ drafts: [finishedDraft(1), pendingDraft(2, overrides)] });
  }

  describe('hasPendingOrActiveDraft', () => {
    it('is false when every draft is finished', () => {
      expect(storeWith().hasPendingOrActiveDraft).toBe(false);
    });

    it('is true with a pending draft', () => {
      expect(withSecondDraft().hasPendingOrActiveDraft).toBe(true);
    });

    it('is true with an active draft', () => {
      expect(storeWith({ drafts: [finishedDraft(1), activeDraft(2)] }).hasPendingOrActiveDraft).toBe(true);
    });
  });

  describe('pendingDraftIsWithinSevenDays', () => {
    it('is false with no scheduled date', () => {
      expect(withSecondDraft().pendingDraftIsWithinSevenDays).toBe(false);
    });

    it('is true seven days out', () => {
      expect(withSecondDraft({ scheduledDate: '2026-06-17' }).pendingDraftIsWithinSevenDays).toBe(true);
    });

    it('is false eight days out', () => {
      expect(withSecondDraft({ scheduledDate: '2026-06-18' }).pendingDraftIsWithinSevenDays).toBe(false);
    });
  });

  describe('pendingDraftIsToday', () => {
    it('is false with no scheduled date', () => {
      expect(withSecondDraft().pendingDraftIsToday).toBe(false);
    });

    // In the evening it's already the next day in UTC for a user in the Americas, and in the early morning it's still the
    // day before for one east of Greenwich.
    it.each([1, 12, 21])("is true only on the scheduled day in the user's time zone, at %i:00", (hour) => {
      vi.setSystemTime(new Date(2026, 5, 10, hour, 0));
      expect(withSecondDraft({ scheduledDate: '2026-06-09' }).pendingDraftIsToday).toBe(false);
      expect(withSecondDraft({ scheduledDate: '2026-06-10' }).pendingDraftIsToday).toBe(true);
      expect(withSecondDraft({ scheduledDate: '2026-06-11' }).pendingDraftIsToday).toBe(false);
    });
  });

  describe('pendingDraftIsOverdue', () => {
    it('is false with no scheduled date', () => {
      expect(withSecondDraft().pendingDraftIsOverdue).toBe(false);
    });

    it('is false on the scheduled day', () => {
      expect(withSecondDraft({ scheduledDate: '2026-06-10' }).pendingDraftIsOverdue).toBe(false);
    });

    it('is true the day after', () => {
      expect(withSecondDraft({ scheduledDate: '2026-06-09' }).pendingDraftIsOverdue).toBe(true);
    });
  });

  describe('pendingDraftIsImminent', () => {
    it('is false with no pending draft', () => {
      expect(storeWith().pendingDraftIsImminent).toBe(false);
    });

    it('is true for the first draft', () => {
      expect(storeWith({ drafts: [pendingDraft(1)] }).pendingDraftIsImminent).toBe(true);
    });

    it('is true when the draft order is set and no date is scheduled', () => {
      expect(withSecondDraft({ draftOrderSet: true }).pendingDraftIsImminent).toBe(true);
    });

    it('is false when the draft order is not set and no date is scheduled', () => {
      expect(withSecondDraft().pendingDraftIsImminent).toBe(false);
    });

    it('is true within seven days', () => {
      expect(withSecondDraft({ scheduledDate: '2026-06-17' }).pendingDraftIsImminent).toBe(true);
    });

    it('is false further out', () => {
      expect(withSecondDraft({ scheduledDate: '2026-06-18' }).pendingDraftIsImminent).toBe(false);
    });
  });

  describe('pendingDraftCalloutVisible', () => {
    it('is hidden with no pending draft', () => {
      expect(storeWith().pendingDraftCalloutVisible).toBe(false);
    });

    it('is hidden while another draft is active', () => {
      expect(storeWith({ drafts: [finishedDraft(1), activeDraft(2), pendingDraft(3)] }).pendingDraftCalloutVisible).toBe(false);
    });

    it('is shown for the first draft', () => {
      expect(storeWith({ drafts: [pendingDraft(1)] }).pendingDraftCalloutVisible).toBe(true);
    });

    it('is shown when overdue', () => {
      expect(withSecondDraft({ scheduledDate: '2026-06-09' }).pendingDraftCalloutVisible).toBe(true);
    });

    it('is shown within seven days', () => {
      expect(withSecondDraft({ scheduledDate: '2026-06-17' }).pendingDraftCalloutVisible).toBe(true);
    });

    it('is hidden further out', () => {
      expect(withSecondDraft({ scheduledDate: '2026-06-18' }).pendingDraftCalloutVisible).toBe(false);
    });

    it('is hidden when the draft order is set and no date is scheduled', () => {
      expect(withSecondDraft({ draftOrderSet: true }).pendingDraftCalloutVisible).toBe(false);
    });
  });
});
