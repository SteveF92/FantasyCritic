<template>
  <div :class="{ 'form-beside': formBeside }">
    <div class="slot-table">
      <table class="table table-striped">
        <thead>
          <tr class="bg-secondary">
            <th scope="col" colspan="2">Slot</th>
          </tr>
        </thead>
        <tbody>
          <template v-for="row in rows" :key="row.key">
            <tr class="slot-row" :class="{ 'selected-row': row.key === shownRow?.key }" @click="selectRow(row)">
              <td class="badge-cell">
                <slotTypeBadge :league-slot="row.leagueSlot" stretched></slotTypeBadge>
              </td>
              <td class="name-cell">
                <div class="name-line">
                  <button type="button" class="slot-button" :aria-pressed="row.key === shownRow?.key">{{ row.slot.slotName || row.title }}</button>
                  <gameIconPopover v-if="row.draft?.playStarted" icon="compass-drafting" :title="`Unlocked with '${row.draft.name}'`">
                    This slot was locked until your {{ ordinal_suffix_of(row.draft.draftNumber) }} draft: '{{ row.draft.name }}', which took place on
                    {{ formatDateLong(row.draft.draftStartedTimestamp) }}.
                  </gameIconPopover>
                  <gameIconPopover v-else-if="row.draft" icon="compass-drafting" :title="`Locked until '${row.draft.name}'`">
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
                </div>
              </td>
            </tr>
            <tr v-if="!formBeside && row.key === shownRow?.key">
              <td colspan="2" class="form-cell">
                <leagueSlotForm
                  ref="slotForms"
                  :model-value="row.slot"
                  :title="row.title"
                  :counter-pick="row.leagueSlot.counterPick"
                  :year="year"
                  :drafts="drafts"
                  :one-shot-league="oneShotLeague"
                  :can-move-up="row.index > 0"
                  :can-move-down="row.index < getList(row).length - 1"
                  v-model:open-group="openGroup"
                  @move="(direction) => moveSlot(row, direction)"
                  @update:model-value="(slot) => updateSlot(row, slot)"></leagueSlotForm>
              </td>
            </tr>
          </template>
        </tbody>
      </table>
    </div>
    <leagueSlotForm
      v-for="row in besideRows"
      ref="slotForms"
      :key="row.key"
      class="beside-form"
      :model-value="row.slot"
      :title="row.title"
      :counter-pick="row.leagueSlot.counterPick"
      :year="year"
      :drafts="drafts"
      :one-shot-league="oneShotLeague"
      :can-move-up="row.index > 0"
      :can-move-down="row.index < getList(row).length - 1"
      v-model:open-group="openGroup"
      @move="(direction) => moveSlot(row, direction)"
      @update:model-value="(slot) => updateSlot(row, slot)"></leagueSlotForm>
  </div>
</template>

<script lang="ts">
import { defineComponent, type PropType } from 'vue';

import type { LeagueSlotListsRequest, LeagueSlotRequest } from '@/api/clients';
import { ordinal_suffix_of } from '@/globalFunctions';
import type { DisplayedLeagueSlot, SlotDraft, SlotOptionGroupName } from '@/types/vueTypes';
import { formatDateLong } from '@/utilities/formatters';
import {
  closesBeforeYear,
  combinesDraftWithDates,
  customScoresAreExplained,
  getMovedIndex,
  getReleaseDateProblems,
  hasNoDateAfterYear,
  isOpenLongEnough,
  moveSlot,
  opensBeforeSeason,
  slotDatesAreValid,
  type SlotMoveDirection
} from '@/utilities/leagueSlots';
import GameIconPopover from '@/components/league/gameTables/gameIconPopover.vue';
import SlotDatesText from '@/components/league/gameTables/slotDatesText.vue';
import SlotTypeBadge from '@/components/league/gameTables/slotTypeBadge.vue';
import LeagueSlotForm from '@/components/leagueSettings/leagueSlotForm.vue';
import ReleaseDateProblemText from '@/components/leagueSettings/releaseDateProblemText.vue';
import { useMediaQuery } from '@/composables/useMediaQuery';

interface SlotRow {
  key: string;
  title: string;
  index: number;
  slot: LeagueSlotRequest;
  leagueSlot: DisplayedLeagueSlot;
  draft: SlotDraft | undefined;
}

interface LeagueSlotEditorData {
  selectedKey: string | null;
  // Stays open as another slot is selected, to set the same option on several.
  openGroup: SlotOptionGroupName | undefined;
}

function getRowKey(index: number, counterPick: boolean): string {
  return `${counterPick ? 'counter-pick' : 'standard'}-${index}`;
}

function getListName(row: SlotRow): keyof LeagueSlotListsRequest {
  return row.leagueSlot.counterPick ? 'counterPickSlots' : 'standardGameSlots';
}

function slotRows(slots: LeagueSlotRequest[], counterPick: boolean, drafts: SlotDraft[]): SlotRow[] {
  return slots.map((slot, index) => ({
    key: getRowKey(index, counterPick),
    title: `${counterPick ? 'Counter Pick' : 'Game'} ${index + 1}`,
    index,
    slot,
    leagueSlot: { ...slot, counterPick },
    draft: drafts.find((draft) => draft.draftNumber === slot.opensStartingWithDraftNumber)
  }));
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
    SlotDatesText,
    SlotTypeBadge
  },
  props: {
    modelValue: { type: Object as PropType<LeagueSlotListsRequest>, required: true },
    year: { type: Number, required: true },
    drafts: { type: Array as PropType<SlotDraft[]>, default: () => [] },
    oneShotLeague: { type: Boolean }
  },
  emits: {
    'update:modelValue': (_value: LeagueSlotListsRequest) => true
  },
  data(): LeagueSlotEditorData {
    return {
      selectedKey: null,
      openGroup: undefined
    };
  },
  computed: {
    rows(): SlotRow[] {
      return [...slotRows(this.modelValue.standardGameSlots, false, this.drafts), ...slotRows(this.modelValue.counterPickSlots, true, this.drafts)];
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
  methods: {
    formatDateLong,
    ordinal_suffix_of,
    closesBeforeYear,
    combinesDraftWithDates,
    customScoresAreExplained,
    getReleaseDateProblems,
    hasNoDateAfterYear,
    isOpenLongEnough,
    opensBeforeSeason,
    slotDatesAreValid,
    selectRow(row: SlotRow): void {
      const closes = !this.formBeside && this.selectedKey === row.key;
      this.selectedKey = closes ? null : row.key;
    },
    updateSlot(row: SlotRow, slot: LeagueSlotRequest): void {
      this.updateList(row, this.getList(row).with(row.index, slot));
    },
    async moveSlot(row: SlotRow, direction: SlotMoveDirection): Promise<void> {
      const topBefore = this.getShownForm().$el.getBoundingClientRect().top;
      this.updateList(row, moveSlot(this.getList(row), row.index, direction));
      this.selectedKey = getRowKey(getMovedIndex(row.index, direction), row.leagueSlot.counterPick);
      await this.$nextTick();

      const slotForm = this.getShownForm();
      slotForm.focusMoveButton(direction);
      // On a small screen the form moves with its row. This keeps the button where it was, to be pressed again.
      const distanceMoved = slotForm.$el.getBoundingClientRect().top - topBefore;
      if (distanceMoved !== 0) {
        window.scrollBy({ top: distanceMoved, behavior: 'instant' });
      }
    },
    getShownForm(): InstanceType<typeof LeagueSlotForm> {
      return (this.$refs.slotForms as InstanceType<typeof LeagueSlotForm>[])[0];
    },
    getList(row: SlotRow): LeagueSlotRequest[] {
      return this.modelValue[getListName(row)];
    },
    updateList(row: SlotRow, slots: LeagueSlotRequest[]): void {
      this.$emit('update:modelValue', { ...this.modelValue, [getListName(row)]: slots });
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
</style>
