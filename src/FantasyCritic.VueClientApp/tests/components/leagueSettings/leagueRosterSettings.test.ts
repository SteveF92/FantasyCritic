import { expect, it } from 'vitest';
import { flushPromises, mount } from '@vue/test-utils';

import type { LeagueYearSettingsRequest } from '@/api/clients';
import { ValidationField } from '@/validation';
import ValidationGroup from '@/components/generic/validationGroup.vue';
import LeagueRosterSettings from '@/components/leagueSettings/leagueRosterSettings.vue';
import { slotRequest } from '../../slotRequest';

function settingsClosingOn(cannotBeFilledStartingOnDate: string): LeagueYearSettingsRequest {
  const slots = { standardGameSlots: [slotRequest(), slotRequest({ canBeFilledStartingOnDate: '2027-03-01', cannotBeFilledStartingOnDate })], counterPickSlots: [] };
  return { year: 2027, slots, tags: { banned: [], required: [] } } as unknown as LeagueYearSettingsRequest;
}

// The second slot isn't the selected one, so its own form isn't there to check it.
it("is invalid while any slot's dates are less than a week apart or after the end of the year", async () => {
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

  for (const invalidDate of ['2027-03-07', '2028-01-01']) {
    await wrapper.setProps({ settings: settingsClosingOn(invalidDate) });
    await flushPromises();
    expect(wrapper.vm.valid).toBe(false);
  }
});
