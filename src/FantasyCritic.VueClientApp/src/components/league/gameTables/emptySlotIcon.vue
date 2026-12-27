<template>
  <gameIconPopover v-if="status.state === 'Closed'" icon="calendar-xmark" title="Locked Out!">
    <slotDatesText :opening-date="status.openingDate" :closing-date="status.closingDate"></slotDatesText>
  </gameIconPopover>
  <gameIconPopover v-else-if="status.state === 'Closing'" icon="calendar-day" title="Warning!">
    <slotDatesText :closing-date="status.closingDate"></slotDatesText>
  </gameIconPopover>
  <gameIconPopover v-else-if="status.draft" icon="lock" :title="`Locked until '${status.draft.name}'`">
    This slot cannot be filled until your {{ ordinal_suffix_of(status.draft.draftNumber) }} draft: '{{ status.draft.name }}'<span v-if="status.draft.scheduledDate"
      >, which is scheduled for {{ formatDateLong(status.draft.scheduledDate) }}</span
    >.
  </gameIconPopover>
  <gameIconPopover v-else icon="lock" :title="`Locked until ${formatDateLong(status.openingDate)}`">
    <slotDatesText :opening-date="status.openingDate" :closing-date="status.closingDate"></slotDatesText>
  </gameIconPopover>
</template>

<script lang="ts">
import { defineComponent, type PropType } from 'vue';

import { ordinal_suffix_of } from '@/globalFunctions';
import { formatDateLong } from '@/utilities/formatters';
import type { EmptySlotStatus } from '@/utilities/leagueSlots';
import GameIconPopover from '@/components/league/gameTables/gameIconPopover.vue';
import SlotDatesText from '@/components/league/gameTables/slotDatesText.vue';

// Shown in place of a game while the slot can't be filled, or won't always be.
export default defineComponent({
  components: {
    GameIconPopover,
    SlotDatesText
  },
  props: {
    status: { type: Object as PropType<EmptySlotStatus>, required: true }
  },
  methods: {
    formatDateLong,
    ordinal_suffix_of
  }
});
</script>
