import { describe, expect, it } from 'vitest';
import { defineComponent } from 'vue';
import { flushPromises, mount } from '@vue/test-utils';
import { ValidationField, ValidationForm } from '@/validation';
import { additionalCounterPicksLimit, counterPicksLimit, counterPicksToDraftLimit, emptyDraftProblem, leagueSettingsProblems } from '@/utilities/leagueSettingsValidation';

const validSettings = { standardGames: 10, enableBids: true, bidsOnlyBeforeNextScheduledDraft: false, specialGameSlots: [{ specialSlotPosition: 0, requiredTags: ['NewGame'] }] };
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

describe('additionalCounterPicksLimit', () => {
  it('leaves room up to the standard games the new draft makes', () => {
    expect(additionalCounterPicksLimit({ standardGames: 6, counterPicks: 2 }, 2)).toBe(6);
  });

  it('is 0 when the league already has as many counter picks as standard games', () => {
    expect(additionalCounterPicksLimit({ standardGames: 6, counterPicks: 6 }, 0)).toBe(0);
  });

  it('counts no additional standard games while that box is not a number', () => {
    expect(additionalCounterPicksLimit({ standardGames: 6, counterPicks: 2 }, Number.NaN)).toBe(4);
  });

  it('keeps the total to 50', () => {
    expect(additionalCounterPicksLimit({ standardGames: 48, counterPicks: 40 }, 10)).toBe(10);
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

describe('leagueSettingsProblems', () => {
  it('finds nothing wrong with valid settings', () => {
    expect(leagueSettingsProblems(validSettings, 'Standard', oneDraft)).toEqual([]);
    expect(leagueSettingsProblems(validSettings, 'Multi Draft', twoDrafts)).toEqual([]);
  });

  it('wants at least one draft', () => {
    expect(leagueSettingsProblems(validSettings, 'Standard', [])).toEqual(['At least one draft is required.']);
  });

  it('wants two drafts in a Multi Draft league', () => {
    expect(leagueSettingsProblems(validSettings, 'Multi Draft', oneDraft)).toEqual(['Multi Draft Leagues need to have at least 2 drafts.']);
  });

  it('refuses more games to draft than standard games', () => {
    const drafts = [
      { gamesToDraft: 6, scheduledDate: undefined },
      { gamesToDraft: 5, scheduledDate: undefined }
    ];

    expect(leagueSettingsProblems(validSettings, 'Multi Draft', drafts)).toEqual(['Total games to draft across all drafts (11) cannot exceed standard games (10).']);
  });

  it('wants a date on every draft after the first when bids stop at the next draft', () => {
    const settings = { ...validSettings, bidsOnlyBeforeNextScheduledDraft: true };
    const dated = [
      { gamesToDraft: 5, scheduledDate: undefined },
      { gamesToDraft: 5, scheduledDate: '2027-06-01' }
    ];

    expect(leagueSettingsProblems(settings, 'Multi Draft', twoDrafts)).toEqual([
      "'Only allow bids before next scheduled draft' is enabled — all drafts after the first must have a scheduled date."
    ]);
    expect(leagueSettingsProblems(settings, 'Multi Draft', dated)).toEqual([]);
    expect(leagueSettingsProblems(settings, 'Standard', oneDraft)).toEqual([]);
  });

  it('wants no draft dates when bids are off, whatever the hidden setting says', () => {
    const settings = { ...validSettings, enableBids: false, bidsOnlyBeforeNextScheduledDraft: true };

    expect(leagueSettingsProblems(settings, 'Multi Draft', twoDrafts)).toEqual([]);
  });

  it('refuses more special slots than standard games', () => {
    const settings = { ...validSettings, standardGames: 1, specialGameSlots: [validSettings.specialGameSlots[0], { specialSlotPosition: 1, requiredTags: ['Remake'] }] };

    expect(leagueSettingsProblems(settings, 'Standard', [{ gamesToDraft: 1, scheduledDate: undefined }])).toEqual([
      'You cannot have more special game slots than the number of games per player.'
    ]);
  });

  it('wants a tag on every special slot', () => {
    const settings = { ...validSettings, specialGameSlots: [{ specialSlotPosition: 0, requiredTags: [] }] };

    expect(leagueSettingsProblems(settings, 'Standard', oneDraft)).toEqual(['All of your special slots must list at least one tag.']);
  });

  it('lists every problem it finds', () => {
    const settings = { ...validSettings, specialGameSlots: [{ specialSlotPosition: 0, requiredTags: [] }] };

    expect(leagueSettingsProblems(settings, 'Multi Draft', [{ gamesToDraft: 11, scheduledDate: undefined }])).toHaveLength(3);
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
