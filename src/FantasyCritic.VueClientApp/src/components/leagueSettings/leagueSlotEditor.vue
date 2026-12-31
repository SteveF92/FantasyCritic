<template>
  <div :class="{ 'form-beside': formBeside }">
    <div class="slot-table">
      <table class="table table-striped" :class="{ copying }">
        <thead>
          <tr class="bg-secondary">
            <th scope="col" colspan="2">Slot</th>
          </tr>
        </thead>
        <tbody>
          <template v-for="list in lists" :key="list.name">
            <template v-for="row in list.rows" :key="row.key">
              <tr class="slot-row" :class="{ 'selected-row': row.key === shownRow?.key }" @click="clickRow(row)">
                <td class="badge-cell">
                  <slotTypeBadge :league-slot="row.leagueSlot" stretched></slotTypeBadge>
                </td>
                <td class="name-cell">
                  <div class="name-line">
                    <button type="button" class="slot-button" :class="{ removed: row.removed }" :aria-pressed="row.key === shownRow?.key">{{ row.slot.slotName || row.title }}</button>
                    <span v-if="row.removed" class="badge text-bg-danger">Removed</span>
                    <span v-else-if="isNew(row)" class="badge text-bg-info">NEW</span>
                    <template v-if="!row.removed">
                      <gameIconPopover v-if="row.draft?.playStarted" icon="compass-drafting" :number="row.draft.draftNumber" :title="`Unlocked with '${row.draft.name}'`">
                        This slot was locked until your {{ ordinal_suffix_of(row.draft.draftNumber) }} draft: '{{ row.draft.name }}', which took place on
                        {{ formatDateLong(row.draft.draftStartedTimestamp) }}.
                      </gameIconPopover>
                      <gameIconPopover v-else-if="row.draft" icon="compass-drafting" :number="row.draft.draftNumber" :title="`Locked until '${row.draft.name}'`">
                        This slot cannot be filled until your {{ ordinal_suffix_of(row.draft.draftNumber) }} draft: '{{ row.draft.name }}'<span v-if="row.draft.scheduledDate"
                          >, which is scheduled for {{ formatDateLong(row.draft.scheduledDate) }}</span
                        >.
                      </gameIconPopover>
                      <gameIconPopover v-if="!customScoresAreExplained(row.slot)" icon="exclamation-triangle" title="Custom Scoring Logic">
                        Slots with custom scoring rules need to have a name, short name, and description, so your league can know what your house rules are.
                      </gameIconPopover>
                      <gameIconPopover v-if="!slotDatesAreValid(row.slot, year)" icon="exclamation-triangle" title="Invalid dates chosen">
                        <p v-if="combinesDraftWithDates(row.slot)">A slot cannot be tied to a draft while also having opening/closing dates.</p>
                        <p v-if="!isOpenLongEnough(row.slot)">All slots must be open for at least a week.</p>
                        <p v-if="!hasNoDateAfterYear(row.slot, year)">All dates must be before the end of {{ year }}.</p>
                        <p v-if="opensBeforeSeason(row.slot, year)">Opening dates must be within the {{ year }} season.</p>
                        <p v-if="closesBeforeYear(row.slot, year)">Closing date must be in {{ year }}.</p>
                        <p v-for="problem in getReleaseDateProblems(row.slot, year)" :key="problem">
                          <releaseDateProblemText :problem="problem" :year="year"></releaseDateProblemText>
                        </p>
                      </gameIconPopover>
                      <gameIconPopover v-else-if="row.slot.canBeFilledStartingOnDate || row.slot.cannotBeFilledStartingOnDate" icon="calendar-day" title="Date Restricted">
                        <slotDatesText :opening-date="row.slot.canBeFilledStartingOnDate" :closing-date="row.slot.cannotBeFilledStartingOnDate"></slotDatesText>
                      </gameIconPopover>
                    </template>
                  </div>
                </td>
              </tr>
              <tr v-if="!formBeside && row.key === shownRow?.key">
                <td colspan="2" class="form-cell">
                  <removedSlotForm v-if="row.removed" ref="removedForms" :title="row.title" :can-restore="canAddTo(getListName(row))" @restore="restoreSlot(row)"></removedSlotForm>
                  <leagueSlotForm
                    v-else
                    ref="slotForms"
                    :model-value="row.slot"
                    :title="row.title"
                    :counter-pick="row.leagueSlot.counterPick"
                    :year="year"
                    :drafts="drafts"
                    :hide-fill-dates="hideFillDates"
                    :can-move-up="row.index > 0"
                    :can-move-down="row.index < getList(row).length - 1"
                    :can-duplicate="canAddTo(getListName(row))"
                    :can-remove="canRemove(row)"
                    :is-new="isNew(row)"
                    :copying="copying"
                    v-model:open-group="openGroup"
                    @move="(direction) => moveSlot(row, direction)"
                    @duplicate="duplicateSlot(row)"
                    @toggle-copying="toggleCopying"
                    @remove="removeSlot(row)"
                    @update:model-value="(slot) => updateSlot(row, slot)"></leagueSlotForm>
                </td>
              </tr>
            </template>
            <tr>
              <td colspan="2">
                <b-button :id="getAddButtonID(list.name)" variant="outline-primary" size="sm" :disabled="!canAddTo(list.name)" @click="addSlot(list.name)">
                  <template v-if="list.name === 'counterPickSlots'">Add New Counter Pick Slot</template>
                  <template v-else>Add New Game Slot</template>
                </b-button>
              </td>
            </tr>
          </template>
        </tbody>
      </table>
    </div>
    <template v-for="row in besideRows" :key="row.key">
      <removedSlotForm v-if="row.removed" ref="removedForms" class="beside-form" :title="row.title" :can-restore="canAddTo(getListName(row))" @restore="restoreSlot(row)"></removedSlotForm>
      <leagueSlotForm
        v-else
        ref="slotForms"
        class="beside-form"
        :model-value="row.slot"
        :title="row.title"
        :counter-pick="row.leagueSlot.counterPick"
        :year="year"
        :drafts="drafts"
        :hide-fill-dates="hideFillDates"
        :can-move-up="row.index > 0"
        :can-move-down="row.index < getList(row).length - 1"
        :can-duplicate="canAddTo(getListName(row))"
        :can-remove="canRemove(row)"
        :is-new="isNew(row)"
        :copying="copying"
        v-model:open-group="openGroup"
        @move="(direction) => moveSlot(row, direction)"
        @duplicate="duplicateSlot(row)"
        @toggle-copying="toggleCopying"
        @remove="removeSlot(row)"
        @update:model-value="(slot) => updateSlot(row, slot)"></leagueSlotForm>
    </template>
  </div>
</template>

<script lang="ts">
import { defineComponent, type PropType } from 'vue';

import type { LeagueSlotListsRequest, LeagueSlotRequest } from '@/api/clients';
import { ordinal_suffix_of } from '@/globalFunctions';
import type { CopiedOptions, DisplayedLeagueSlot, SlotDraft, SlotOptionGroupName } from '@/types/vueTypes';
import { formatDateLong } from '@/utilities/formatters';
import { counterPicksLimit, maxStandardGames } from '@/utilities/leagueSettingsValidation';
import {
  closesBeforeYear,
  combinesDraftWithDates,
  copyAllButDraft,
  copySlotOptions,
  customScoresAreExplained,
  duplicateSlot,
  getDefaultSlotNames,
  getMovedIndex,
  getReleaseDateProblems,
  getRemovedSlot,
  hasNoDateAfterYear,
  isOpenLongEnough,
  isSaved,
  moveSlot,
  newSlotRequest,
  opensBeforeSeason,
  placeRemovedSlots,
  slotDatesAreValid,
  type RemovedSlot,
  type SlotMoveDirection
} from '@/utilities/leagueSlots';
import GameIconPopover from '@/components/league/gameTables/gameIconPopover.vue';
import SlotDatesText from '@/components/league/gameTables/slotDatesText.vue';
import SlotTypeBadge from '@/components/league/gameTables/slotTypeBadge.vue';
import LeagueSlotForm from '@/components/leagueSettings/leagueSlotForm.vue';
import ReleaseDateProblemText from '@/components/leagueSettings/releaseDateProblemText.vue';
import RemovedSlotForm from '@/components/leagueSettings/removedSlotForm.vue';
import { useMediaQuery } from '@/composables/useMediaQuery';

interface SlotRow {
  key: string;
  title: string;
  // In the list as it will be saved. For a removed slot, where restoring it puts it back.
  index: number;
  removed: boolean;
  slot: LeagueSlotRequest;
  leagueSlot: DisplayedLeagueSlot;
  draft: SlotDraft | undefined;
}

type SlotListName = keyof LeagueSlotListsRequest;

interface LeagueSlotEditorData {
  selectedKey: string | null;
  // Stays open as another slot is selected, to set the same option on several.
  openGroup: SlotOptionGroupName | undefined;
  // While set, clicking a slot copies these options to it from the selected one.
  copying: CopiedOptions | undefined;
  // Kept here to be shown and restored. The slots the page has, and saves, no longer include them.
  removedSlots: Record<SlotListName, RemovedSlot[]>;
}

function getRowKey(index: number, counterPick: boolean): string {
  return `${counterPick ? 'counter-pick' : 'standard'}-${index}`;
}

function getListName(row: SlotRow): SlotListName {
  return row.leagueSlot.counterPick ? 'counterPickSlots' : 'standardGameSlots';
}

function getListRowKey(listName: SlotListName, index: number): string {
  return getRowKey(index, listName === 'counterPickSlots');
}

function getRemovedRowKey(slot: LeagueSlotRequest): string {
  return `removed-${slot.leagueSlotID}`;
}

// The slots are numbered as shown, so removing one doesn't rename the ones after it until the removal is saved.
function slotRows(slots: LeagueSlotRequest[], removedSlots: RemovedSlot[], counterPick: boolean, drafts: SlotDraft[]): SlotRow[] {
  const removedIDs = new Set(removedSlots.map((removed) => removed.slot.leagueSlotID));
  const shownSlots = placeRemovedSlots(slots, removedSlots);
  const titles = getDefaultSlotNames(shownSlots, counterPick);
  return shownSlots.map((slot, position) => {
    const removed = isSaved(slot) && removedIDs.has(slot.leagueSlotID);
    const index = shownSlots.slice(0, position).filter((earlier) => !isSaved(earlier) || !removedIDs.has(earlier.leagueSlotID)).length;
    return {
      key: removed ? getRemovedRowKey(slot) : getRowKey(index, counterPick),
      title: titles[position],
      index,
      removed,
      slot,
      leagueSlot: { ...slot, counterPick },
      draft: drafts.find((draft) => draft.draftNumber === slot.opensStartingWithDraftNumber)
    };
  });
}

// Laid out like a publisher's table of games, one row per slot. The selected slot's form is beside the table, or on a
// small screen, under its row.
export default defineComponent({
  setup() {
    return { formBeside: useMediaQuery('(min-width: 992px)') };
  },
  components: {
    GameIconPopover,
    LeagueSlotForm,
    ReleaseDateProblemText,
    RemovedSlotForm,
    SlotDatesText,
    SlotTypeBadge
  },
  props: {
    modelValue: { type: Object as PropType<LeagueSlotListsRequest>, required: true },
    year: { type: Number, required: true },
    drafts: { type: Array as PropType<SlotDraft[]>, default: () => [] },
    hideFillDates: { type: Boolean }
  },
  emits: {
    'update:modelValue': (_value: LeagueSlotListsRequest) => true
  },
  data(): LeagueSlotEditorData {
    return {
      selectedKey: null,
      openGroup: undefined,
      copying: undefined,
      removedSlots: { standardGameSlots: [], counterPickSlots: [] }
    };
  },
  computed: {
    lists(): { name: SlotListName; rows: SlotRow[] }[] {
      return [
        { name: 'standardGameSlots', rows: slotRows(this.modelValue.standardGameSlots, this.removedSlots.standardGameSlots, false, this.drafts) },
        { name: 'counterPickSlots', rows: slotRows(this.modelValue.counterPickSlots, this.removedSlots.counterPickSlots, true, this.drafts) }
      ];
    },
    rows(): SlotRow[] {
      return this.lists.flatMap((list) => list.rows);
    },
    // Every slot of a league that doesn't exist yet is new, which isn't worth saying.
    marksNewSlots(): boolean {
      return this.rows.some((row) => isSaved(row.slot));
    },
    shownRow(): SlotRow | undefined {
      const selected = this.rows.find((row) => row.key === this.selectedKey);
      return selected ?? (this.formBeside ? this.rows[0] : undefined);
    },
    // A list of one, so that the form's updates go to the row it was made for, even one sent as another row is selected.
    besideRows(): SlotRow[] {
      return this.formBeside && this.shownRow ? [this.shownRow] : [];
    }
  },
  watch: {
    // Adding or removing slots can select another one.
    'rows.length'(): void {
      this.copying = undefined;
    }
  },
  mounted() {
    document.addEventListener('keydown', this.stopCopyingOnEscape);
  },
  beforeUnmount() {
    document.removeEventListener('keydown', this.stopCopyingOnEscape);
  },
  methods: {
    formatDateLong,
    ordinal_suffix_of,
    closesBeforeYear,
    combinesDraftWithDates,
    customScoresAreExplained,
    getListName,
    getReleaseDateProblems,
    hasNoDateAfterYear,
    isOpenLongEnough,
    opensBeforeSeason,
    slotDatesAreValid,
    isNew(row: SlotRow): boolean {
      return this.marksNewSlots && !isSaved(row.slot);
    },
    canAddTo(listName: SlotListName): boolean {
      const standardGames = this.modelValue.standardGameSlots.length;
      const limit = listName === 'counterPickSlots' ? counterPicksLimit(standardGames) : maxStandardGames;
      return this.modelValue[listName].length < limit;
    },
    canRemove(row: SlotRow): boolean {
      return row.leagueSlot.counterPick || this.modelValue.standardGameSlots.length > 1;
    },
    getAddButtonID(listName: SlotListName): string {
      return `${listName}-add`;
    },
    async toggleCopying(options: CopiedOptions): Promise<void> {
      this.copying = this.copying ? undefined : options;
      await this.$nextTick();
      // On a small screen, the slots above the form move as it changes size.
      if (!this.formBeside && this.shownRow) {
        this.getSlotButton(this.shownRow.key)?.scrollIntoView({ block: 'nearest' });
      }
    },
    stopCopyingOnEscape(event: KeyboardEvent): void {
      if (event.key === 'Escape') {
        this.copying = undefined;
      }
    },
    clickRow(row: SlotRow): void {
      if (!this.copying || !this.shownRow) {
        this.selectRow(row);
      } else if (!row.removed && row.key !== this.shownRow.key) {
        const copiesAllButDraft = this.copying === 'All' && this.drafts.length < 2;
        this.updateSlot(row, copiesAllButDraft ? copyAllButDraft(row.slot, this.shownRow.slot) : copySlotOptions(row.slot, this.shownRow.slot, this.copying));
      }
    },
    selectRow(row: SlotRow): void {
      const closes = !this.formBeside && this.selectedKey === row.key;
      this.selectedKey = closes ? null : row.key;
    },
    updateSlot(row: SlotRow, slot: LeagueSlotRequest): void {
      this.updateList(getListName(row), this.getList(row).with(row.index, slot));
    },
    // For the page, when it adds slots itself. Under its row, the form would open among the slots of someone who may only
    // want to set their number.
    selectNewSlot(listName: SlotListName, index: number): void {
      if (this.formBeside) {
        this.selectedKey = getListRowKey(listName, index);
      }
    },
    async addSlot(listName: SlotListName): Promise<void> {
      const slots = this.modelValue[listName];
      const button = this.getAddButton(listName);
      const topBefore = button.getBoundingClientRect().top;
      this.updateList(listName, [...slots, newSlotRequest()]);
      this.selectedKey = getListRowKey(listName, slots.length);
      await this.$nextTick();

      if (this.formBeside) {
        this.scrollBackTo(button, topBefore);
      } else {
        this.getSlotButton(this.selectedKey)?.scrollIntoView({ block: 'nearest' });
      }
    },
    // A saved slot stays in its place, to be restored. A new one is just gone.
    async removeSlot(row: SlotRow): Promise<void> {
      const listName = getListName(row);
      const slots = this.getList(row).toSpliced(row.index, 1);
      if (isSaved(row.slot)) {
        const shownSlots = this.lists.find((list) => list.name === listName)!.rows.map((shown) => shown.slot);
        this.removedSlots[listName] = [...this.removedSlots[listName], getRemovedSlot(shownSlots, shownSlots.indexOf(row.slot))];
        this.updateList(listName, slots);
        this.selectedKey = getRemovedRowKey(row.slot);
        await this.$nextTick();
        (this.$refs.removedForms as InstanceType<typeof RemovedSlotForm>[])[0].focusRestoreButton();
        return;
      }

      const nextKey = getListRowKey(listName, Math.min(row.index, slots.length - 1));
      this.updateList(listName, slots);
      this.selectedKey = this.formBeside && slots.length > 0 ? nextKey : null;
      await this.$nextTick();
      (this.getSlotButton(nextKey) ?? this.getAddButton(listName)).focus();
    },
    async restoreSlot(row: SlotRow): Promise<void> {
      const listName = getListName(row);
      this.removedSlots[listName] = this.removedSlots[listName].filter((removed) => removed.slot.leagueSlotID !== row.slot.leagueSlotID);
      this.updateList(listName, this.getList(row).toSpliced(row.index, 0, row.slot));
      this.selectedKey = getRowKey(row.index, row.leagueSlot.counterPick);
      await this.$nextTick();
      this.getShownForm().focusRemoveButton();
    },
    async moveSlot(row: SlotRow, direction: SlotMoveDirection): Promise<void> {
      const slots = moveSlot(this.getList(row), row.index, direction);
      await this.showFormAt(row, slots, getMovedIndex(row.index, direction));
      this.getShownForm().focusMoveButton(direction);
    },
    async duplicateSlot(row: SlotRow): Promise<void> {
      await this.showFormAt(row, duplicateSlot(this.getList(row), row.index), row.index + 1);
      this.getShownForm().focusDuplicateButton();
    },
    // On a small screen the form moves with its row. This keeps the button where it was, to be pressed again.
    async showFormAt(row: SlotRow, slots: LeagueSlotRequest[], index: number): Promise<void> {
      const topBefore = this.getShownForm().$el.getBoundingClientRect().top;
      this.updateList(getListName(row), slots);
      this.selectedKey = getRowKey(index, row.leagueSlot.counterPick);
      await this.$nextTick();
      this.scrollBackTo(this.getShownForm().$el, topBefore);
    },
    scrollBackTo(element: HTMLElement, topBefore: number): void {
      const distanceMoved = element.getBoundingClientRect().top - topBefore;
      if (distanceMoved !== 0) {
        window.scrollBy({ top: distanceMoved, behavior: 'instant' });
      }
    },
    getAddButton(listName: SlotListName): HTMLElement {
      return (this.$el as HTMLElement).querySelector<HTMLElement>(`#${this.getAddButtonID(listName)}`)!;
    },
    getSlotButton(key: string): HTMLElement | undefined {
      const index = this.rows.findIndex((row) => row.key === key);
      return (this.$el as HTMLElement).querySelectorAll<HTMLElement>('.slot-button')[index];
    },
    getShownForm(): InstanceType<typeof LeagueSlotForm> {
      return (this.$refs.slotForms as InstanceType<typeof LeagueSlotForm>[])[0];
    },
    getList(row: SlotRow): LeagueSlotRequest[] {
      return this.modelValue[getListName(row)];
    },
    updateList(listName: SlotListName, slots: LeagueSlotRequest[]): void {
      this.$emit('update:modelValue', { ...this.modelValue, [listName]: slots });
    }
  }
});
</script>

<style scoped>
/* The same columns as the game counts above. */
.form-beside {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  align-items: start;
  column-gap: 3rem;
}

.beside-form {
  position: sticky;
  top: calc(var(--top-nav-height, 0px) + 1rem);
}

.slot-table {
  border: 2px solid var(--bs-gray-600);
}

.slot-table table {
  margin-bottom: 0;
}

.slot-table th {
  height: 35px;
  padding: 5px;
  border-top: none;
}

.slot-table td {
  height: 35px;
  padding: 5px;
  border: 1px solid var(--bs-border-color);
}

/* As narrow as the widest badge. */
.slot-table .badge-cell {
  width: 1px;
  vertical-align: middle;
  border-right: 0;
}

.slot-table .name-cell {
  border-left: 0;
}

.slot-table .form-cell {
  padding: 1rem;
}

.slot-row {
  cursor: pointer;
}

.copying .slot-row {
  cursor: copy;
}

.slot-row:hover {
  --bs-table-bg-state: rgba(var(--bs-primary-rgb), 0.2);
}

.slot-row.selected-row {
  --bs-table-bg-state: rgba(var(--bs-primary-rgb), 0.4);
}

.name-line {
  display: flex;
  align-items: center;
  gap: 0.5rem;
}

.slot-button {
  width: 100%;
  padding: 0;
  border: 0;
  background: none;
  color: inherit;
  text-align: left;
  overflow-wrap: anywhere;
}

.slot-button.removed {
  text-decoration: line-through;
}
</style>
