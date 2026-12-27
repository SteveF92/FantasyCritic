<template>
  <gameIconPopover icon="lock" :title="`Locked until '${draft.name}'`">
    This slot cannot be filled until your {{ ordinal_suffix_of(draft.draftNumber) }} draft: '{{ draft.name }}'<span v-if="draft.scheduledDate"
      >, which is scheduled for {{ formatDateLong(draft.scheduledDate) }}</span
    >.
  </gameIconPopover>
</template>

<script lang="ts">
import { defineComponent, type PropType } from 'vue';

import { ordinal_suffix_of } from '@/globalFunctions';
import type { SlotDraft } from '@/types/vueTypes';
import { formatDateLong } from '@/utilities/formatters';
import GameIconPopover from '@/components/league/gameTables/gameIconPopover.vue';

// Shown in place of a game while the slot waits for a draft to start.
export default defineComponent({
  components: {
    GameIconPopover
  },
  props: {
    draft: { type: Object as PropType<SlotDraft>, required: true }
  },
  methods: {
    formatDateLong,
    ordinal_suffix_of
  }
});
</script>
