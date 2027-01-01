import { describe, expect, it } from 'vitest';
import { createPinia, setActivePinia } from 'pinia';
import { mount } from '@vue/test-utils';

import type { BasicDataViewModel, DraftSettingsRequest } from '@/api/clients';
import { useInterLeagueStore } from '@/store/interLeagueStore';
import { ValidationField } from '@/validation';
import ExplainerBox from '@/components/generic/explainerBox.vue';
import DraftCreationSettings from '@/components/leagueSettings/DraftCreationSettings.vue';
import DraftStartWarning from '@/components/leagueSettings/draftStartWarning.vue';
import { slotRequest } from '../../slotRequest';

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
    global: { components: { ValidationField }, stubs: { FontAwesomeIcon: true, SlotTypeBadge: true } },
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

function sameStylesBoxes(wrapper: Settings) {
  return wrapper
    .findAll('.form-check')
    .filter((check) => check.text() === 'Keep the same draft styles as the first draft')
    .map((check) => check.find<HTMLInputElement>('input'));
}

function sameStyles(wrapper: Settings): boolean[] {
  return sameStylesBoxes(wrapper).map((box) => box.element.checked);
}

function styles(wrapper: Settings): string[] {
  return wrapper.props('modelValue').map((x) => `${x.standardGameDraftOrderMode} ${x.counterPickDraftOrderMode}`);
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

  it("shows a later draft's styles, ready to change, only when it does not keep the first draft's", async () => {
    const wrapper = mountSettings([draft(1, 'Snake'), draft(1, 'Snake'), draft(1, 'Snake')]);
    expect(cardsAreReadonly(wrapper)).toEqual([true, true]);
    expect(sameStyles(wrapper)).toEqual([true, true]);

    await sameStylesBoxes(wrapper)[1].setValue(false);
    expect(cardsAreReadonly(wrapper)).toEqual([true, true, false, false]);
    expect(editButtons(wrapper)).toHaveLength(1);

    await wrapper
      .findAll('button')
      .find((button) => button.text() === 'Remove Draft 2')!
      .trigger('click');
    expect(sameStyles(wrapper)).toEqual([false]);
    expect(cardsAreReadonly(wrapper)).toEqual([true, true, false, false]);
    expect(wrapper.emitted('removeDraft')).toEqual([[2]]);
  });

  it("changes the later drafts' styles with the first one's, except those with their own", async () => {
    const wrapper = mountSettings([draft(1, 'Snake'), draft(1, 'Snake'), draft(1, 'Snake')]);
    await sameStylesBoxes(wrapper)[1].setValue(false);
    await editButtons(wrapper)[0].trigger('click');
    await wrapper.findAll('fieldset')[0].find('input[value="Linear"]').setValue(true);
    await wrapper.findAll('fieldset')[1].find('input[value="Linear"]').setValue(true);
    expect(styles(wrapper)).toEqual(['Linear Linear', 'Linear Linear', 'Snake Snake']);

    await sameStylesBoxes(wrapper)[1].setValue(true);
    expect(styles(wrapper)).toEqual(['Linear Linear', 'Linear Linear', 'Linear Linear']);
  });

  it("goes by each draft's own number of counter picks until the first draft's style is changed", async () => {
    const wrapper = mountSettings([draft(1, 'Snake'), draft(2, 'Linear')]);
    expect(sameStyles(wrapper)).toEqual([true]);

    await editButtons(wrapper)[0].trigger('click');
    await wrapper.find('#counterPicksToDraft-0').setValue(2);
    expect(styles(wrapper)).toEqual(['Snake Snake', 'Snake Snake']);
  });

  it('keeps them the same when the page changes the numbers of counter picks', async () => {
    const wrapper = mountSettings([draft(2, 'Snake'), draft(1, 'Snake')]);
    await wrapper.setProps({ modelValue: [draft(2, 'Snake'), draft(2, 'Linear')] });
    expect(styles(wrapper)).toEqual(['Snake Snake', 'Snake Snake']);
  });

  it('starts with the box unchecked for a draft with other styles than the first', () => {
    const wrapper = mountSettings([draft(1, 'Snake'), { ...draft(1, 'Snake'), standardGameDraftOrderMode: 'Linear' }]);
    expect(sameStyles(wrapper)).toEqual([false]);
    expect(cardsAreReadonly(wrapper)).toEqual([true, true, false, false]);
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

  it('leaves the box unchecked when the page changes the drafts, as when a slot is sent to another one', async () => {
    const wrapper = mountSettings([draft(1, 'Snake'), draft(1, 'Snake')]);
    await sameStylesBoxes(wrapper)[0].setValue(false);
    await wrapper.setProps({ modelValue: [draft(0, 'Snake'), draft(2, 'Linear')] });
    expect(sameStyles(wrapper)).toEqual([false]);
  });
});

describe("the drafts' slots", () => {
  const buttonsIn = (section: { findAll: Settings['findAll'] }) => section.findAll('.draft-buttons').map((buttons) => buttons.findAll('button'));

  async function mountWithSlots(draftNumbers: (number | undefined)[], offersPickup = false) {
    const wrapper = mountSettings([draft(0, 'Snake'), draft(0, 'Snake')]);
    const standardGameSlots = draftNumbers.map((opensStartingWithDraftNumber, index) => slotRequest({ opensStartingWithDraftNumber, slotName: `Slot ${index + 1}` }));
    await wrapper.setProps({ slots: { standardGameSlots, counterPickSlots: [slotRequest()] }, offersPickup });
    return wrapper;
  }

  const namesBySection = (wrapper: Settings) => wrapper.findAll('.draft-section').map((section) => section.findAll('.name-cell').map((name) => name.text()));

  it('are listed with each draft, whose numbers are then only shown', async () => {
    const wrapper = await mountWithSlots([undefined, 2, undefined]);
    expect(namesBySection(wrapper)).toEqual([['Slot 1', 'Slot 3', 'Counter Pick 1'], ['Slot 2']]);
    expect(wrapper.find('#gamesToDraft-0').exists()).toBe(false);
    expect(wrapper.find('#counterPicksToDraft-0').exists()).toBe(false);
    expect(wrapper.find('.draft-section').text()).toMatch(/Games to Draft:\s*6\s*Counter Picks to Draft:\s*0/);
  });

  it('are listed from the least to the most special, under the names they have in the whole league', async () => {
    setActivePinia(createPinia());
    const masterGameTags = [
      { name: 'NewGamingFranchise', readableName: 'New Gaming Franchise' },
      { name: 'ExpansionPack', readableName: 'Expansion Pack' }
    ];
    useInterLeagueStore().basicData = { masterGameTags } as unknown as BasicDataViewModel;
    const tagged = (requiredTags: string[], opensStartingWithDraftNumber?: number) => slotRequest({ opensStartingWithDraftNumber }, { requiredTags });
    const wrapper = mountSettings([draft(0, 'Snake'), draft(0, 'Snake')]);
    const standardGameSlots = [
      tagged(['Remake', 'Reimagining'], 2),
      tagged(['ExpansionPack']),
      tagged(['NewGamingFranchise']),
      tagged(['NewGamingFranchise'], 2),
      slotRequest({ slotName: 'House Rules', usesCustomScores: true, opensStartingWithDraftNumber: 2 }),
      tagged([]),
      tagged([], 2)
    ];
    await wrapper.setProps({ slots: { standardGameSlots, counterPickSlots: [slotRequest({ slotShortName: 'BET' })] } });
    expect(namesBySection(wrapper)).toEqual([
      ['Regular Game 2', 'New Gaming Franchise 1', 'Expansion Pack 1', 'Counter Pick 1'],
      ['Regular Game 3', 'New Gaming Franchise 2', 'Flex Slot 1', 'House Rules']
    ]);

    await buttonsIn(wrapper.findAll('.draft-section')[0])[1][1].trigger('click');
    expect(wrapper.emitted('sendSlot')).toEqual([['standardGameSlots', 2, 2]]);
  });

  it('are only counted while they are all alike', async () => {
    const wrapper = mountSettings([draft(0, 'Snake'), draft(0, 'Snake')]);
    await wrapper.setProps({ slots: { standardGameSlots: [slotRequest(), slotRequest({ opensStartingWithDraftNumber: 2 })], counterPickSlots: [] } });
    expect(wrapper.find('.draft-slots').exists()).toBe(false);
    expect(wrapper.find('#gamesToDraft-0').exists()).toBe(true);
    expect(wrapper.find('#counterPicksToDraft-0').exists()).toBe(true);
  });

  it('have a button for each draft, the current one disabled', async () => {
    const wrapper = await mountWithSlots([undefined, 2]);
    const [firstDraft, secondDraft] = wrapper.findAll('.draft-section').map((section) => buttonsIn(section)[0]);
    expect(firstDraft.map((button) => button.text())).toEqual(['1', '2']);
    expect(firstDraft.map((button) => button.attributes('disabled') !== undefined)).toEqual([true, false]);
    expect(secondDraft.map((button) => button.attributes('aria-pressed'))).toEqual(['false', 'true']);

    await firstDraft[1].trigger('click');
    expect(wrapper.emitted('sendSlot')).toEqual([['standardGameSlots', 0, 2]]);
  });

  it('cannot move to a later draft when they have opening dates', async () => {
    const wrapper = await mountWithSlots([undefined], true);
    const standardGameSlots = [slotRequest({ canBeFilledStartingOnDate: '2027-04-01' }), slotRequest({ opensStartingWithDraftNumber: 2 })];
    await wrapper.setProps({ slots: { standardGameSlots, counterPickSlots: [] } });
    const buttons = buttonsIn(wrapper.findAll('.draft-section')[0])[0];
    expect(buttons.map((button) => [button.text(), button.attributes('disabled') !== undefined])).toEqual([
      ['1', true],
      ['2', true],
      ['P', false]
    ]);
  });

  it('can be reset to the recommended ones, only while they are listed and not already those', async () => {
    const wrapper = await mountWithSlots([2, 2]);
    const resetButtons = () => wrapper.findAll('button').filter((button) => button.text() === 'Reset Draft Slots to Recommended');
    await resetButtons()[0].trigger('click');
    expect(wrapper.emitted('resetSlots')).toHaveLength(1);

    const standardGameSlots = [slotRequest({ slotName: 'Slot 1' }), slotRequest({ opensStartingWithDraftNumber: 2 })];
    await wrapper.setProps({ slots: { standardGameSlots, counterPickSlots: [] } });
    expect(wrapper.find('.draft-slots').exists()).toBe(true);
    expect(resetButtons()).toHaveLength(0);

    await wrapper.setProps({ slots: { standardGameSlots: [slotRequest(), slotRequest()], counterPickSlots: [] } });
    expect(wrapper.find('.draft-slots').exists()).toBe(false);
    expect(resetButtons()).toHaveLength(0);
  });

  it("are explained differently when they come from last year's rules", async () => {
    const wrapper = await mountWithSlots([undefined, 2]);
    const explanation = () => wrapper.find('.slots-explainer').text();
    const forNewRules = explanation();
    await wrapper.setProps({ usesLastYearsRules: true });
    expect(explanation()).not.toBe(forNewRules);
  });

  it('can be left for pickups only when asked', async () => {
    const wrapper = await mountWithSlots([undefined, 2, 0], true);
    expect(namesBySection(wrapper)).toEqual([['Slot 1', 'Counter Pick 1'], ['Slot 2'], ['Slot 3']]);
    const buttons = buttonsIn(wrapper.findAll('.draft-section')[0])[0];
    expect(buttons.map((button) => button.text())).toEqual(['1', '2', 'P']);
    await buttons[2].trigger('click');
    expect(wrapper.emitted('sendSlot')).toEqual([['standardGameSlots', 0, 0]]);
  });

  it('warn about a draft without any', async () => {
    const wrapper = await mountWithSlots([undefined, undefined]);
    await wrapper.setProps({ modelValue: [draft(0, 'Snake'), { ...draft(0, 'Snake'), gamesToDraft: 0 }] });
    expect(wrapper.findAll('.draft-section').map((section) => section.find('.draft-problem').exists())).toEqual([false, true]);
  });
});

it('shows what would stop a draft with that draft, and names it only when there are several', async () => {
  const wrapper = mountSettings([draft(1, 'Snake'), draft(1, 'Snake')]);
  expect(wrapper.findComponent(DraftStartWarning).exists()).toBe(false);

  const problem = { date: '2027-08-01', isScheduled: true, games: { toDraft: 6, fillable: 4 }, counterPicks: { toDraft: 1, fillable: 0 }, missesSlots: true };
  await wrapper.setProps({ startProblems: [null, problem] });
  expect(wrapper.findAllComponents(DraftStartWarning)).toHaveLength(1);
  const warning = wrapper.findAll('.draft-section')[1].findComponent(DraftStartWarning);
  expect(warning.props('draftName')).toBe('Draft');
  expect(warning.text()).toContain('August 01, 2027');
  expect(warning.findAll('li').map((item) => item.text())).toEqual([expect.stringMatching(/6 games.*4/), expect.stringMatching(/1 counter pick,.*0/), expect.any(String)]);

  const onlyDraft = mountSettings([draft(1, 'Snake')]);
  await onlyDraft.setProps({ startProblems: [problem] });
  expect(onlyDraft.findComponent(DraftStartWarning).props('draftName')).toBeUndefined();
});
