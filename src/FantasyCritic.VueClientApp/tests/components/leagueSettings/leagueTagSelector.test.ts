import { beforeEach, describe, expect, it } from 'vitest';
import { createPinia, setActivePinia } from 'pinia';
import { mount } from '@vue/test-utils';
import type { BasicDataViewModel, LeagueTagOptionsViewModel, MasterGameTagViewModel } from '@/api/clients';
import { useInterLeagueStore } from '@/store/interLeagueStore';
import LeagueTagSelector from '@/components/leagueSettings/leagueTagSelector.vue';

function tag(name: string, readableName: string, systemTagOnly = false) {
  return { name, readableName, shortName: name, systemTagOnly, badgeColor: '000000', description: '', examples: [] } as unknown as MasterGameTagViewModel;
}

function mountSelector(banned: string[]) {
  const modelValue: LeagueTagOptionsViewModel = { banned, required: [] };
  return mount(LeagueTagSelector, {
    props: { modelValue },
    global: { stubs: { MasterGameTagBadge: true, FontAwesomeIcon: true } }
  });
}

function tagCheckboxes(wrapper: ReturnType<typeof mountSelector>) {
  return wrapper.findAll<HTMLInputElement>('input[type="checkbox"]').map((checkbox) => ({ name: checkbox.attributes('aria-label'), checked: checkbox.element.checked }));
}

function setAllowed(wrapper: ReturnType<typeof mountSelector>, name: string, allowed: boolean) {
  return wrapper.find(`input[aria-label="Allow ${name}"]`).setValue(allowed);
}

describe('leagueTagSelector', () => {
  beforeEach(() => {
    setActivePinia(createPinia());
    useInterLeagueStore().basicData = {
      masterGameTags: [tag('Port', 'Port'), tag('FreeToPlay', 'Free to Play'), tag('Remaster', 'Remaster'), tag('UnannouncedGame', 'Unannounced Game', true)]
    } as unknown as BasicDataViewModel;
  });

  it('gives each tag a checkbox naming it, checked when allowed, and leaves out system tags', () => {
    const wrapper = mountSelector(['Port']);
    expect(tagCheckboxes(wrapper)).toEqual([
      { name: 'Allow Remaster', checked: true },
      { name: 'Allow Port', checked: false },
      { name: 'Allow Free to Play', checked: true }
    ]);
  });

  it('shows only the groups that have tags, and puts tags in no group last', () => {
    useInterLeagueStore().basicData = {
      masterGameTags: [tag('FreeToPlay', 'Free to Play'), tag('BrandNewTag', 'Brand New Tag'), tag('Remaster', 'Remaster')]
    } as unknown as BasicDataViewModel;
    const wrapper = mountSelector([]);
    const groups = wrapper.findAll('.tag-group').map((group) => ({
      label: group.find('.tag-group-label').text(),
      tags: group.findAll('input').map((checkbox) => checkbox.attributes('aria-label'))
    }));
    expect(groups).toEqual([
      { label: 'Re-Somethings', tags: ['Allow Remaster'] },
      { label: 'Quirky', tags: ['Allow Free to Play'] },
      { label: 'Other', tags: ['Allow Brand New Tag'] }
    ]);
  });

  it('gives a help popover only to the groups that have help text', () => {
    useInterLeagueStore().basicData = {
      masterGameTags: [tag('NewGame', 'New Game'), tag('BrandNewTag', 'Brand New Tag')]
    } as unknown as BasicDataViewModel;
    const wrapper = mountSelector([]);
    const helpPopovers = wrapper.findAll('.tag-group-heading').map((heading) => ({ label: heading.find('.tag-group-label').text(), hasHelp: heading.find('.popover').exists() }));
    expect(helpPopovers).toEqual([
      { label: 'Standards', hasHelp: true },
      { label: 'Other', hasHelp: false }
    ]);
  });

  it('bans a tag onto the end of the banned list', async () => {
    const wrapper = mountSelector(['Remaster', 'Port']);
    await setAllowed(wrapper, 'Free to Play', false);
    expect(wrapper.emitted('update:modelValue')).toEqual([[{ banned: ['Remaster', 'Port', 'FreeToPlay'], required: [] }]]);
  });

  it('allows a banned tag', async () => {
    const wrapper = mountSelector(['Remaster', 'Port']);
    await setAllowed(wrapper, 'Remaster', true);
    expect(wrapper.emitted('update:modelValue')).toEqual([[{ banned: ['Port'], required: [] }]]);
  });
});
