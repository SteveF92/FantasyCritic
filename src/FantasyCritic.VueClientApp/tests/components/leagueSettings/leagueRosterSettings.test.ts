import { expect, it } from 'vitest';
import { createPinia, setActivePinia } from 'pinia';
import { flushPromises, mount } from '@vue/test-utils';

import type { BasicDataViewModel, LeagueSlotRequest, LeagueYearSettingsRequest } from '@/api/clients';
import { useInterLeagueStore } from '@/store/interLeagueStore';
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
