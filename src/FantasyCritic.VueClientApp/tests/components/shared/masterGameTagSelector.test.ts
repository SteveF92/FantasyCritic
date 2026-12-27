import { beforeEach, describe, expect, it } from 'vitest';
import { createPinia, setActivePinia } from 'pinia';
import { mount } from '@vue/test-utils';
import type { BasicDataViewModel, MasterGameTagViewModel } from '@/api/clients';
import { useInterLeagueStore } from '@/store/interLeagueStore';
import MasterGameTagSelector from '@/components/shared/masterGameTagSelector.vue';

function tag(name: string, readableName: string) {
  return { name, readableName, shortName: name, systemTagOnly: false, badgeColor: '000000', description: '', examples: [] } as unknown as MasterGameTagViewModel;
}

const port = tag('Port', 'Port');
const remaster = tag('Remaster', 'Remaster');

function mountSelector(modelValue: MasterGameTagViewModel[], id?: string) {
  return mount(MasterGameTagSelector, {
    props: { modelValue, id },
    global: { stubs: { FontAwesomeIcon: true } },
    attachTo: document.body
  });
}

describe('masterGameTagSelector', () => {
  beforeEach(() => {
    setActivePinia(createPinia());
    useInterLeagueStore().basicData = { masterGameTags: [port, remaster] } as unknown as BasicDataViewModel;
  });

  it('puts its id on the input, so a label can name it', () => {
    const wrapper = mountSelector([], 'tags');
    expect(wrapper.find('input').attributes('id')).toBe('tags');
    wrapper.unmount();
  });

  it("doesn't offer excluded tags, but still shows one that is already chosen", () => {
    const wrapper = mount(MasterGameTagSelector, { props: { modelValue: [port], excludedTagNames: ['Port'] }, global: { stubs: { FontAwesomeIcon: true } } });
    expect(wrapper.vm.tagOptions).toEqual([remaster]);
    expect(wrapper.find('button[aria-label="Remove Port"]').exists()).toBe(true);
  });

  it("removes a tag through its badge's remove button", async () => {
    const wrapper = mountSelector([port, remaster]);
    await wrapper.find('button[aria-label="Remove Port"]').trigger('click');
    expect(wrapper.emitted('update:modelValue')).toEqual([[[remaster]]]);
    wrapper.unmount();
  });
});
