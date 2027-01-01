import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { createPinia, setActivePinia } from 'pinia';
import { flushPromises, mount } from '@vue/test-utils';

import type { BasicDataViewModel, LeagueSlotRequest, LeagueYearSettingsRequest } from '@/api/clients';
import { useInterLeagueStore } from '@/store/interLeagueStore';
import { computeSlots } from '@/utilities/leagueCreationPresets';
import { divideAcrossDrafts } from '@/utilities/slotDrafts';
import { applySlotPresets } from '@/utilities/slotPresets';
import { ValidationField } from '@/validation';
import ValidationGroup from '@/components/generic/validationGroup.vue';
import LeagueRosterSettings from '@/components/leagueSettings/leagueRosterSettings.vue';
import { slotRequest } from '../../slotRequest';

function settingsWith(secondSlot: LeagueSlotRequest): LeagueYearSettingsRequest {
  const slots = { standardGameSlots: [slotRequest(), secondSlot], counterPickSlots: [] };
  return { year: 2027, slots, tags: { banned: [], required: [] } } as unknown as LeagueYearSettingsRequest;
}

function settingsClosingOn(cannotBeFilledStartingOnDate: string): LeagueYearSettingsRequest {
  return settingsWith(slotRequest({ canBeFilledStartingOnDate: '2027-03-01', cannotBeFilledStartingOnDate }));
}

// Which presets there are depends on the date.
beforeEach(() => {
  vi.useFakeTimers({ now: new Date('2027-01-15T17:00:00Z'), toFake: ['Date'] });
});

afterEach(() => {
  vi.useRealTimers();
});

// The second slot isn't the selected one, so its own form isn't there to check it.
it("is invalid while any slot's dates are less than a week apart or after the end of the year, or its custom scores aren't explained", async () => {
  setActivePinia(createPinia());
  useInterLeagueStore().basicData = { supportedYears: [{ year: 2027, startDate: '2026-12-04T00:00:00' }] } as unknown as BasicDataViewModel;
  const wrapper = mount(
    {
      components: { LeagueRosterSettings, ValidationGroup },
      props: { settings: { type: Object, required: true } },
      data: () => ({ valid: false }),
      template: '<ValidationGroup v-model:valid="valid"><LeagueRosterSettings :model-value="settings" /></ValidationGroup>'
    },
    { props: { settings: settingsClosingOn('2027-03-08') }, global: { components: { ValidationField }, stubs: { LeagueSlotEditor: true, LeagueTagSelector: true, ExplainerBox: true } } }
  );
  await flushPromises();
  expect(wrapper.vm.valid).toBe(true);

  for (const settings of [settingsClosingOn('2027-03-07'), settingsClosingOn('2028-01-01'), settingsWith(slotRequest({ usesCustomScores: true }))]) {
    await wrapper.setProps({ settings });
    await flushPromises();
    expect(wrapper.vm.valid).toBe(false);
  }
});

it('shows the presets only when asked, and starts them over when the page fills in the settings again', async () => {
  setActivePinia(createPinia());
  useInterLeagueStore().basicData = { supportedYears: [] } as unknown as BasicDataViewModel;
  const settings = (slots: LeagueYearSettingsRequest['slots']) => ({ year: 2027, slots, tags: { banned: [], required: [] } }) as unknown as LeagueYearSettingsRequest;
  const wrapper = mount(LeagueRosterSettings, {
    props: { modelValue: settings(computeSlots(12, 1, 'Beginner')) },
    global: { components: { ValidationField }, stubs: { LeagueSlotEditor: true, LeagueTagSelector: true, ExplainerBox: true } }
  });
  expect(wrapper.find('#applyPresets').exists()).toBe(false);
  await wrapper.setProps({ showPresets: true });
  const isChecked = (id: string) => wrapper.find<HTMLInputElement>(`input#${id}`).element.checked;
  expect(isChecked('varietyPreset')).toBe(false);
  await wrapper.find('input#spreadReleasesPreset').setValue(true);

  // Someone's own changes leave the choices as they are.
  await wrapper.setProps({ modelValue: settings(computeSlots(12, 1, 'Standard')) });
  expect([isChecked('varietyPreset'), isChecked('spreadReleasesPreset')]).toEqual([false, true]);
  await wrapper.setProps({ timesFilled: 1 });
  expect([isChecked('varietyPreset'), isChecked('spreadReleasesPreset')]).toEqual([true, false]);
});

describe('the slot counts', () => {
  const saved = (id: string, requiredTags: string[] = []) => slotRequest({ leagueSlotID: id }, { requiredTags });

  function mountSettings(standardGameSlots: LeagueSlotRequest[], counterPickSlots: LeagueSlotRequest[]) {
    setActivePinia(createPinia());
    const masterGameTags = [{ name: 'Remake', readableName: 'Remake', shortName: 'RMKE', badgeColor: '000000', examples: [] }];
    useInterLeagueStore().basicData = { masterGameTags, supportedYears: [] } as unknown as BasicDataViewModel;
    vi.stubGlobal('matchMedia', () => ({ matches: true, addEventListener: vi.fn(), removeEventListener: vi.fn() }));
    const modelValue = { year: 2027, slots: { standardGameSlots, counterPickSlots }, tags: { banned: [], required: [] } } as unknown as LeagueYearSettingsRequest;
    const wrapper = mount(LeagueRosterSettings, {
      props: { modelValue, 'onUpdate:modelValue': (changed: LeagueYearSettingsRequest) => wrapper.setProps({ modelValue: changed }) },
      global: { components: { ValidationField }, stubs: { LeagueTagSelector: true, ExplainerBox: true, SlotTypeBadge: true, MasterGameTagSelector: true, MasterGameTagBadge: true } }
    });
    return wrapper;
  }

  it('apply the same presets to the new size on the pages with presets', async () => {
    const withDates = (count: number) => {
      const plainSlots = Array.from({ length: count }, () => slotRequest());
      const slots = { standardGameSlots: divideAcrossDrafts(plainSlots, [count - 4, 4]), counterPickSlots: [] };
      return applySlotPresets(slots, { variety: false, timed: 'SpreadReleases' }, 2027, true);
    };
    const wrapper = mountSettings(withDates(8).standardGameSlots, []);
    await wrapper.setProps({ gameMode: 'Multi Draft' });
    await setCount(wrapper, 'standardGames', 12);
    expect(wrapper.props('modelValue').slots).not.toEqual(withDates(12));

    await wrapper.setProps({ modelValue: { ...wrapper.props('modelValue'), slots: withDates(8) }, showPresets: true });
    await setCount(wrapper, 'standardGames', 12);
    expect(wrapper.props('modelValue').slots).toEqual(withDates(12));
  });

  it('offers opening and closing dates with several drafts only on the page that ties slots to them', async () => {
    const wrapper = mountSettings([slotRequest()], []);
    const offersDates = () => wrapper.find('#slotOpeningDate').exists();
    await wrapper.setProps({ gameMode: 'Multi Draft' });
    expect(offersDates()).toBe(true);
    await wrapper.setProps({ showPresets: true });
    expect(offersDates()).toBe(false);
    await wrapper.setProps({ gameMode: 'Standard' });
    expect(offersDates()).toBe(true);
  });

  it('still change the slots while the slot editor is hidden', async () => {
    const wrapper = mountSettings([slotRequest(), slotRequest()], [slotRequest()]);
    expect(wrapper.find('.slot-table').exists()).toBe(true);
    await wrapper.setProps({ hideSlotEditor: true });
    expect(wrapper.find('.slot-table').exists()).toBe(false);
    await setCount(wrapper, 'standardGames', 4);
    await setCount(wrapper, 'counterPicks', 2);
    expect(slotIDs(wrapper)).toHaveLength(4);
    expect(wrapper.props('modelValue').slots.counterPickSlots).toHaveLength(2);
  });

  type Settings = ReturnType<typeof mountSettings>;
  const slotIDs = (wrapper: Settings) => wrapper.props('modelValue').slots.standardGameSlots.map((slot) => slot.leagueSlotID ?? 'new');
  const countInput = (wrapper: Settings, id: string) => wrapper.find<HTMLInputElement>(`#${id}`);

  async function setCount(wrapper: Settings, id: string, count: number) {
    await countInput(wrapper, id).setValue(count);
    await flushPromises();
  }

  afterEach(() => {
    vi.unstubAllGlobals();
  });

  it('can go below the saved slots in a league without special slots', async () => {
    const wrapper = mountSettings([saved('a'), saved('b')], [saved('x')]);
    await setCount(wrapper, 'standardGames', 1);
    expect(slotIDs(wrapper)).toEqual(['a']);
    await setCount(wrapper, 'counterPicks', 0);
    expect(wrapper.props('modelValue').slots.counterPickSlots).toEqual([]);
  });

  it('cannot go below the saved slots of a league with special ones, only remove the new slots', async () => {
    const wrapper = mountSettings([saved('a'), saved('b'), saved('c', ['Remake'])], [saved('x')]);
    await setCount(wrapper, 'standardGames', 5);
    expect(slotIDs(wrapper)).toEqual(['a', 'b', 'new', 'new', 'c']);

    await setCount(wrapper, 'standardGames', 2);
    expect(slotIDs(wrapper)).toHaveLength(5);
    expect(wrapper.find('#standardGames-error').text()).toMatch(/must be \d+ or more, \w/);

    await setCount(wrapper, 'standardGames', 3);
    expect(slotIDs(wrapper)).toEqual(['a', 'b', 'c']);
    expect(wrapper.find('#standardGames-error').text()).toBe('');

    await setCount(wrapper, 'counterPicks', 0);
    expect(wrapper.props('modelValue').slots.counterPickSlots).toHaveLength(1);
    expect(wrapper.find('#counterPicks-error').text()).toMatch(/must be \d+ or more, \w/);
  });

  it('follows a slot removed in the editor, which clears the error', async () => {
    const wrapper = mountSettings([saved('a'), saved('b'), saved('c', ['Remake'])], []);
    await setCount(wrapper, 'standardGames', 2);
    const remove = wrapper.findAll('button').find((button) => button.text() === 'Remove Slot')!;
    await remove.trigger('click');
    await flushPromises();
    expect(slotIDs(wrapper)).toEqual(['b', 'c']);
    expect(countInput(wrapper, 'standardGames').element.value).toBe('2');
    expect(wrapper.find('#standardGames-error').text()).toBe('');
  });

  it('selects the first new slot when a number is raised', async () => {
    const wrapper = mountSettings([saved('a'), saved('b'), saved('c', ['Remake'])], []);
    await setCount(wrapper, 'standardGames', 5);
    expect(wrapper.find('h3').text()).toBe('Regular Game 3');
    expect(wrapper.find('.form-heading').text()).toContain('NEW');
  });

  it('is free to go down while creating a league, whose slots are not saved yet', async () => {
    const wrapper = mountSettings([slotRequest(), slotRequest(), slotRequest({}, { requiredTags: ['Remake'] })], []);
    await setCount(wrapper, 'standardGames', 1);
    expect(wrapper.props('modelValue').slots.standardGameSlots).toHaveLength(1);
  });
});
