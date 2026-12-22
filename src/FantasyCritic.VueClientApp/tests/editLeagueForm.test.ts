import { describe, expect, it } from 'vitest';
import type { LeagueYearSettingsRequest } from '@/api/clients';
import { changedSections, type EditLeagueYearForm } from '@/utilities/editLeagueForm';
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
