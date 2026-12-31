<template>
  <div class="draft-slots">
    <table class="table table-striped">
      <thead>
        <tr class="bg-secondary">
          <th scope="col" colspan="2">Slot</th>
          <th scope="col" class="draft-heading">Link with Draft</th>
        </tr>
      </thead>
      <tbody>
        <tr v-for="(entry, position) in slots" :key="`${entry.listName}-${entry.index}`" :class="{ moved: entry.moved }">
          <td class="badge-cell">
            <slotTypeBadge :league-slot="{ ...entry.slot, counterPick: entry.listName === 'counterPickSlots' }" stretched></slotTypeBadge>
          </td>
          <td class="name-cell">{{ getName(entry) }}</td>
          <td class="draft-cell">
            <div class="draft-buttons">
              <b-button
                v-for="choice in choices"
                :key="choice.draftNumber"
                size="sm"
                :variant="choice.draftNumber === draftNumber ? 'primary' : 'secondary'"
                :aria-label="`${getName(entry)}: ${choice.name}`"
                :aria-pressed="choice.draftNumber === draftNumber"
                :disabled="choice.draftNumber === draftNumber || (choice.draftNumber > 1 && !canWaitForDraft(entry.slot))"
                @click="send(position, choice.draftNumber)">
                {{ choice.text }}
              </b-button>
            </div>
          </td>
        </tr>
      </tbody>
    </table>
  </div>
</template>

<script lang="ts">
import { defineComponent, type PropType } from 'vue';

import type { LeagueSlotListsRequest, LeagueSlotRequest } from '@/api/clients';
import { canWaitForDraft, pickupDraftNumber } from '@/utilities/slotDrafts';
import SlotTypeBadge from '@/components/league/gameTables/slotTypeBadge.vue';

export interface DraftSlot {
  listName: keyof LeagueSlotListsRequest;
  index: number;
  slot: LeagueSlotRequest;
  // The last one that was sent to another draft, to find it there.
  moved: boolean;
}

interface DraftChoice {
  draftNumber: number;
  text: string;
  name: string;
}

// The slots of one draft, or those left for pickups, each with a button for every draft it can go to instead.
export default defineComponent({
  components: {
    SlotTypeBadge
  },
  props: {
    slots: { type: Array as PropType<DraftSlot[]>, required: true },
    draftNumber: { type: Number, required: true },
    draftNames: { type: Array as PropType<string[]>, required: true },
    offersPickup: { type: Boolean }
  },
  emits: {
    send: (_slot: DraftSlot, _draftNumber: number) => true
  },
  computed: {
    choices(): DraftChoice[] {
      const drafts = this.draftNames.map((name, index) => ({ draftNumber: index + 1, text: `${index + 1}`, name }));
      return this.offersPickup ? [...drafts, { draftNumber: pickupDraftNumber, text: 'P', name: 'Pickup' }] : drafts;
    }
  },
  methods: {
    canWaitForDraft,
    getName({ slot, listName, index }: DraftSlot): string {
      return slot.slotName || `${listName === 'counterPickSlots' ? 'Counter Pick' : 'Game'} ${index + 1}`;
    },
    // The next slot takes this one's place, under the pointer and with the focus, to be sent to the same draft.
    async send(position: number, draftNumber: number): Promise<void> {
      const topBefore = this.getRow(position)!.getBoundingClientRect().top;
      const button = this.choices.findIndex((choice) => choice.draftNumber === draftNumber);
      this.$emit('send', this.slots[position], draftNumber);
      await this.$nextTick();

      const nextRow = this.getRow(Math.min(position, this.slots.length - 1));
      if (!nextRow) {
        return;
      }
      nextRow.querySelectorAll<HTMLElement>('.draft-buttons button')[button].focus({ preventScroll: true });
      const distanceMoved = (this.getRow(position)?.getBoundingClientRect().top ?? topBefore) - topBefore;
      if (distanceMoved !== 0) {
        window.scrollBy({ top: distanceMoved, behavior: 'instant' });
      }
    },
    getRow(position: number): HTMLElement | undefined {
      return (this.$el as HTMLElement).querySelectorAll<HTMLElement>('tbody tr')[position];
    }
  }
});
</script>

<style scoped>
.draft-slots {
  margin-bottom: 1rem;
  border: 2px solid var(--bs-gray-600);
}

.draft-slots table {
  margin-bottom: 0;
}

.draft-slots th {
  height: 35px;
  padding: 5px;
  border-top: none;
}

.draft-slots td {
  height: 35px;
  padding: 3px 5px;
  border-color: var(--bs-border-color);
  vertical-align: middle;
}

/* As narrow as the widest badge. */
.draft-slots .badge-cell {
  width: 1px;
}

.draft-heading {
  text-align: right;
  white-space: nowrap;
}

/* The buttons wrap before a short name does. */
.name-cell {
  min-width: 5rem;
  overflow-wrap: anywhere;
}

.moved {
  --bs-table-bg-state: rgba(var(--bs-primary-rgb), 0.3);
}

.draft-buttons {
  display: flex;
  flex-wrap: wrap;
  justify-content: flex-end;
  gap: 4px;
}

.draft-buttons .btn {
  min-width: 1.9rem;
  padding: 0.1rem 0.4rem;
}

.draft-buttons .btn-primary:disabled {
  opacity: 1;
}
</style>
