import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { createPinia, setActivePinia } from 'pinia';
import { mount } from '@vue/test-utils';

import type { PublisherSlotViewModel } from '@/api/clients';
import type { GameTableLeagueYear } from '@/types/gameTableLeagueYear';
import EmptySlotIcon from '@/components/league/gameTables/emptySlotIcon.vue';
import GameIconPopover from '@/components/league/gameTables/gameIconPopover.vue';
import MinimalPlayerGameSlotRow from '@/components/league/gameTables/minimalPlayerGameSlotRow.vue';
import SlotTypeBadge from '@/components/league/gameTables/slotTypeBadge.vue';
import { slotRequest } from '../../../slotRequest';

function mountRow(hasSpecialSlots: boolean, counterPick: boolean) {
  const gameSlot = { leagueSlot: { ...slotRequest(), counterPick } } as unknown as PublisherSlotViewModel;
  const leagueYear = { drafts: [], settings: { hasSpecialSlots }, supportedYear: { finished: false } } as unknown as GameTableLeagueYear;
  return mount(MinimalPlayerGameSlotRow, { props: { gameSlot, leagueYear }, global: { stubs: { GameNameColumn: true, SlotTypeBadge: true } } });
}

describe('minimalPlayerGameSlotRow', () => {
  beforeEach(() => {
    setActivePinia(createPinia());
  });

  afterEach(() => {
    vi.useRealTimers();
  });

  it.each([
    { kind: 'a slot in a league with special slots', hasSpecialSlots: true, counterPick: false },
    { kind: 'a counter pick', hasSpecialSlots: false, counterPick: true }
  ])('gives the badge of $kind a cell of its own', ({ hasSpecialSlots, counterPick }) => {
    const cells = mountRow(hasSpecialSlots, counterPick).findAll('td');
    expect(cells).toHaveLength(4);
    expect(cells[0].findComponent(SlotTypeBadge).exists()).toBe(true);
  });

  it('gives the game both columns when the slot shows no badge', () => {
    const wrapper = mountRow(false, false);
    expect(wrapper.findComponent(SlotTypeBadge).exists()).toBe(false);
    expect(wrapper.findAll('td').map((cell) => cell.attributes('colspan') ?? '1')).toEqual(['2', '1', '1']);
  });

  it.each([
    { kind: 'a real score is N/A', custom: true, game: { criticScore: 88, released: true }, shown: ['N/A', '--'] },
    { kind: 'a real score before release shows nothing', custom: true, game: { criticScore: 88 }, shown: ['', ''] },
    { kind: 'points from the league are beside an N/A', custom: true, game: { fantasyPoints: 12, manualBonusFantasyPoints: 12 }, shown: ['N/A', '12'] },
    { kind: 'a 0 from the league shows before release', custom: true, game: { fantasyPoints: 0, manualBonusFantasyPoints: 0 }, shown: ['N/A', '0'] },
    { kind: 'a score from the manager shows', custom: true, game: { criticScore: 90, manualCriticScore: true, fantasyPoints: 20 }, shown: ['90', '20'] },
    { kind: 'a usual slot shows the real score', custom: false, game: { criticScore: 88, fantasyPoints: 18, released: true }, shown: ['88', '18'] }
  ])('$kind (custom scores: $custom)', ({ custom, game, shown }) => {
    const gameSlot = { leagueSlot: { ...slotRequest({ usesCustomScores: custom }), counterPick: false }, publisherGame: { willRelease: true, ...game } } as unknown as PublisherSlotViewModel;
    const leagueYear = { drafts: [], settings: { hasSpecialSlots: true }, supportedYear: { finished: false } } as unknown as GameTableLeagueYear;
    const wrapper = mount(MinimalPlayerGameSlotRow, { props: { gameSlot, leagueYear }, global: { stubs: { GameNameColumn: true, SlotTypeBadge: true } } });
    expect(wrapper.findAll('.score-column').map((cell) => cell.text())).toEqual(shown);
  });

  it.each([
    { kind: 'an empty slot whose draft has not started', playStarted: false, publisherGame: undefined, locked: true },
    { kind: 'an empty slot whose draft has started', playStarted: true, publisherGame: undefined, locked: false },
    { kind: 'a slot that has a game', playStarted: false, publisherGame: { gameName: 'Game' }, locked: false }
  ])('locked: $locked for $kind', ({ playStarted, publisherGame, locked }) => {
    const gameSlot = { leagueSlot: { ...slotRequest(), opensStartingWithDraftID: 'fall', counterPick: false }, publisherGame } as unknown as PublisherSlotViewModel;
    const drafts = [{ draftID: 'fall', name: 'Fall Draft', playStarted }];
    const leagueYear = { drafts, settings: { hasSpecialSlots: true }, supportedYear: { finished: false } } as unknown as GameTableLeagueYear;
    const wrapper = mount(MinimalPlayerGameSlotRow, { props: { gameSlot, leagueYear }, global: { stubs: { SlotTypeBadge: true, EmptySlotIcon: true } } });
    expect(wrapper.classes('unfillable-slot')).toBe(locked);
    expect(wrapper.findComponent(EmptySlotIcon).exists()).toBe(locked);
  });

  it('says which draft a slot waits for, and which are for the first on a model publisher', () => {
    const gameSlot = { leagueSlot: { ...slotRequest(), opensStartingWithDraftID: 'fall', counterPick: false } } as unknown as PublisherSlotViewModel;
    const nameOf = (drafts: object[], isForFirstDraft: boolean, isModel = true) => {
      const modelLine = isModel ? { gameName: 'Regular Game 5', isForFirstDraft, showCounterPickWarning: false } : undefined;
      const leagueYear = { drafts, settings: { hasSpecialSlots: true }, supportedYear: { finished: false } } as unknown as GameTableLeagueYear;
      const wrapper = mount(MinimalPlayerGameSlotRow, { props: { gameSlot, leagueYear, modelLine }, global: { stubs: { SlotTypeBadge: true, EmptySlotIcon: true } } });
      return wrapper.findAll('td')[1].text();
    };
    const fallDraft = { draftID: 'fall', draftNumber: 2, name: 'Fall Draft', playStarted: false };
    expect(nameOf([fallDraft], false)).toBe('Regular Game 5(Unlocks in Draft 2)');
    expect(nameOf([fallDraft], false, false)).toBe('(Unlocks in Draft 2)');
    expect(nameOf([{ ...fallDraft, playStarted: true }], false, false)).toBe('');
    expect(nameOf([], true)).toBe('Regular Game 5First Draft');
    expect(nameOf([], false)).toBe('Regular Game 5');
  });

  it('keeps a slot that will close clear of bars until it does', () => {
    vi.useFakeTimers({ now: new Date('2027-07-31T16:00:00Z'), toFake: ['Date'] });
    const gameSlot = { leagueSlot: { ...slotRequest({ cannotBeFilledStartingOnDate: '2027-08-01' }), counterPick: false } } as unknown as PublisherSlotViewModel;
    const leagueYear = { drafts: [], settings: { hasSpecialSlots: true }, supportedYear: { finished: false } } as unknown as GameTableLeagueYear;
    const mountSlot = () => mount(MinimalPlayerGameSlotRow, { props: { gameSlot, leagueYear }, global: { stubs: { SlotTypeBadge: true, GameIconPopover: true } } });

    const open = mountSlot();
    expect(open.classes('unfillable-slot')).toBe(false);
    expect(open.findComponent(GameIconPopover).props('icon')).toBe('calendar-day');

    vi.setSystemTime(new Date('2027-08-01T16:00:00Z'));
    const closed = mountSlot();
    expect(closed.classes('unfillable-slot')).toBe(true);
    expect(closed.findComponent(GameIconPopover).props('icon')).toBe('calendar-xmark');
  });

  it('marks a slot whose last release date has come, clear of the bars since it can still take a released game', () => {
    vi.useFakeTimers({ now: new Date('2027-06-29T16:00:00Z'), toFake: ['Date'] });
    const gameSlot = { leagueSlot: { ...slotRequest({}, { mustBeReleasedBeforeOrOnDate: '2027-06-30' }), counterPick: false } } as unknown as PublisherSlotViewModel;
    const leagueYear = { drafts: [], settings: { hasSpecialSlots: true }, supportedYear: { finished: false } } as unknown as GameTableLeagueYear;
    const mountSlot = () => mount(MinimalPlayerGameSlotRow, { props: { gameSlot, leagueYear }, global: { stubs: { SlotTypeBadge: true, GameIconPopover: true } } });
    expect(mountSlot().findComponent(GameIconPopover).exists()).toBe(false);

    vi.setSystemTime(new Date('2027-06-30T16:00:00Z'));
    const missed = mountSlot();
    expect(missed.classes('unfillable-slot')).toBe(false);
    expect(missed.findComponent(GameIconPopover).props('icon')).toBe('calendar-xmark');
  });
});
