import { describe, expect, it } from 'vitest';
import { mount } from '@vue/test-utils';

import type { DraftSettingsRequest } from '@/api/clients';
import { ValidationField } from '@/validation';
import ExplainerBox from '@/components/generic/explainerBox.vue';
import DraftCreationSettings from '@/components/leagueSettings/DraftCreationSettings.vue';

function draft(counterPicksToDraft: number, counterPickDraftOrderMode: string): DraftSettingsRequest {
  return {
    name: 'Draft',
    scheduledDate: undefined,
    gamesToDraft: 6,
    counterPicksToDraft,
    counterPicksMustBeFromThisDraft: true,
    standardGameDraftOrderMode: 'Snake',
    counterPickDraftOrderMode
  };
}

function mountSettings(drafts: DraftSettingsRequest[]) {
  const wrapper = mount(DraftCreationSettings, {
    props: {
      modelValue: drafts,
      standardGames: 12,
      gameMode: drafts.length > 1 ? ('Multi Draft' as const) : ('Standard' as const),
      'onUpdate:modelValue': (modelValue: DraftSettingsRequest[]) => wrapper.setProps({ modelValue })
    },
    global: { components: { ValidationField }, stubs: { FontAwesomeIcon: true } },
    attachTo: document.body
  });
  return wrapper;
}

type Settings = ReturnType<typeof mountSettings>;

function cardsAreReadonly(wrapper: Settings): boolean[] {
  return wrapper.findAll<HTMLFieldSetElement>('fieldset').map((fieldset) => fieldset.element.disabled);
}

function editButtons(wrapper: Settings) {
  return wrapper.findAll('button').filter((button) => button.text() === 'Edit Draft Styles');
}

function counterPickMode(wrapper: Settings, index = 0): string {
  return wrapper.props('modelValue')[index].counterPickDraftOrderMode;
}

const draftStyleWarning = '.draft-styles .alert-warning';

describe('DraftCreationSettings', () => {
  it('locks the draft styles, and has them follow the number of counter picks', async () => {
    const wrapper = mountSettings([draft(1, 'Snake')]);
    expect(cardsAreReadonly(wrapper)).toEqual([true, true]);
    expect(wrapper.text()).not.toContain('even number of counter picks');

    await wrapper.find('#counterPicksToDraft-0').setValue(2);
    expect(counterPickMode(wrapper)).toBe('Linear');
    expect(wrapper.text()).toContain('even number of counter picks');
    expect(wrapper.find(draftStyleWarning).exists()).toBe(false);

    await wrapper.find('#counterPicksToDraft-0').setValue(3);
    expect(counterPickMode(wrapper)).toBe('Snake');
  });

  it('unlocks them with Edit, warns about a style that is not the default, and then leaves it alone', async () => {
    const wrapper = mountSettings([draft(2, 'Linear')]);
    await editButtons(wrapper)[0].trigger('click');
    expect(cardsAreReadonly(wrapper)).toEqual([false, false]);
    expect(editButtons(wrapper)).toHaveLength(0);
    expect(document.activeElement).toBe(wrapper.find('fieldset input:checked').element);
    expect(wrapper.find(draftStyleWarning).exists()).toBe(false);

    await wrapper.findAll('fieldset')[1].find('input[value="Snake"]').setValue(true);
    expect(wrapper.find(draftStyleWarning).exists()).toBe(true);

    await wrapper.find('#counterPicksToDraft-0').setValue('');
    await wrapper.find('#counterPicksToDraft-0').setValue(4);
    expect(counterPickMode(wrapper)).toBe('Snake');
    expect(cardsAreReadonly(wrapper)).toEqual([false, false]);
  });

  it('starts unlocked for a draft that already goes against the defaults', () => {
    const wrapper = mountSettings([draft(2, 'Snake')]);
    expect(cardsAreReadonly(wrapper)).toEqual([false, false]);
    expect(wrapper.find(draftStyleWarning).exists()).toBe(true);
  });

  it('unlocks one draft at a time, and keeps track when a draft is removed', async () => {
    const wrapper = mountSettings([draft(1, 'Snake'), draft(1, 'Snake'), draft(1, 'Snake')]);
    await editButtons(wrapper)[2].trigger('click');
    expect(cardsAreReadonly(wrapper)).toEqual([true, true, true, true, false, false]);

    await wrapper
      .findAll('button')
      .find((button) => button.text() === 'Remove Draft 2')!
      .trigger('click');
    expect(cardsAreReadonly(wrapper)).toEqual([true, true, false, false]);
    expect(wrapper.emitted('removeDraft')).toEqual([[2]]);
  });

  it('cannot remove a draft that slots are tied to', async () => {
    const wrapper = mountSettings([draft(1, 'Snake'), draft(1, 'Snake'), draft(1, 'Snake')]);
    await wrapper.setProps({ tiedDraftNumbers: [3] });
    const removeButtons = wrapper.findAll('button').filter((button) => button.text().startsWith('Remove Draft'));
    expect(removeButtons.map((button) => button.attributes('disabled') !== undefined)).toEqual([false, true]);
    expect(wrapper.find(`#${removeButtons[1].attributes('aria-describedby')}`).exists()).toBe(true);
  });

  it('explains the draft styles once', () => {
    const wrapper = mountSettings([draft(1, 'Snake'), draft(1, 'Snake')]);
    expect(wrapper.findAllComponents(ExplainerBox)).toHaveLength(1);
  });

  it('asks where counter picks come from only after the first draft', () => {
    const wrapper = mountSettings([draft(1, 'Snake'), draft(1, 'Snake')]);
    const asks = wrapper.findAll('.draft-section').map((section) => section.text().includes('Require counter picks to be made on games taken during this draft.'));
    expect(asks).toEqual([false, true]);
  });

  it('locks again when the page replaces the drafts', async () => {
    const wrapper = mountSettings([draft(2, 'Linear')]);
    await editButtons(wrapper)[0].trigger('click');
    await wrapper.setProps({ modelValue: [draft(2, 'Linear')] });
    expect(cardsAreReadonly(wrapper)).toEqual([true, true]);
  });
});
