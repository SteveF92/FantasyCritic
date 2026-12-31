import { expect, it } from 'vitest';
import { mount } from '@vue/test-utils';

import SlotPresets from '@/components/leagueSettings/slotPresets.vue';
import { slotRequest } from '../../slotRequest';

function mountPresets(props: { numberOfDrafts: number; oneShotLeague?: boolean }) {
  const modelValue = { standardGameSlots: [slotRequest(), slotRequest(), slotRequest(), slotRequest()], counterPickSlots: [] };
  return mount(SlotPresets, { props: { modelValue, year: 2027, ...props } });
}

type Presets = ReturnType<typeof mountPresets>;
const checkbox = (wrapper: Presets, id: string) => wrapper.find<HTMLInputElement>(`input#${id}`);
const checkboxIDs = (wrapper: Presets) => wrapper.findAll('input').map((input) => input.attributes('id'));
const lastSlots = (wrapper: Presets) => wrapper.emitted('update:modelValue')!.at(-1)![0].standardGameSlots;

it('offers drafts first in a league with several, and opening dates only in one that fills slots after its only draft', () => {
  expect(checkboxIDs(mountPresets({ numberOfDrafts: 1 }))).toEqual(['tagsPreset', 'releaseDatesPreset', 'fillDatesPreset']);
  expect(checkboxIDs(mountPresets({ numberOfDrafts: 2 }))).toEqual(['draftPreset', 'tagsPreset', 'releaseDatesPreset']);
  expect(checkboxIDs(mountPresets({ numberOfDrafts: 1, oneShotLeague: true }))).toEqual(['tagsPreset', 'releaseDatesPreset']);
});

it('applies everything that is checked at once, and only on the button', async () => {
  const wrapper = mountPresets({ numberOfDrafts: 2 });
  expect(wrapper.find('#applyPresets').attributes('disabled')).toBeDefined();
  await checkbox(wrapper, 'releaseDatesPreset').setValue(true);
  await checkbox(wrapper, 'draftPreset').setValue(true);
  expect(wrapper.emitted('update:modelValue')).toBeUndefined();

  await wrapper.find('#applyPresets').trigger('click');
  expect(wrapper.emitted('update:modelValue')).toHaveLength(1);
  expect(lastSlots(wrapper).map((slot) => slot.opensStartingWithDraftNumber)).toEqual([undefined, undefined, 2, 2]);
  expect(lastSlots(wrapper).every((slot) => !!slot.requirements.mustBeReleasedAfterOrOnDate)).toBe(true);
});

it('ignores a checked preset that the league no longer offers', async () => {
  const wrapper = mountPresets({ numberOfDrafts: 2 });
  await checkbox(wrapper, 'draftPreset').setValue(true);
  await wrapper.setProps({ numberOfDrafts: 1 });
  expect(wrapper.find('#applyPresets').attributes('disabled')).toBeDefined();
});

it('clears the slots and the checkboxes', async () => {
  const wrapper = mountPresets({ numberOfDrafts: 1 });
  await wrapper.setProps({ modelValue: { standardGameSlots: [slotRequest({}, { requiredTags: ['Remake'] })], counterPickSlots: [] } });
  await checkbox(wrapper, 'tagsPreset').setValue(true);
  await wrapper.find('#clearSlots').trigger('click');
  expect(lastSlots(wrapper)).toEqual([slotRequest()]);
  expect(checkbox(wrapper, 'tagsPreset').element.checked).toBe(false);
});
