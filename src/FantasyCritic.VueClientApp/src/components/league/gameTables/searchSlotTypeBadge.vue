<template>
  <button type="button" class="highlight-area" :class="{ highlight: selected }" :aria-pressed="selected">
    <span v-if="!leagueSlot" class="badge tag-badge regular-slot-badge search-tag">ALL</span>
    <span v-else-if="requiredTags.length === 0" class="badge tag-badge regular-slot-badge search-tag">
      <span aria-hidden="true">REG</span>
      <span class="visually-hidden">Regular Slot</span>
    </span>
    <masterGameTagBadge v-else-if="requiredTags.length === 1" :tag-name="requiredTags[0]" short no-popover class="search-tag"></masterGameTagBadge>
    <span v-else class="badge tag-badge search-tag" :style="getMultiBadgeColor(requiredTags)">
      <span aria-hidden="true">FLEX</span>
      <span class="visually-hidden">Flex Slot: {{ flexTagNames }}</span>
    </span>
  </button>
</template>

<script lang="ts">
import { defineComponent, type PropType } from 'vue';

import type { LeagueSlotViewModel } from '@/api/clients';
import { getMatchingTag, getMultiBadgeColor } from '@/utilities/masterGameTags';
import MasterGameTagBadge from '@/components/shared/masterGameTagBadge.vue';

export default defineComponent({
  setup() {
    return { getMultiBadgeColor };
  },
  components: {
    MasterGameTagBadge
  },
  props: {
    // Null searches for every slot at once.
    leagueSlot: { type: Object as PropType<LeagueSlotViewModel | null>, required: true },
    selected: { type: Boolean, default: false }
  },
  computed: {
    requiredTags(): string[] {
      return this.leagueSlot?.requirements.requiredTags ?? [];
    },
    flexTagNames(): string {
      return this.requiredTags.map((x) => getMatchingTag(x).readableName).join(', ');
    }
  }
});
</script>

<style scoped>
.regular-slot-badge {
  background-color: #cccccc;
}

.search-tag:hover {
  opacity: 0.8;
}

/* Positioned to hold the badge's hidden text in. */
.highlight-area {
  position: relative;
  display: flex;
  justify-content: center;
  align-items: center;
  padding: 5px;
  border: 0;
  border-radius: 10px;
  background: none;
}

.highlight {
  background-color: black;
}
</style>
