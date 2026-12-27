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
                <button type="button" class="slot-button" :aria-pressed="row.key === shownRow?.key">{{ row.slot.slotName || row.title }}</button>
              </td>
            </tr>
            <tr v-if="!formBeside && row.key === shownRow?.key">
              <td colspan="2" class="form-cell">
                <leagueSlotForm :model-value="row.slot" :title="row.title" :counter-pick="row.leagueSlot.counterPick" @update:model-value="(slot) => updateSlot(row, slot)"></leagueSlotForm>
              </td>
            </tr>
          </template>
        </tbody>
      </table>
    </div>
    <leagueSlotForm
      v-for="row in besideRows"
      :key="row.key"
      class="beside-form"
      :model-value="row.slot"
      :title="row.title"
      :counter-pick="row.leagueSlot.counterPick"
      @update:model-value="(slot) => updateSlot(row, slot)"></leagueSlotForm>
  </div>
</template>

<script lang="ts">
import { defineComponent, type PropType } from 'vue';

import type { LeagueSlotListsRequest, LeagueSlotRequest } from '@/api/clients';
import { DisplayedLeagueSlot } from '@/types/vueTypes';
import SlotTypeBadge from '@/components/league/gameTables/slotTypeBadge.vue';
import LeagueSlotForm from '@/components/leagueSettings/leagueSlotForm.vue';
import { useMediaQuery } from '@/composables/useMediaQuery';

interface SlotRow {
  key: string;
  title: string;
  index: number;
  slot: LeagueSlotRequest;
  leagueSlot: DisplayedLeagueSlot;
}

interface LeagueSlotEditorData {
  selectedKey: string | null;
}

function slotRows(slots: LeagueSlotRequest[], counterPick: boolean): SlotRow[] {
  return slots.map((slot, index) => ({
    key: `${counterPick ? 'counter-pick' : 'standard'}-${index}`,
    title: `${counterPick ? 'Counter Pick' : 'Game'} ${index + 1}`,
    index,
    slot,
    leagueSlot: { ...slot, counterPick }
  }));
}

// Laid out like a publisher's table of games, one row per slot. The selected slot's form is beside the table, or on a
// small screen, under its row.
export default defineComponent({
  setup() {
    return { formBeside: useMediaQuery('(min-width: 992px)') };
  },
  components: {
    LeagueSlotForm,
    SlotTypeBadge
  },
  props: {
    modelValue: { type: Object as PropType<LeagueSlotListsRequest>, required: true }
  },
  emits: {
    'update:modelValue': (_value: LeagueSlotListsRequest) => true
  },
  data(): LeagueSlotEditorData {
    return {
      selectedKey: null
    };
  },
  computed: {
    rows(): SlotRow[] {
      return [...slotRows(this.modelValue.standardGameSlots, false), ...slotRows(this.modelValue.counterPickSlots, true)];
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
    selectRow(row: SlotRow): void {
      const closes = !this.formBeside && this.selectedKey === row.key;
      this.selectedKey = closes ? null : row.key;
    },
    updateSlot(row: SlotRow, slot: LeagueSlotRequest): void {
      const list = row.leagueSlot.counterPick ? 'counterPickSlots' : 'standardGameSlots';
      this.$emit('update:modelValue', { ...this.modelValue, [list]: this.modelValue[list].with(row.index, slot) });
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
