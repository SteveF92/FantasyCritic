import { describe, expect, it } from 'vitest';
import type { LeagueYearSettingsRequest } from '@/api/clients';
import { changedSections, isOneShot, type EditLeagueYearForm } from '@/utilities/editLeagueForm';
import { computePreset } from '@/utilities/leagueCreationPresets';
import { resizeSlots } from '@/utilities/leagueSlots';

function buildForm(): EditLeagueYearForm {
  const { settings, drafts } = computePreset('Standard', 'Standard', 6, 2027, 1);
  return { leagueYearName: '', leagueYearSettings: settings, firstDraft: drafts[0] };
}

function changesFrom(change: (form: EditLeagueYearForm) => void): string[] {
  const current = structuredClone(buildForm());
  change(current);
  return changedSections(buildForm(), current);
}

function changesToSettings(changes: Partial<LeagueYearSettingsRequest>): string[] {
  return changesFrom((form) => Object.assign(form.leagueYearSettings, changes));
}

describe('changedSections', () => {
  it('finds nothing in an untouched form', () => {
    expect(changesFrom(() => {})).toEqual([]);
  });

  it('names the section each change is in', () => {
    expect(changesFrom((form) => (form.leagueYearName = 'Season Two'))).toEqual(['roster']);
    expect(changesFrom((form) => (form.firstDraft!.scheduledDate = '2027-01-15'))).toEqual(['draft']);
    expect(changesToSettings({ enableBids: false })).toEqual(['inSeason']);
    expect(changesToSettings({ mightReleaseDroppableDate: '2027-10-01' })).toEqual(['advanced']);
    expect(changesToSettings({ minimumBidAmount: 5, scoringSystem: 'HalfBonus' })).toEqual(['inSeason', 'advanced']);
  });

  it('treats an emptied optional field as never filled in', () => {
    expect(changesFrom((form) => (form.leagueYearName = '  '))).toEqual([]);
    expect(changesFrom((form) => (form.firstDraft!.scheduledDate = ''))).toEqual([]);
    expect(changesFrom((form) => (form.leagueYearSettings.slots.standardGameSlots[0].slotName = ''))).toEqual([]);
  });

  it('counts emptying a number as a change', () => {
    expect(changesFrom((form) => (form.firstDraft!.gamesToDraft = Number.NaN))).toEqual(['draft']);
    expect(changesFrom((form) => ((form.leagueYearSettings.minimumBidAmount as number | string) = ''))).toEqual(['inSeason']);
  });

  it('ignores the order of banned tags, but not of slots', () => {
    expect(changesFrom((form) => form.leagueYearSettings.tags.banned.reverse())).toEqual([]);
    expect(changesFrom((form) => form.leagueYearSettings.tags.banned.pop())).toEqual(['roster']);

    const slot = (slotName: string) => ({ leagueSlotID: undefined, slotName, requirements: { requiredTags: [] } });
    const withSlots = (names: string[]) => {
      const form = buildForm();
      form.leagueYearSettings.slots.standardGameSlots = names.map(slot);
      return form;
    };
    expect(changedSections(withSlots(['A', 'B']), withSlots(['B', 'A']))).toEqual(['roster']);
  });

  it('finds nothing once a slot is added and removed again', () => {
    const slots = (form: EditLeagueYearForm) => form.leagueYearSettings.slots.standardGameSlots;
    expect(changesFrom((form) => (form.leagueYearSettings.slots.standardGameSlots = resizeSlots(slots(form), slots(form).length + 1)))).toEqual(['roster']);
    expect(
      changesFrom((form) => {
        const count = slots(form).length;
        form.leagueYearSettings.slots.standardGameSlots = resizeSlots(resizeSlots(slots(form), count + 1), count);
      })
    ).toEqual([]);
  });
});

describe('isOneShot', () => {
  function buildOneShotForm(): EditLeagueYearForm {
    const { settings, drafts } = computePreset('One Shot', 'Standard', 6, 2027);
    return { leagueYearName: '', leagueYearSettings: settings, firstDraft: drafts[0] };
  }

  function isOneShotWith(changes: Partial<LeagueYearSettingsRequest>): boolean {
    const form = buildOneShotForm();
    Object.assign(form.leagueYearSettings, changes);
    return isOneShot(form);
  }

  it('is true for a league made as One Shot, and false for the others', () => {
    expect(isOneShot(buildOneShotForm())).toBe(true);
    expect(isOneShot(buildForm())).toBe(false);
    expect(isOneShot({ ...buildOneShotForm(), firstDraft: null })).toBe(false);
  });

  it.each<Partial<LeagueYearSettingsRequest>>([
    { enableBids: true },
    { tradingSystem: 'Standard' },
    { grantSuperDrops: true },
    { willReleaseDroppableGames: 1 },
    { willNotReleaseDroppableGames: 1 },
    { unrestrictedReleaseStatusDroppableGames: 1 },
    { unlimitedWillReleaseDroppableGames: true },
    { unlimitedWillNotReleaseDroppableGames: true },
    { unlimitedUnrestrictedReleaseStatusDroppableGames: true }
  ])('ends with %o', (changes) => {
    expect(isOneShotWith(changes)).toBe(false);
  });

  it('ends when the draft no longer fills the roster, until it does again', () => {
    for (const [slots, toDraft] of [
      ['standardGameSlots', 'gamesToDraft'],
      ['counterPickSlots', 'counterPicksToDraft']
    ] as const) {
      const form = buildOneShotForm();
      const lists = form.leagueYearSettings.slots;
      lists[slots] = resizeSlots(lists[slots], lists[slots].length + 1);
      expect(isOneShot(form)).toBe(false);
      form.firstDraft![toDraft]++;
      expect(isOneShot(form)).toBe(true);
    }
  });

  it('ignores the settings that only matter with bids or drops', () => {
    expect(isOneShotWith({ minimumBidAmount: 5, pickupSystem: 'SecretBidding', dropOnlyDraftGames: true, counterPicksBlockDrops: true })).toBe(true);
  });
});
