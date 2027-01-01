import { afterEach, beforeEach, expect, it, vi } from 'vitest';
import { mount } from '@vue/test-utils';

import SlotPresets from '@/components/leagueSettings/slotPresets.vue';
import { slotRequest } from '../../slotRequest';

function mountPresets(props: { offersFillDates?: boolean } = {}) {
  const modelValue = { standardGameSlots: [slotRequest(), slotRequest(), slotRequest(), slotRequest()], counterPickSlots: [] };
  return mount(SlotPresets, { props: { modelValue, year: 2027, ...props } });
}

type Presets = ReturnType<typeof mountPresets>;
const input = (wrapper: Presets, id: string) => wrapper.find<HTMLInputElement>(`input#${id}`);
const inputIDs = (wrapper: Presets) => wrapper.findAll('input').map((other) => other.attributes('id'));
const lastSlots = (wrapper: Presets) => wrapper.emitted('update:modelValue')!.at(-1)![0].standardGameSlots;

beforeEach(() => {
  vi.useFakeTimers({ now: new Date('2027-01-15T17:00:00Z'), toFake: ['Date'] });
});

afterEach(() => {
  vi.useRealTimers();
});

it('offers opening and closing dates only when asked, and no dates once it is too late for them', () => {
  expect(inputIDs(mountPresets())).toEqual(['varietyPreset', 'noTimedPreset', 'spreadReleasesPreset']);
  expect(inputIDs(mountPresets({ offersFillDates: true }))).toEqual(['varietyPreset', 'noTimedPreset', 'spreadReleasesPreset', 'spreadPicksPreset', 'calledShotsPreset']);

  vi.setSystemTime(new Date('2027-10-01T17:00:00Z'));
  expect(inputIDs(mountPresets({ offersFillDates: true }))).toEqual(['varietyPreset']);
});

it('applies both choices at once, and only on the button', async () => {
  const wrapper = mountPresets({ offersFillDates: true });
  expect(input(wrapper, 'noTimedPreset').element.checked).toBe(true);
  expect(wrapper.find('#applyPresets').attributes('disabled')).toBeDefined();
  await input(wrapper, 'varietyPreset').setValue(true);
  await input(wrapper, 'spreadReleasesPreset').setValue(true);
  await input(wrapper, 'calledShotsPreset').setValue(true);
  expect(wrapper.emitted('update:modelValue')).toBeUndefined();

  await wrapper.find('#applyPresets').trigger('click');
  expect(wrapper.emitted('update:modelValue')).toHaveLength(1);
  expect(lastSlots(wrapper).map((slot) => slot.cannotBeFilledStartingOnDate)).toEqual(['2027-04-01', '2027-04-01', undefined, undefined]);
  expect(lastSlots(wrapper).map((slot) => slot.requirements.requiredTags.length > 0)).toEqual([false, false, true, true]);
});

it('ignores a chosen preset that the league no longer offers', async () => {
  const wrapper = mountPresets({ offersFillDates: true });
  await input(wrapper, 'spreadPicksPreset').setValue(true);
  await wrapper.setProps({ offersFillDates: false });
  expect(wrapper.find('#applyPresets').attributes('disabled')).toBeDefined();
});

it('clears the slots and the choices', async () => {
  const wrapper = mountPresets();
  await wrapper.setProps({ modelValue: { standardGameSlots: [slotRequest({}, { requiredTags: ['Remake'] })], counterPickSlots: [] } });
  await input(wrapper, 'varietyPreset').setValue(true);
  await input(wrapper, 'spreadReleasesPreset').setValue(true);
  await wrapper.find('#clearSlots').trigger('click');
  expect(lastSlots(wrapper)).toEqual([slotRequest()]);
  expect([input(wrapper, 'varietyPreset').element.checked, input(wrapper, 'noTimedPreset').element.checked]).toEqual([false, true]);
});
