import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { createPinia, setActivePinia } from 'pinia';
import { flushPromises, mount } from '@vue/test-utils';

import type { BasicDataViewModel, LeagueSlotListsRequest, MasterGameTagViewModel } from '@/api/clients';
import { useInterLeagueStore } from '@/store/interLeagueStore';
import type { SlotDraft } from '@/types/vueTypes';
import GameIconPopover from '@/components/league/gameTables/gameIconPopover.vue';
import SlotTypeBadge from '@/components/league/gameTables/slotTypeBadge.vue';
import LeagueSlotEditor from '@/components/leagueSettings/leagueSlotEditor.vue';
import SlotOptionGroup from '@/components/leagueSettings/slotOptionGroup.vue';
import MasterGameTagSelector from '@/components/shared/masterGameTagSelector.vue';
import { slotRequest } from '../../slotRequest';

function tag(name: string, readableName: string) {
  return { name, readableName, shortName: name, systemTagOnly: false, badgeColor: '000000', description: '', examples: [] } as unknown as MasterGameTagViewModel;
}

const port = tag('Port', 'Port');
const remake = tag('Remake', 'Remake');

const slots: LeagueSlotListsRequest = {
  standardGameSlots: [
    slotRequest({ leagueSlotID: 'a' }),
    slotRequest({ leagueSlotID: 'b', slotName: 'Blast from the Past' }, { requiredTags: ['Remake'] })
  ],
  counterPickSlots: [slotRequest({ leagueSlotID: 'x' })]
};

const drafts: SlotDraft[] = [
  { draftID: 'spring', draftNumber: 1, name: 'Spring Draft', scheduledDate: undefined, playStarted: true },
  { draftID: 'fall', draftNumber: 2, name: 'Fall Draft', scheduledDate: '2027-09-01', playStarted: false }
];

function mountEditor(largeScreen: boolean, editorDrafts: SlotDraft[] = [], editorSlots: LeagueSlotListsRequest = slots, attachTo?: HTMLElement) {
  vi.stubGlobal('matchMedia', () => ({ matches: largeScreen, addEventListener: vi.fn(), removeEventListener: vi.fn() }));
  const wrapper = mount(LeagueSlotEditor, {
    attachTo,
    props: {
      modelValue: editorSlots,
      year: 2027,
      drafts: editorDrafts,
      'onUpdate:modelValue': (modelValue: LeagueSlotListsRequest) => wrapper.setProps({ modelValue })
    },
    global: { stubs: { SlotTypeBadge: true, GameIconPopover: true, MasterGameTagSelector: true } }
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

function tagSelector(wrapper: Editor, id: string) {
  return wrapper.findAllComponents(MasterGameTagSelector).find((selector) => selector.props('id') === id);
}

function optionGroup(wrapper: Editor, fieldID: string) {
  return wrapper.findAllComponents(SlotOptionGroup).find((group) => group.find(`#${fieldID}`).exists())!;
}

function shownGroups(wrapper: Editor) {
  return wrapper.findAllComponents(SlotOptionGroup).filter((group) => (group.element as HTMLElement).style.display !== 'none');
}

function moveButton(wrapper: Editor, direction: 'Up' | 'Down') {
  return wrapper.find(`[aria-label="Move ${direction}"]`);
}

function addButton(wrapper: Editor, listName: keyof LeagueSlotListsRequest) {
  return wrapper.find(`#${listName}-add`);
}

function buttonNamed(wrapper: Editor, name: string) {
  return wrapper.findAll('button').find((button) => button.text() === name)!;
}

function removeButton(wrapper: Editor) {
  return buttonNamed(wrapper, 'Remove Slot');
}

function removedRows(wrapper: Editor): string[] {
  return wrapper
    .findAll('.slot-row')
    .filter((row) => row.text().includes('Removed'))
    .map((row) => row.find('.slot-button').text());
}

function slotIDs(wrapper: Editor, listName: keyof LeagueSlotListsRequest) {
  return wrapper.props('modelValue')[listName].map((slot) => slot.leagueSlotID);
}

function newRows(wrapper: Editor): number[] {
  return wrapper.findAll('.slot-row').flatMap((row, index) => (row.text().includes('NEW') ? [index] : []));
}

function openFields(wrapper: Editor): string[] {
  const openGroups = wrapper.findAllComponents(SlotOptionGroup).filter((group) => group.find('button').attributes('aria-expanded') === 'true');
  return openGroups.map((group) => group.find('input, select').attributes('id')!);
}

describe('leagueSlotEditor', () => {
  beforeEach(() => {
    setActivePinia(createPinia());
    useInterLeagueStore().basicData = { masterGameTags: [port, remake], supportedYears: [{ year: 2027, startDate: '2026-12-04T00:00:00' }] } as unknown as BasicDataViewModel;
  });

  afterEach(() => {
    vi.unstubAllGlobals();
  });

  it('has a row for every game and then every counter pick, under its name if it has one', () => {
    expect(rowNames(mountEditor(true))).toEqual(['Regular Game 1', 'Blast from the Past', 'Counter Pick 1']);
  });

  it('starts on the first slot when the form is beside the table, and shows the slot that is clicked', async () => {
    const wrapper = mountEditor(true);
    expect(pressedRows(wrapper)).toEqual(['Regular Game 1']);

    await wrapper.findAll('.slot-button')[1].trigger('click');
    expect(pressedRows(wrapper)).toEqual(['Blast from the Past']);
    expect(wrapper.find('h3').text()).toBe('Remake 1');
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
    expect(named).toEqual(slotRequest({ leagueSlotID: 'a', slotName: 'Wildcard' }));
    expect(others).toEqual([slots.standardGameSlots[1]]);
  });

  it("gives the slot's badge the name being typed", async () => {
    const wrapper = mountEditor(true);
    await wrapper.find('#slotName').setValue('Wildcard');
    expect(wrapper.findAllComponents(SlotTypeBadge).map((badge) => badge.props('leagueSlot').slotName)).toEqual(['Wildcard', 'Blast from the Past', undefined]);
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

  it('makes a short name upper case as it is typed, leaving the cursor where it was', async () => {
    const wrapper = mountEditor(true);
    const input = wrapper.find<HTMLInputElement>('#slotShortName');
    await input.setValue('WLD');

    input.element.value = 'WiLD';
    input.element.setSelectionRange(2, 2);
    await input.trigger('input');
    expect(input.element.value).toBe('WILD');
    expect(input.element.selectionStart).toBe(2);
    expect(wrapper.props('modelValue').standardGameSlots[0].slotShortName).toBe('WILD');
    expect(wrapper.findAllComponents(SlotTypeBadge)[0].props('leagueSlot').slotShortName).toBe('WILD');
  });

  it('keeps a short name within its length when upper case is longer', async () => {
    const wrapper = mountEditor(true);
    await wrapper.find('#slotShortName').setValue('straße');
    expect(wrapper.props('modelValue').standardGameSlots[0].slotShortName).toBe('STRASS');
  });

  it('trims a short name, and clears one that is only spaces', async () => {
    const wrapper = mountEditor(true);
    const input = wrapper.find('#slotShortName');
    await input.setValue(' WLD ');
    await input.trigger('change');
    expect(wrapper.props('modelValue').standardGameSlots[0].slotShortName).toBe('WLD');

    await input.setValue('   ');
    await input.trigger('change');
    expect(wrapper.props('modelValue').standardGameSlots[0].slotShortName).toBeUndefined();
  });

  it('describes a slot, keeping line breaks, trimming the ends and clearing one that is only spaces', async () => {
    const wrapper = mountEditor(true);
    const textarea = wrapper.find('#slotDescription');
    await textarea.setValue(' Anything goes.\nEven a port. ');
    await textarea.trigger('change');
    expect(wrapper.props('modelValue').standardGameSlots).toEqual([
      slotRequest({ leagueSlotID: 'a', slotDescription: 'Anything goes.\nEven a port.' }),
      slots.standardGameSlots[1]
    ]);

    await textarea.setValue('   ');
    await textarea.trigger('change');
    expect(wrapper.props('modelValue').standardGameSlots[0].slotDescription).toBeUndefined();
  });

  // A browser sends the name box's last change event while the form is being removed, if the box still has focus.
  it("starts the color at the slot's usual one, saves a chosen one without its #, and goes back when it is cleared", async () => {
    const wrapper = mountEditor(true);
    const input = wrapper.find<HTMLInputElement>('#slotColor');
    const clearButton = () => wrapper.find('.color-input button');
    expect(input.element.value).toBe('#cccccc');
    expect(clearButton().exists()).toBe(false);

    await input.setValue('#12ab34');
    expect(wrapper.props('modelValue').standardGameSlots[0].slotColor).toBe('12ab34');
    expect(input.element.value).toBe('#12ab34');

    await clearButton().trigger('click');
    expect(wrapper.props('modelValue')).toEqual(slots);
    expect(input.element.value).toBe('#cccccc');
    expect(clearButton().exists()).toBe(false);
  });

  it('turns custom scores on and off', async () => {
    const wrapper = mountEditor(true);
    const checkbox = wrapper.find('.beside-form input[type="checkbox"]');
    await checkbox.setValue(true);
    expect(wrapper.props('modelValue').standardGameSlots).toEqual([slotRequest({ leagueSlotID: 'a', usesCustomScores: true }), slots.standardGameSlots[1]]);

    await checkbox.setValue(false);
    expect(wrapper.props('modelValue')).toEqual(slots);
  });

  it('warns in both groups and on the row until a slot with custom scores has a name, short name and description', async () => {
    const wrapper = mountEditor(true);
    const groups = () => ['slotName', 'slotMaximumReleaseDate'].map((fieldID) => optionGroup(wrapper, fieldID));
    const customScores = wrapper.findAllComponents(SlotOptionGroup).at(-1)!;
    await customScores.find('input[type="checkbox"]').setValue(true);
    expect([...groups(), customScores].map((group) => group.findAll('.alert').length)).toEqual([1, 0, 1]);
    expect([...groups(), customScores].map((group) => !!group.props('problem'))).toEqual([true, false, true]);
    expect(wrapper.find('.slot-row').findComponent(GameIconPopover).props('icon')).toBe('exclamation-triangle');

    await wrapper.find('#slotName').setValue('Announced');
    await wrapper.find('#slotShortName').setValue('ANN');
    expect(wrapper.findAll('.beside-form .alert')).toHaveLength(2);

    await wrapper.find('#slotDescription').setValue('10 points if it is announced');
    expect(wrapper.find('.beside-form .alert').exists()).toBe(false);
    expect(wrapper.find('.slot-row').findComponent(GameIconPopover).exists()).toBe(false);
  });

  it('ties a slot to any draft but the first, with an icon on its row, and unties it', async () => {
    const wrapper = mountEditor(true, drafts);
    const select = wrapper.find<HTMLSelectElement>('#slotDraft');
    expect(select.findAll('option').map((option) => option.attributes('value'))).toEqual([undefined, '2']);
    expect(wrapper.findComponent(GameIconPopover).exists()).toBe(false);

    await select.setValue('2');
    expect(wrapper.props('modelValue').standardGameSlots).toEqual([slotRequest({ leagueSlotID: 'a', opensStartingWithDraftNumber: 2 }), slots.standardGameSlots[1]]);
    expect(wrapper.findAll('.slot-row').map((row) => row.findComponent(GameIconPopover).exists())).toEqual([true, false, false]);

    await select.setValue('');
    expect(wrapper.props('modelValue')).toEqual(slots);
    expect(wrapper.findComponent(GameIconPopover).exists()).toBe(false);
  });

  it("keeps a tied slot's icon once its draft has started, but no longer says it is locked", () => {
    const [springDraft, fallDraft] = drafts;
    const iconTitle = (playStarted: boolean) => {
      const wrapper = mountEditor(true, [springDraft, { ...fallDraft, playStarted }], {
        ...slots,
        standardGameSlots: [slotRequest({ leagueSlotID: 'a', opensStartingWithDraftNumber: 2 })]
      });
      return wrapper.findComponent(GameIconPopover).props('title');
    };
    expect(iconTitle(false)).toContain('Locked');
    expect(iconTitle(true)).not.toContain('Locked');
  });

  it("doesn't offer to tie a slot to a draft in a league with only one", () => {
    expect(mountEditor(true, drafts.slice(0, 1)).find('#slotDraft').exists()).toBe(false);
  });

  it('sets and clears the dates a slot can be filled, with an icon on its row', async () => {
    const wrapper = mountEditor(true);
    const rowIcon = () => wrapper.find('.slot-row').findComponent(GameIconPopover);
    await wrapper.find('#slotOpeningDate').setValue('2027-03-01');
    await wrapper.find('#slotClosingDate').setValue('2027-08-01');
    expect(wrapper.props('modelValue').standardGameSlots).toEqual([
      slotRequest({ leagueSlotID: 'a', canBeFilledStartingOnDate: '2027-03-01', cannotBeFilledStartingOnDate: '2027-08-01' }),
      slots.standardGameSlots[1]
    ]);
    expect(rowIcon().props('icon')).toBe('calendar-day');

    await wrapper.find('#slotOpeningDate').setValue('');
    await wrapper.find('#slotClosingDate').setValue('');
    expect(wrapper.props('modelValue')).toEqual(slots);
    expect(rowIcon().exists()).toBe(false);
  });

  it('warns in the form and on the row when the dates are less than a week apart', async () => {
    const wrapper = mountEditor(true);
    await wrapper.find('#slotOpeningDate').setValue('2027-03-01');
    await wrapper.find('#slotClosingDate').setValue('2027-03-07');
    expect(wrapper.find('.beside-form .alert').exists()).toBe(true);
    expect(wrapper.find('.slot-row').findComponent(GameIconPopover).props('icon')).toBe('exclamation-triangle');

    await wrapper.find('#slotClosingDate').setValue('2027-03-08');
    expect(wrapper.find('.beside-form .alert').exists()).toBe(false);
  });

  it.each(['2028-01-01', '2026-12-31'])('warns in the form and on the row about a closing date outside the year: %s', async (date) => {
    const wrapper = mountEditor(true);
    const closingDate = wrapper.find('#slotClosingDate');
    await closingDate.setValue(date);
    expect(wrapper.findAll('.beside-form .alert')).toHaveLength(1);
    expect(wrapper.find('.slot-row').findComponent(GameIconPopover).props('icon')).toBe('exclamation-triangle');

    await closingDate.setValue('2027-12-31');
    expect(wrapper.find('.beside-form .alert').exists()).toBe(false);
  });

  it('warns in the form and on the row about an opening date before the season starts', async () => {
    const wrapper = mountEditor(true);
    const openingDate = wrapper.find('#slotOpeningDate');
    await openingDate.setValue('2026-12-03');
    expect(wrapper.findAll('.beside-form .alert')).toHaveLength(1);
    expect(optionGroup(wrapper, 'slotOpeningDate').props('problem')).toBeDefined();
    expect(wrapper.find('.slot-row').findComponent(GameIconPopover).props('icon')).toBe('exclamation-triangle');

    await openingDate.setValue('2026-12-04');
    expect(wrapper.find('.beside-form .alert').exists()).toBe(false);
  });

  it('opens one group of options at a time, and keeps it open when another slot is selected', async () => {
    const wrapper = mountEditor(true);
    expect(openFields(wrapper)).toEqual([]);

    await optionGroup(wrapper, 'slotName').find('button').trigger('click');
    expect(openFields(wrapper)).toEqual(['slotName']);

    await optionGroup(wrapper, 'slotOpeningDate').find('button').trigger('click');
    expect(openFields(wrapper)).toEqual(['slotOpeningDate']);

    await wrapper.findAll('.slot-button')[1].trigger('click');
    expect(openFields(wrapper)).toEqual(['slotOpeningDate']);

    await optionGroup(wrapper, 'slotOpeningDate').find('button').trigger('click');
    expect(openFields(wrapper)).toEqual([]);
  });

  it('moves a slot with everything set on it, and keeps it selected', async () => {
    const wrapper = mountEditor(true);
    await moveButton(wrapper, 'Down').trigger('click');
    expect(wrapper.props('modelValue').standardGameSlots.map((slot) => slot.leagueSlotID)).toEqual(['b', 'a']);
    expect(wrapper.props('modelValue').standardGameSlots[0]).toEqual(slots.standardGameSlots[1]);
    expect(wrapper.props('modelValue').counterPickSlots).toEqual(slots.counterPickSlots);
    expect(pressedRows(wrapper)).toEqual(['Regular Game 1']);

    await moveButton(wrapper, 'Up').trigger('click');
    expect(wrapper.props('modelValue')).toEqual(slots);
    expect(pressedRows(wrapper)).toEqual(['Regular Game 1']);
  });

  it('only moves a slot within its own list, and has no buttons for the only slot of its kind', async () => {
    const wrapper = mountEditor(true);
    const disabled = () => (['Up', 'Down'] as const).map((direction) => moveButton(wrapper, direction).attributes('disabled') !== undefined);
    expect(disabled()).toEqual([true, false]);

    await wrapper.findAll('.slot-button')[1].trigger('click');
    expect(disabled()).toEqual([false, true]);

    await wrapper.findAll('.slot-button')[2].trigger('click');
    expect(moveButton(wrapper, 'Up').exists()).toBe(false);
  });

  it.each([true, false])('keeps the focus on the button, or on the other one at the end of the list (large screen: %s)', async (largeScreen) => {
    const threeSlots = { ...slots, standardGameSlots: [...slots.standardGameSlots, slotRequest({ leagueSlotID: 'c' })] };
    const wrapper = mountEditor(largeScreen, [], threeSlots, document.body);
    await wrapper.findAll('.slot-button')[0].trigger('click');
    await moveButton(wrapper, 'Down').trigger('click');
    await flushPromises();
    expect(document.activeElement).toBe(moveButton(wrapper, 'Down').element);

    await moveButton(wrapper, 'Down').trigger('click');
    await flushPromises();
    expect(document.activeElement).toBe(moveButton(wrapper, 'Up').element);
    wrapper.unmount();
  });

  it.each([true, false])('adds a slot to the end of either list, marks it as new and shows its form (large screen: %s)', async (largeScreen) => {
    Element.prototype.scrollIntoView = vi.fn();
    const wrapper = mountEditor(largeScreen, [], slots, document.body);
    expect(newRows(wrapper)).toEqual([]);

    await addButton(wrapper, 'standardGameSlots').trigger('click');
    expect(slotIDs(wrapper, 'standardGameSlots')).toEqual(['a', 'b', undefined]);
    expect(pressedRows(wrapper)).toEqual(['Regular Game 2']);
    expect(wrapper.find('.form-heading').text()).toContain('NEW');

    await addButton(wrapper, 'counterPickSlots').trigger('click');
    expect(slotIDs(wrapper, 'counterPickSlots')).toEqual(['x', undefined]);
    expect(pressedRows(wrapper)).toEqual(['Counter Pick 2']);
    expect(newRows(wrapper)).toEqual([2, 4]);
    wrapper.unmount();
  });

  it('marks no slot as new when none are saved', async () => {
    const wrapper = mountEditor(true, [], { standardGameSlots: [slotRequest()], counterPickSlots: [] });
    await addButton(wrapper, 'counterPickSlots').trigger('click');
    expect(rowNames(wrapper)).toEqual(['Regular Game 1', 'Counter Pick 1']);
    expect(newRows(wrapper)).toEqual([]);
  });

  it.each([true, false])('duplicates a slot as a new one, and keeps the focus on the button (large screen: %s)', async (largeScreen) => {
    const wrapper = mountEditor(largeScreen, [], slots, document.body);
    await wrapper.findAll('.slot-button')[1].trigger('click');
    await buttonNamed(wrapper, 'Duplicate Slot').trigger('click');
    await flushPromises();
    const [, original, copy] = wrapper.props('modelValue').standardGameSlots;
    expect(copy).toEqual({ ...original, leagueSlotID: undefined });
    expect(wrapper.find('h3').text()).toBe('Remake 2');
    expect(newRows(wrapper)).toEqual([2]);
    expect(document.activeElement).toBe(buttonNamed(wrapper, 'Duplicate Slot').element);
    wrapper.unmount();
  });

  it.each([true, false])('keeps a removed slot in its place until it is restored (large screen: %s)', async (largeScreen) => {
    const wrapper = mountEditor(largeScreen, [], slots, document.body);
    await wrapper.findAll('.slot-button')[0].trigger('click');
    await wrapper.find('#slotName').setValue('Wildcard');
    const edited = wrapper.props('modelValue');
    await removeButton(wrapper).trigger('click');
    await flushPromises();
    expect(slotIDs(wrapper, 'standardGameSlots')).toEqual(['b']);
    expect(rowNames(wrapper)).toEqual(['Wildcard', 'Blast from the Past', 'Counter Pick 1']);
    expect(removedRows(wrapper)).toEqual(['Wildcard']);
    expect(pressedRows(wrapper)).toEqual(['Wildcard']);
    expect(wrapper.find('#slotName').exists()).toBe(false);
    expect(document.activeElement).toBe(buttonNamed(wrapper, 'Restore Slot').element);

    // The slots left can still be edited.
    await wrapper.findAll('.slot-button')[1].trigger('click');
    expect(wrapper.find('h3').text()).toBe('Remake 1');
    await wrapper.find('#slotShortName').setValue('PAST');
    expect(wrapper.props('modelValue').standardGameSlots).toEqual([{ ...slots.standardGameSlots[1], slotShortName: 'PAST' }]);
    await wrapper.find('#slotShortName').setValue('');

    await wrapper.findAll('.slot-button')[0].trigger('click');
    await buttonNamed(wrapper, 'Restore Slot').trigger('click');
    await flushPromises();
    expect(wrapper.props('modelValue')).toEqual(edited);
    expect(removedRows(wrapper)).toEqual([]);
    expect(wrapper.find<HTMLInputElement>('#slotName').element.value).toBe('Wildcard');
    expect(document.activeElement).toBe(removeButton(wrapper).element);
    wrapper.unmount();
  });

  it('cannot restore a counter pick once there are as many as games', async () => {
    const wrapper = mountEditor(true, [], { standardGameSlots: [slotRequest({ leagueSlotID: 'a' })], counterPickSlots: [slotRequest({ leagueSlotID: 'x' })] });
    await wrapper.findAll('.slot-button')[1].trigger('click');
    await removeButton(wrapper).trigger('click');
    expect(buttonNamed(wrapper, 'Restore Slot').attributes('disabled')).toBeUndefined();

    await addButton(wrapper, 'counterPickSlots').trigger('click');
    await wrapper.findAll('.slot-button')[1].trigger('click');
    expect(removedRows(wrapper)).toEqual(['Counter Pick 1']);
    expect(buttonNamed(wrapper, 'Restore Slot').attributes('disabled')).toBeDefined();
  });

  it.each([true, false])('removes a new slot for good, then focuses the one that took its place (large screen: %s)', async (largeScreen) => {
    const newSlots = { standardGameSlots: [slotRequest(), slots.standardGameSlots[1]], counterPickSlots: [slotRequest()] };
    const wrapper = mountEditor(largeScreen, [], newSlots, document.body);
    await wrapper.findAll('.slot-button')[0].trigger('click');
    await removeButton(wrapper).trigger('click');
    await flushPromises();
    expect(rowNames(wrapper)).toEqual(['Blast from the Past', 'Counter Pick 1']);
    expect(document.activeElement?.textContent).toBe('Blast from the Past');
    // Under its row, the next slot's form would put its own Remove button in the same place.
    expect(pressedRows(wrapper)).toEqual(largeScreen ? ['Blast from the Past'] : []);

    await wrapper.findAll('.slot-button')[1].trigger('click');
    await removeButton(wrapper).trigger('click');
    await flushPromises();
    expect(wrapper.props('modelValue').counterPickSlots).toEqual([]);
    expect(document.activeElement).toBe(addButton(wrapper, 'counterPickSlots').element);
    wrapper.unmount();
  });

  it('keeps at least one game, at most 50, and no more counter picks than games', async () => {
    const disabled = (element: { attributes: (name: string) => string | undefined }) => element.attributes('disabled') !== undefined;
    const oneOfEach = mountEditor(true, [], { standardGameSlots: [slotRequest()], counterPickSlots: [slotRequest()] });
    expect(disabled(removeButton(oneOfEach))).toBe(true);
    expect(disabled(addButton(oneOfEach, 'counterPickSlots'))).toBe(true);
    await oneOfEach.findAll('.slot-button')[1].trigger('click');
    expect(disabled(removeButton(oneOfEach))).toBe(false);
    expect(disabled(buttonNamed(oneOfEach, 'Duplicate Slot'))).toBe(true);

    const full = mountEditor(true, [], { standardGameSlots: Array.from({ length: 50 }, () => slotRequest()), counterPickSlots: [] });
    expect(disabled(addButton(full, 'standardGameSlots'))).toBe(true);
    expect(disabled(buttonNamed(full, 'Duplicate Slot'))).toBe(true);
    expect(disabled(removeButton(full))).toBe(false);
  });

  it.each([true, false])("copies one group's options to each slot that is clicked, until it is pressed again (large screen: %s)", async (largeScreen) => {
    Element.prototype.scrollIntoView = vi.fn();
    const tied = { ...slots, standardGameSlots: [slotRequest({ leagueSlotID: 'a', slotName: 'Wildcard', opensStartingWithDraftNumber: 2 }), slots.standardGameSlots[1]] };
    const wrapper = mountEditor(largeScreen, drafts, tied);
    const row = (index: number) => wrapper.findAll('.slot-button')[index];
    const copyButton = () => optionGroup(wrapper, 'slotDraft').find('.copy-button');
    if (!largeScreen) {
      await row(0).trigger('click');
    }
    await copyButton().trigger('click');
    expect(copyButton().text()).toBe('Stop Copying');
    expect(shownGroups(wrapper)).toHaveLength(1);

    for (const index of [0, 1, 2]) {
      await row(index).trigger('click');
    }
    const { standardGameSlots, counterPickSlots } = wrapper.props('modelValue');
    expect(standardGameSlots).toEqual([tied.standardGameSlots[0], { ...slots.standardGameSlots[1], opensStartingWithDraftNumber: 2 }]);
    expect(counterPickSlots).toEqual([slotRequest({ leagueSlotID: 'x', opensStartingWithDraftNumber: 2 })]);
    expect(pressedRows(wrapper)).toEqual(['Wildcard']);

    await copyButton().trigger('click');
    await row(1).trigger('click');
    expect(pressedRows(wrapper)).toEqual(['Blast from the Past']);
    expect(wrapper.props('modelValue')).toEqual({ standardGameSlots, counterPickSlots });
  });

  it('copies everything with Copy All to..., but not to a removed slot, and stops on Escape', async () => {
    const wrapper = mountEditor(true, drafts, slots, document.body);
    await removeButton(wrapper).trigger('click');
    await wrapper.findAll('.slot-button')[1].trigger('click');
    const groupCount = shownGroups(wrapper).length;
    await buttonNamed(wrapper, 'Copy All to...').trigger('click');
    expect(shownGroups(wrapper)).toHaveLength(groupCount);
    expect(wrapper.find('.copy-button').exists()).toBe(false);
    await wrapper.findAll('.slot-button')[0].trigger('click');
    await wrapper.findAll('.slot-button')[2].trigger('click');
    expect(wrapper.props('modelValue')).toEqual({
      standardGameSlots: [slots.standardGameSlots[1]],
      counterPickSlots: [{ ...slots.standardGameSlots[1], leagueSlotID: 'x' }]
    });

    document.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape' }));
    await wrapper.findAll('.slot-button')[0].trigger('click');
    expect(removedRows(wrapper)).toEqual(['Regular Game 1']);
    expect(pressedRows(wrapper)).toEqual(['Regular Game 1']);
    wrapper.unmount();
  });

  it('stops copying when a slot is added', async () => {
    const wrapper = mountEditor(true);
    await buttonNamed(wrapper, 'Copy All to...').trigger('click');
    await addButton(wrapper, 'standardGameSlots').trigger('click');
    await flushPromises();
    expect(buttonNamed(wrapper, 'Copy All to...')).toBeDefined();
    expect(pressedRows(wrapper)).toEqual(['Regular Game 2']);
  });

  it("shows what is set on each group's button", async () => {
    const wrapper = mountEditor(true);
    const header = (fieldID: string) => optionGroup(wrapper, fieldID).find('button').text();
    expect(wrapper.find('.option-group-value').exists()).toBe(false);

    await wrapper.find('#slotName').setValue('Wildcard');
    await wrapper.find('#slotShortName').setValue('WLD');
    await wrapper.find('#slotOpeningDate').setValue('2027-03-01');
    await wrapper.find('#slotMaximumReleaseDate').setValue('2027-09-30');
    expect(header('slotName')).toContain('Wildcard');
    expect(header('slotName')).toContain('WLD');
    expect(header('slotOpeningDate')).toContain('March 01, 2027');
    expect(header('slotMaximumReleaseDate')).toContain('September 30, 2027');
  });

  it('offers either a draft or dates once a slot has the other', async () => {
    const wrapper = mountEditor(true, drafts);
    await wrapper.find('#slotDraft').setValue('2');
    expect(wrapper.find('#slotClosingDate').exists()).toBe(false);

    await wrapper.find('#slotDraft').setValue('');
    await wrapper.find('#slotClosingDate').setValue('2027-10-01');
    expect(wrapper.find('#slotDraft').exists()).toBe(false);

    await wrapper.find('#slotClosingDate').setValue('');
    expect(wrapper.find('#slotDraft').exists()).toBe(true);
  });

  it('warns in both groups and on the row about a slot that already has both a draft and a date', async () => {
    const wrapper = mountEditor(true, drafts, {
      ...slots,
      standardGameSlots: [slotRequest({ leagueSlotID: 'a', opensStartingWithDraftNumber: 2, cannotBeFilledStartingOnDate: '2027-10-01' })]
    });
    const rowIcons = () => wrapper.findAllComponents(GameIconPopover).map((icon) => icon.props('icon'));
    for (const fieldID of ['slotDraft', 'slotClosingDate']) {
      expect(optionGroup(wrapper, fieldID).findAll('.alert')).toHaveLength(1);
      expect(optionGroup(wrapper, fieldID).props('problem')).toBeDefined();
    }
    expect(rowIcons()).toEqual(['compass-drafting', 'exclamation-triangle']);
    expect(wrapper.findAllComponents(GameIconPopover).map((icon) => icon.props('number'))).toEqual([2, undefined]);

    await wrapper.find('#slotClosingDate').setValue('');
    expect(wrapper.find('.beside-form .alert').exists()).toBe(false);
    expect(rowIcons()).toEqual(['compass-drafting']);
  });

  it('offers no opening or closing dates when they are hidden, except to a slot that already has one', async () => {
    const wrapper = mountEditor(true, [], { ...slots, standardGameSlots: [slots.standardGameSlots[0], slotRequest({ cannotBeFilledStartingOnDate: '2027-08-01' })] });
    await wrapper.setProps({ hideFillDates: true });
    expect(wrapper.find('#slotOpeningDate').exists()).toBe(false);

    await wrapper.findAll('.slot-button')[1].trigger('click');
    expect(wrapper.find('#slotClosingDate').exists()).toBe(true);
  });

  it('sets and clears the dates a game must release between, also without opening and closing dates', async () => {
    const wrapper = mountEditor(true);
    await wrapper.setProps({ hideFillDates: true });
    const [minimum, maximum] = [wrapper.find('#slotMinimumReleaseDate'), wrapper.find('#slotMaximumReleaseDate')];
    await minimum.setValue('2027-07-01');
    await maximum.setValue('2027-09-30');
    expect(wrapper.props('modelValue').standardGameSlots).toEqual([
      slotRequest({ leagueSlotID: 'a' }, { mustBeReleasedAfterOrOnDate: '2027-07-01', mustBeReleasedBeforeOrOnDate: '2027-09-30' }),
      slots.standardGameSlots[1]
    ]);
    // The badge has the icon for these.
    expect(wrapper.find('.slot-row').findComponent(GameIconPopover).exists()).toBe(false);

    await minimum.setValue('');
    await maximum.setValue('');
    expect(wrapper.props('modelValue')).toEqual(slots);
  });

  it('warns in the form and on the row about release dates that are too close or clash with the closing date', async () => {
    const wrapper = mountEditor(true);
    const rowIcon = () => wrapper.find('.slot-row').findComponent(GameIconPopover).props('icon');
    await wrapper.find('#slotMinimumReleaseDate').setValue('2027-06-10');
    await wrapper.find('#slotMaximumReleaseDate').setValue('2027-06-30');
    const alertCounts = () => ['slotClosingDate', 'slotMaximumReleaseDate'].map((fieldID) => optionGroup(wrapper, fieldID).findAll('.alert').length);
    expect(alertCounts()).toEqual([0, 1]);
    expect(optionGroup(wrapper, 'slotClosingDate').props('problem')).toBeUndefined();
    expect(rowIcon()).toBe('exclamation-triangle');

    // Either date could be the one to change, so both groups say so.
    await wrapper.find('#slotClosingDate').setValue('2027-07-02');
    expect(alertCounts()).toEqual([1, 2]);
    expect(optionGroup(wrapper, 'slotClosingDate').props('problem')).toBeDefined();

    await wrapper.find('#slotMinimumReleaseDate').setValue('2027-06-01');
    await wrapper.find('#slotClosingDate').setValue('2027-07-01');
    expect(wrapper.find('.beside-form .alert').exists()).toBe(false);
    expect(rowIcon()).toBe('calendar-day');
  });

  // A date the picker refuses would never show the manager why it isn't allowed.
  it('lets every date picker choose an invalid date', () => {
    const pickers = mountEditor(true).findAll('input[type="date"]');
    expect(pickers).toHaveLength(4);
    pickers.forEach((picker) => expect([picker.attributes('min'), picker.attributes('max')]).toEqual([undefined, undefined]));
  });

  it('saves a last change to the slot it was typed for, not the one just selected', async () => {
    const wrapper = mountEditor(true);
    const input = wrapper.find<HTMLInputElement>('#slotName');
    await input.setValue('Wildcard ');
    const parent = wrapper.find('.beside-form').element.parentElement!;
    vi.spyOn(parent, 'removeChild').mockImplementation((child) => {
      input.element.dispatchEvent(new Event('change'));
      return Node.prototype.removeChild.call(parent, child) as typeof child;
    });

    await wrapper.findAll('.slot-button')[1].trigger('click');
    expect(pressedRows(wrapper)).toEqual(['Blast from the Past']);
    expect(wrapper.props('modelValue').standardGameSlots).toEqual([slotRequest({ leagueSlotID: 'a', slotName: 'Wildcard' }), slots.standardGameSlots[1]]);
  });

  it("sets a slot's required tags, and warns about Port", async () => {
    const wrapper = mountEditor(true);
    expect(wrapper.text()).not.toContain("don't allow the tag 'Port'");

    await tagSelector(wrapper, 'slotRequiredTags')!.vm.$emit('update:modelValue', [port, remake]);
    expect(wrapper.props('modelValue').standardGameSlots[0].requirements.requiredTags).toEqual(['Port', 'Remake']);
    expect(wrapper.text()).toContain("don't allow the tag 'Port'");
  });

  it("sets a slot's banned tags, and doesn't offer the tags of one list in the other", async () => {
    const wrapper = mountEditor(true);
    await wrapper.findAll('.slot-button')[1].trigger('click');
    expect(tagSelector(wrapper, 'slotBannedTags')!.props('excludedTagNames')).toEqual(['Remake']);

    await tagSelector(wrapper, 'slotBannedTags')!.vm.$emit('update:modelValue', [port]);
    expect(wrapper.props('modelValue').standardGameSlots[1].requirements).toMatchObject({ requiredTags: ['Remake'], bannedTags: ['Port'] });
    expect(tagSelector(wrapper, 'slotRequiredTags')!.props('excludedTagNames')).toEqual(['Port']);
  });

  it('warns about a tag that is both required and banned', async () => {
    const wrapper = mountEditor(true);
    await wrapper.findAll('.slot-button')[1].trigger('click');
    expect(wrapper.find('.alert').exists()).toBe(false);

    await tagSelector(wrapper, 'slotBannedTags')!.vm.$emit('update:modelValue', [remake]);
    expect(wrapper.find('.alert').text()).toContain('Remake');
  });

  it('lets a counter pick have a name and tags', async () => {
    const wrapper = mountEditor(true);
    await wrapper.findAll('.slot-button')[2].trigger('click');
    await tagSelector(wrapper, 'slotRequiredTags')!.vm.$emit('update:modelValue', [remake]);
    await tagSelector(wrapper, 'slotBannedTags')!.vm.$emit('update:modelValue', [port]);
    expect(wrapper.props('modelValue').counterPickSlots[0].requirements).toMatchObject({ requiredTags: ['Remake'], bannedTags: ['Port'] });

    await wrapper.find('#slotName').setValue('Nemesis');
    expect(wrapper.props('modelValue').counterPickSlots[0].slotName).toBe('Nemesis');
  });
});
