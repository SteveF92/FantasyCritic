<template>
  <span class="highlight-area" :class="{ highlight: selected }">
    <button v-if="!leagueSlot" type="button" class="badge tag-badge mg-badge-text all-badge" :aria-pressed="selected">ALL</button>
    <slotTypeBadge v-else :league-slot="leagueSlot" :pressed="selected" stretched></slotTypeBadge>
  </span>
</template>

<script lang="ts">
import { defineComponent, type PropType } from 'vue';

import type { LeagueSlotViewModel } from '@/api/clients';
import SlotTypeBadge from '@/components/league/gameTables/slotTypeBadge.vue';

export default defineComponent({
  components: {
    SlotTypeBadge
  },
  props: {
    // Null searches for every slot at once.
    leagueSlot: { type: Object as PropType<LeagueSlotViewModel | null>, required: true },
    selected: { type: Boolean, default: false }
  }
});
</script>

<style scoped>
.all-badge {
  border: 0;
  background-color: #cccccc;
}

.highlight-area {
  display: flex;
  justify-content: center;
  align-items: center;
  padding: 5px;
  border-radius: 10px;
}

.highlight-area:hover {
  opacity: 0.8;
}

.highlight {
  background-color: black;
}
</style>
