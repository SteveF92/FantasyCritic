import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { createPinia, setActivePinia } from 'pinia';
import { mount } from '@vue/test-utils';

import type { BasicDataViewModel, LeagueSlotListsRequest, MasterGameTagViewModel } from '@/api/clients';
import { useInterLeagueStore } from '@/store/interLeagueStore';
import LeagueSlotEditor from '@/components/leagueSettings/leagueSlotEditor.vue';
import MasterGameTagSelector from '@/components/shared/masterGameTagSelector.vue';

function tag(name: string, readableName: string) {
  return { name, readableName, shortName: name, systemTagOnly: false, badgeColor: '000000', description: '', examples: [] } as unknown as MasterGameTagViewModel;
}

const port = tag('Port', 'Port');
const remake = tag('Remake', 'Remake');

const slots: LeagueSlotListsRequest = {
  standardGameSlots: [
    { leagueSlotID: 'a', slotName: undefined, requirements: { requiredTags: [] } },
    { leagueSlotID: 'b', slotName: 'Blast from the Past', requirements: { requiredTags: ['Remake'] } }
  ],
  counterPickSlots: [{ leagueSlotID: 'x', slotName: undefined, requirements: { requiredTags: [] } }]
};

function mountEditor(largeScreen: boolean) {
  vi.stubGlobal('matchMedia', () => ({ matches: largeScreen, addEventListener: vi.fn(), removeEventListener: vi.fn() }));
  const wrapper = mount(LeagueSlotEditor, {
    props: {
      modelValue: slots,
      'onUpdate:modelValue': (modelValue: LeagueSlotListsRequest) => wrapper.setProps({ modelValue })
    },
    global: { stubs: { SlotTypeBadge: true, MasterGameTagSelector: true, FontAwesomeIcon: true } }
  });
  return wrapper;
}

type Editor = ReturnType<typeof mountEditor>;

function rowNames(wrapper: Editor): string[] {
  return wrapper.findAll('.slot-button').map((button) => button.text());
}

function pressedRows(wrapper: Editor): string[] {
  return wrapper.findAll('.slot-button[aria-pressed="true"]').map((button) => button.text());
}

describe('leagueSlotEditor', () => {
  beforeEach(() => {
    setActivePinia(createPinia());
    useInterLeagueStore().basicData = { masterGameTags: [port, remake] } as unknown as BasicDataViewModel;
  });

  afterEach(() => {
    vi.unstubAllGlobals();
  });

  it('has a row for every game and then every counter pick, under its name if it has one', () => {
    expect(rowNames(mountEditor(true))).toEqual(['Game 1', 'Blast from the Past', 'Counter Pick 1']);
  });

  it('starts on the first slot when the form is beside the table, and shows the slot that is clicked', async () => {
    const wrapper = mountEditor(true);
    expect(pressedRows(wrapper)).toEqual(['Game 1']);

    await wrapper.findAll('.slot-button')[1].trigger('click');
    expect(pressedRows(wrapper)).toEqual(['Blast from the Past']);
    expect(wrapper.find('h3').text()).toBe('Game 2');
    expect(wrapper.find<HTMLInputElement>('#slotName').element.value).toBe('Blast from the Past');
  });

  it('opens and closes the form under its row on a small screen', async () => {
    const wrapper = mountEditor(false);
    expect(wrapper.find('#slotName').exists()).toBe(false);

    const row = wrapper.findAll('.slot-row')[1];
    await row.trigger('click');
    expect(row.element.nextElementSibling?.querySelector('#slotName')).not.toBeNull();

    await row.trigger('click');
    expect(wrapper.find('#slotName').exists()).toBe(false);
  });

  it('names a slot, keeping its ID and the other slots', async () => {
    const wrapper = mountEditor(true);
    await wrapper.find('#slotName').setValue('Wildcard');
    const [named, ...others] = wrapper.props('modelValue').standardGameSlots;
    expect(named).toEqual({ leagueSlotID: 'a', slotName: 'Wildcard', requirements: { requiredTags: [] } });
    expect(others).toEqual([slots.standardGameSlots[1]]);
  });

  it('trims a name, and clears one that is only spaces', async () => {
    const wrapper = mountEditor(true);
    const input = wrapper.find('#slotName');
    await input.setValue(' Wildcard ');
    await input.trigger('change');
    expect(wrapper.props('modelValue').standardGameSlots[0].slotName).toBe('Wildcard');

    await input.setValue('   ');
    await input.trigger('change');
    expect(wrapper.props('modelValue').standardGameSlots[0].slotName).toBeUndefined();
  });

  it("sets a slot's required tags, and warns about Port", async () => {
    const wrapper = mountEditor(true);
    expect(wrapper.text()).not.toContain("don't allow the tag 'Port'");

    await wrapper.findComponent(MasterGameTagSelector).vm.$emit('update:modelValue', [port, remake]);
    expect(wrapper.props('modelValue').standardGameSlots[0].requirements.requiredTags).toEqual(['Port', 'Remake']);
    expect(wrapper.text()).toContain("don't allow the tag 'Port'");
  });

  it('lets a counter pick have a name but no tags', async () => {
    const wrapper = mountEditor(true);
    await wrapper.findAll('.slot-button')[2].trigger('click');
    expect(wrapper.findComponent(MasterGameTagSelector).exists()).toBe(false);

    await wrapper.find('#slotName').setValue('Nemesis');
    expect(wrapper.props('modelValue').counterPickSlots[0].slotName).toBe('Nemesis');
  });
});
