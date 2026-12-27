import { beforeEach, describe, expect, it } from 'vitest';
import { createPinia, setActivePinia } from 'pinia';
import { mount } from '@vue/test-utils';

import type { PublisherSlotViewModel } from '@/api/clients';
import type { GameTableLeagueYear } from '@/types/gameTableLeagueYear';
import LockedSlotIcon from '@/components/league/gameTables/lockedSlotIcon.vue';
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
    { kind: 'an empty slot whose draft has not started', playStarted: false, publisherGame: undefined, locked: true },
    { kind: 'an empty slot whose draft has started', playStarted: true, publisherGame: undefined, locked: false },
    { kind: 'a slot that has a game', playStarted: false, publisherGame: { gameName: 'Game' }, locked: false }
  ])('locked: $locked for $kind', ({ playStarted, publisherGame, locked }) => {
    const gameSlot = { leagueSlot: { ...slotRequest({ opensStartingWithDraftID: 'fall' }), counterPick: false }, publisherGame } as unknown as PublisherSlotViewModel;
    const drafts = [{ draftID: 'fall', name: 'Fall Draft', playStarted }];
    const leagueYear = { drafts, settings: { hasSpecialSlots: true }, supportedYear: { finished: false } } as unknown as GameTableLeagueYear;
    const wrapper = mount(MinimalPlayerGameSlotRow, { props: { gameSlot, leagueYear }, global: { stubs: { SlotTypeBadge: true, LockedSlotIcon: true } } });
    expect(wrapper.classes('locked-slot')).toBe(locked);
    expect(wrapper.findComponent(LockedSlotIcon).exists()).toBe(locked);
  });
});
