import { expect, it } from 'vitest';
import { mount } from '@vue/test-utils';

import SlotPresets from '@/components/leagueSettings/slotPresets.vue';
import { slotRequest } from '../../slotRequest';

function mountPresets(props: { offersFillDates?: boolean } = {}) {
  const modelValue = { standardGameSlots: [slotRequest(), slotRequest(), slotRequest(), slotRequest()], counterPickSlots: [] };
  return mount(SlotPresets, { props: { modelValue, year: 2027, ...props } });
}

type Presets = ReturnType<typeof mountPresets>;
const checkbox = (wrapper: Presets, id: string) => wrapper.find<HTMLInputElement>(`input#${id}`);
const checkboxIDs = (wrapper: Presets) => wrapper.findAll('input').map((input) => input.attributes('id'));
const lastSlots = (wrapper: Presets) => wrapper.emitted('update:modelValue')!.at(-1)![0].standardGameSlots;

it('offers opening dates only when asked', () => {
  expect(checkboxIDs(mountPresets())).toEqual(['tagsPreset', 'releaseDatesPreset']);
  expect(checkboxIDs(mountPresets({ offersFillDates: true }))).toEqual(['tagsPreset', 'releaseDatesPreset', 'fillDatesPreset']);
});

it('applies everything that is checked at once, and only on the button', async () => {
  const wrapper = mountPresets({ offersFillDates: true });
  expect(wrapper.find('#applyPresets').attributes('disabled')).toBeDefined();
  await checkbox(wrapper, 'releaseDatesPreset').setValue(true);
  await checkbox(wrapper, 'fillDatesPreset').setValue(true);
  expect(wrapper.emitted('update:modelValue')).toBeUndefined();

  await wrapper.find('#applyPresets').trigger('click');
  expect(wrapper.emitted('update:modelValue')).toHaveLength(1);
  expect(lastSlots(wrapper).map((slot) => slot.canBeFilledStartingOnDate)).toEqual([undefined, '2027-04-01', '2027-07-01', '2027-10-01']);
  expect(lastSlots(wrapper).every((slot) => !!slot.requirements.mustBeReleasedAfterOrOnDate)).toBe(true);
});

it('ignores a checked preset that the league no longer offers', async () => {
  const wrapper = mountPresets({ offersFillDates: true });
  await checkbox(wrapper, 'fillDatesPreset').setValue(true);
  await wrapper.setProps({ offersFillDates: false });
  expect(wrapper.find('#applyPresets').attributes('disabled')).toBeDefined();
});

it('clears the slots and the checkboxes', async () => {
  const wrapper = mountPresets();
  await wrapper.setProps({ modelValue: { standardGameSlots: [slotRequest({}, { requiredTags: ['Remake'] })], counterPickSlots: [] } });
  await checkbox(wrapper, 'tagsPreset').setValue(true);
  await wrapper.find('#clearSlots').trigger('click');
  expect(lastSlots(wrapper)).toEqual([slotRequest()]);
  expect(checkbox(wrapper, 'tagsPreset').element.checked).toBe(false);
});
