import { beforeEach, describe, expect, it } from 'vitest';
import { createPinia, setActivePinia } from 'pinia';

import type { BasicDataViewModel, LeagueSlotRequest, LeagueSlotRequirementsViewModel, LeagueSlotViewModel } from '@/api/clients';
import { useInterLeagueStore } from '@/store/interLeagueStore';
import { getSlotBackground, getSlotColor, resizeSlots, slotRequestFromViewModel } from '@/utilities/leagueSlots';
import { slotRequest } from './slotRequest';

function slot(id: string, requiredTags: string[] = [], slotName?: string): LeagueSlotRequest {
  return slotRequest({ leagueSlotID: id, slotName }, { requiredTags });
}

function resizedIDs(slots: LeagueSlotRequest[], count: number): string[] {
  return resizeSlots(slots, count).map((x) => x.leagueSlotID ?? 'new');
}

describe('slotRequestFromViewModel', () => {
  // Edit League sends back every slot it loaded, so a setting missing here would be cleared by the next save.
  it('keeps every setting of the slot', () => {
    // Required makes a new setting a type error here until it is added.
    const requirements: Required<LeagueSlotRequirementsViewModel> = {
      mustBeReleasedBeforeOrOnDate: '2027-09-30',
      mustBeReleasedAfterOrOnDate: '2027-04-01',
      requiredTags: ['NewGame'],
      bannedTags: ['Remake']
    };
    const settings: Required<Omit<LeagueSlotViewModel, 'counterPick' | 'slotNumber'>> = {
      leagueSlotID: 'a',
      slotName: 'Summer Game',
      slotShortName: 'SUM',
      slotDescription: 'A game from the summer shows',
      slotColor: 'aabbcc',
      usesCustomScores: true,
      opensStartingWithDraftID: 'draft',
      canBeFilledStartingOnDate: '2027-03-01',
      cannotBeFilledStartingOnDate: '2027-08-01',
      requirements
    };

    expect(slotRequestFromViewModel({ ...settings, counterPick: false, slotNumber: 1 })).toEqual(settings);
  });
});

describe('getSlotColor and getSlotBackground', () => {
  beforeEach(() => {
    setActivePinia(createPinia());
    const masterGameTags = [
      { name: 'Port', badgeColor: '111111' },
      { name: 'Remake', badgeColor: '222222' }
    ];
    useInterLeagueStore().basicData = { masterGameTags } as unknown as BasicDataViewModel;
  });

  const counterPickStripes = 'linear-gradient(135deg, #aa1e1e 0%, #aa1e1e 50%,#222222 50%, #222222 100%)';
  const flexCounterPickStripes = 'linear-gradient(135deg, #aa1e1e 0%, #aa1e1e 25%,#aa1e1e 25%, #aa1e1e 50%,#111111 50%, #111111 75%,#222222 75%, #222222 100%)';
  const flexStripes = 'linear-gradient(135deg, #111111 0%, #111111 50%,#222222 50%, #222222 100%)';

  it.each([
    { kind: 'a regular slot', requiredTags: [], counterPick: false, color: '#cccccc', background: { backgroundColor: '#cccccc' } },
    { kind: 'a counter pick', requiredTags: [], counterPick: true, color: '#aa1e1e', background: { backgroundColor: '#aa1e1e' } },
    { kind: 'a counter pick with one tag', requiredTags: ['Remake'], counterPick: true, color: '#aa1e1e', background: { backgroundImage: counterPickStripes } },
    { kind: 'a flex counter pick', requiredTags: ['Port', 'Remake'], counterPick: true, color: '#aa1e1e', background: { backgroundImage: flexCounterPickStripes } },
    { kind: 'a slot with one tag', requiredTags: ['Remake'], counterPick: false, color: '#222222', background: { backgroundColor: '#222222' } },
    { kind: 'a flex slot', requiredTags: ['Port', 'Remake'], counterPick: false, color: '#111111', background: { backgroundImage: flexStripes } }
  ])('uses the color set for $kind in place of its usual one', ({ requiredTags, counterPick, color, background }) => {
    const usual = { ...slotRequest({}, { requiredTags }), counterPick };
    expect(getSlotColor(usual)).toBe(color);
    expect(getSlotBackground(usual)).toMatchObject(background);

    const colored = { ...usual, slotColor: '12ab34' };
    expect(getSlotColor(colored)).toBe('#12ab34');
    expect(getSlotBackground(colored)).toEqual({ backgroundColor: '#12ab34' });
  });

  it.each([
    { requiredTags: [], counterPick: false },
    { requiredTags: ['Remake'], counterPick: false },
    { requiredTags: ['Remake'], counterPick: true }
  ])('is the same with banned tags as without, requiring $requiredTags, counter pick: $counterPick', ({ requiredTags, counterPick }) => {
    const withoutBan = { ...slotRequest({}, { requiredTags }), counterPick };
    const withBan = { ...slotRequest({}, { requiredTags, bannedTags: ['Port'] }), counterPick };
    expect(getSlotColor(withBan)).toBe(getSlotColor(withoutBan));
    expect(getSlotBackground(withBan)).toEqual(getSlotBackground(withoutBan));
  });
});

describe('resizeSlots', () => {
  const slots = [slot('a'), slot('b'), slot('c', ['Remake']), slot('d', ['ExpansionPack'])];

  it('adds new slots after the last slot without requirements', () => {
    expect(resizedIDs(slots, 6)).toEqual(['a', 'b', 'new', 'new', 'c', 'd']);
  });

  it('treats a slot that bans tags as one with requirements', () => {
    const withBan = [slot('a'), slotRequest({ leagueSlotID: 'b' }, { bannedTags: ['Port'] })];
    expect(resizedIDs(withBan, 3)).toEqual(['a', 'new', 'b']);
    expect(resizedIDs(withBan, 1)).toEqual(['b']);
  });

  it('adds new slots at the start when every slot has requirements', () => {
    expect(resizedIDs([slot('c', ['Remake'])], 2)).toEqual(['new', 'c']);
  });

  it('adds new slots to an empty list', () => {
    expect(resizedIDs([], 2)).toEqual(['new', 'new']);
  });

  it('removes the last slots without requirements first', () => {
    expect(resizedIDs(slots, 3)).toEqual(['a', 'c', 'd']);
  });

  it('removes the last slots with requirements once no others are left', () => {
    expect(resizedIDs(slots, 1)).toEqual(['c']);
  });

  it('removes unnamed slots before named ones, and named ones before those with requirements', () => {
    const withName = [slot('a'), slot('b', [], 'Wildcard'), slot('c', ['Remake'])];
    expect(resizedIDs(withName, 2)).toEqual(['b', 'c']);
    expect(resizedIDs(withName, 1)).toEqual(['c']);
  });

  it.each([{ slotShortName: 'WILD' }, { slotDescription: 'Anything goes' }, { slotColor: 'aabbcc' }, { usesCustomScores: true }, { opensStartingWithDraftID: 'draft' }])('removes unedited slots before one with only %o', (settings) => {
    const withOneEdited = [slotRequest({ leagueSlotID: 'a' }), slotRequest({ leagueSlotID: 'b', ...settings })];
    expect(resizedIDs(withOneEdited, 1)).toEqual(['b']);
  });

  it('keeps every slot when the count is unchanged', () => {
    expect(resizeSlots(slots, 4)).toEqual(slots);
  });
});
