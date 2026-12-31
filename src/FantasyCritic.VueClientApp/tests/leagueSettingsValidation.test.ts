import { describe, expect, it } from 'vitest';
import { defineComponent } from 'vue';
import { flushPromises, mount } from '@vue/test-utils';
import { ValidationField, ValidationForm } from '@/validation';
import type { LeagueSlotRequest } from '@/api/clients';
import { counterPicksLimit, counterPicksToDraftLimit, emptyDraftProblem, draftSettingsProblems, findSlotShortages } from '@/utilities/leagueSettingsValidation';
import { slotRequest } from './slotRequest';

function newSlots(count: number, requiredTags: string[] = []): LeagueSlotRequest[] {
  return Array.from({ length: count }, () => slotRequest({}, { requiredTags }));
}

const validSettings = {
  slots: { standardGameSlots: [...newSlots(9), ...newSlots(1, ['NewGame'])], counterPickSlots: newSlots(2) },
  enableBids: true,
  bidsOnlyBeforeNextScheduledDraft: false
};
const oneDraft = [{ gamesToDraft: 8, scheduledDate: undefined }];
const twoDrafts = [
  { gamesToDraft: 5, scheduledDate: undefined },
  { gamesToDraft: 5, scheduledDate: undefined }
];

describe('counterPicksLimit', () => {
  it('is the standard games when there are fewer than 50', () => {
    expect(counterPicksLimit(12)).toBe(12);
  });

  it('is 50 when there are more standard games than that', () => {
    expect(counterPicksLimit(60)).toBe(50);
  });

  it('is 50 while the standard games are not a number', () => {
    expect(counterPicksLimit(Number.NaN)).toBe(50);
  });
});

describe('counterPicksToDraftLimit', () => {
  it('is the games to draft when counter picks must be from this draft', () => {
    expect(counterPicksToDraftLimit({ gamesToDraft: 4, counterPicksMustBeFromThisDraft: true })).toBe(4);
  });

  it('is 50 when counter picks can come from earlier drafts', () => {
    expect(counterPicksToDraftLimit({ gamesToDraft: 4, counterPicksMustBeFromThisDraft: false })).toBe(50);
  });

  it('is 50 while the games to draft are not a number', () => {
    expect(counterPicksToDraftLimit({ gamesToDraft: Number.NaN, counterPicksMustBeFromThisDraft: true })).toBe(50);
  });
});

describe('emptyDraftProblem', () => {
  it('refuses a draft of no games and no counter picks', () => {
    expect(emptyDraftProblem({ name: 'Summer Draft', gamesToDraft: 0, counterPicksToDraft: 0 })).toBe("Draft 'Summer Draft': must draft at least one game.");
  });

  it('allows a draft of only counter picks', () => {
    expect(emptyDraftProblem({ name: 'Summer Draft', gamesToDraft: 0, counterPicksToDraft: 1 })).toBeNull();
  });
});

describe('draftSettingsProblems', () => {
  it('finds nothing wrong with valid settings', () => {
    expect(draftSettingsProblems(validSettings, 'Standard', oneDraft)).toEqual([]);
    expect(draftSettingsProblems(validSettings, 'Multi Draft', twoDrafts)).toEqual([]);
  });

  it('wants at least one draft', () => {
    expect(draftSettingsProblems(validSettings, 'Standard', [])).toEqual(['At least one draft is required.']);
  });

  it('wants two drafts in a Multi Draft league', () => {
    expect(draftSettingsProblems(validSettings, 'Multi Draft', oneDraft)).toEqual(['Multi Draft Leagues need to have at least 2 drafts.']);
  });

  it('refuses more games to draft than standard games', () => {
    const drafts = [
      { gamesToDraft: 6, scheduledDate: undefined },
      { gamesToDraft: 5, scheduledDate: undefined }
    ];

    expect(draftSettingsProblems(validSettings, 'Multi Draft', drafts)).toEqual(['Total games to draft across all drafts (11) cannot exceed standard games (10).']);
  });

  it('wants a date on every draft after the first when bids stop at the next draft', () => {
    const settings = { ...validSettings, bidsOnlyBeforeNextScheduledDraft: true };
    const dated = [
      { gamesToDraft: 5, scheduledDate: undefined },
      { gamesToDraft: 5, scheduledDate: '2027-06-01' }
    ];

    expect(draftSettingsProblems(settings, 'Multi Draft', twoDrafts)).toEqual([
      "'Only allow bids before next scheduled draft' is enabled — all drafts after the first must have a scheduled date."
    ]);
    expect(draftSettingsProblems(settings, 'Multi Draft', dated)).toEqual([]);
    expect(draftSettingsProblems(settings, 'Standard', oneDraft)).toEqual([]);
  });

  it('wants no draft dates when bids are off, whatever the hidden setting says', () => {
    const settings = { ...validSettings, enableBids: false, bidsOnlyBeforeNextScheduledDraft: true };

    expect(draftSettingsProblems(settings, 'Multi Draft', twoDrafts)).toEqual([]);
  });

  it('counts only standard slots as standard games', () => {
    const settings = { ...validSettings, slots: { standardGameSlots: newSlots(4), counterPickSlots: newSlots(6) } };

    expect(draftSettingsProblems(settings, 'Standard', [{ gamesToDraft: 5, scheduledDate: undefined }])).toEqual([
      'Total games to draft across all drafts (5) cannot exceed standard games (4).'
    ]);
  });

  it('lists every problem it finds', () => {
    expect(draftSettingsProblems(validSettings, 'Multi Draft', [{ gamesToDraft: 11, scheduledDate: undefined }])).toHaveLength(2);
  });
});

const CounterPicksForm = defineComponent({
  components: { ValidationField, ValidationForm },
  data: () => ({ standardGames: 10, counterPicks: 8 }),
  methods: { counterPicksLimit },
  template: `
    <ValidationForm v-slot="{ meta }" as="">
      <ValidationField v-slot="{ errors }" :model-value="counterPicks" name="Counter Picks" :rules="'required|min_value:0|max_value:' + counterPicksLimit(standardGames) + '|integer'">
        <input id="counterPicks" v-model.number="counterPicks" type="number" />
        <span id="counterPicksError">{{ errors[0] }}</span>
      </ValidationField>
      <span id="valid">{{ meta.valid }}</span>
    </ValidationForm>
  `
});

describe('a counter picks field whose limit follows the standard games', () => {
  it('turns the form invalid when the standard games drop below it, untouched', async () => {
    const wrapper = mount(CounterPicksForm);
    await flushPromises();
    expect(wrapper.find('#valid').text()).toBe('true');

    await wrapper.setData({ standardGames: 6 });
    await flushPromises();

    expect(wrapper.find('#valid').text()).toBe('false');
  });

  it('turns it valid again when they rise back', async () => {
    const wrapper = mount(CounterPicksForm);
    await flushPromises();
    await wrapper.setData({ standardGames: 6 });
    await flushPromises();

    await wrapper.setData({ standardGames: 8 });
    await flushPromises();

    expect(wrapper.find('#valid').text()).toBe('true');
  });
});

describe('findSlotShortages', () => {
  // One slot for each number, tied to that draft. The first draft's are open from the start.
  const tiedSlots = (draftNumbers: number[]) => draftNumbers.map((draftNumber) => slotRequest({ opensStartingWithDraftNumber: draftNumber > 1 ? draftNumber : undefined }));
  const shortages = (slotDrafts: number[], gamesPerDraft: number[]) =>
    findSlotShortages(
      { standardGameSlots: tiedSlots(slotDrafts), counterPickSlots: [] },
      gamesPerDraft.map((gamesToDraft) => ({ gamesToDraft, counterPicksToDraft: 0 }))
    );

  it('finds nothing when every draft has enough open slots', () => {
    expect(shortages([1, 1, 2, 2], [2, 2])).toEqual([]);
    expect(shortages([1, 1, 1, 1], [2, 2])).toEqual([]);
    expect(shortages([1, 1, 1, 2], [2, 2])).toEqual([]);
    expect(shortages([1, 1, 2, 2], [1, 1])).toEqual([]);
  });

  it('finds a draft with more games than slots open by then', () => {
    expect(shortages([1, 1, 2, 2], [3, 1])).toEqual([{ draftNumber: 1, counterPick: false, toDraft: 3, openSlots: 2 }]);
    expect(shortages([1, 1, 1, 2, 3, 3], [2, 3, 1])).toEqual([{ draftNumber: 2, counterPick: false, toDraft: 3, openSlots: 2 }]);
  });

  it('leaves games that do not fit the whole roster to the other warning', () => {
    expect(shortages([1, 1, 2, 2], [3, 2])).toEqual([]);
  });

  it('checks the counter picks too, also against the whole roster', () => {
    const slots = { standardGameSlots: newSlots(4), counterPickSlots: tiedSlots([1, 2]) };
    const drafts = (counts: number[]) => counts.map((counterPicksToDraft) => ({ gamesToDraft: 2, counterPicksToDraft }));
    expect(findSlotShortages(slots, drafts([1, 1]))).toEqual([]);
    expect(findSlotShortages(slots, drafts([2, 0]))).toEqual([{ draftNumber: 1, counterPick: true, toDraft: 2, openSlots: 1 }]);
    expect(findSlotShortages(slots, drafts([1, 2]))).toEqual([{ draftNumber: 2, counterPick: true, toDraft: 2, openSlots: 1 }]);
  });
});
