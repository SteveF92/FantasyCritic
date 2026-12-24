<template>
  <span>
    <template v-if="publisherNames.length > 1">The following players had their draft picks skipped: {{ publisherNames.join(', ') }}. See the History page for more information.</template>
    <template v-else-if="skippedByManager">{{ publisherNames[0] }}'s pick was skipped by the league manager.</template>
    <template v-else>
      {{ publisherNames[0] }}'s pick was auto-skipped
      <template v-if="skippedPicks.length === 2">twice</template>
      <template v-else-if="skippedPicks.length > 2">{{ skippedPicks.length }} times</template>
      because they have no open slots.
    </template>
  </span>
</template>

<script lang="ts">
import { defineComponent, type PropType } from 'vue';

import type { SkippedPickViewModel } from '@/api/clients';

export default defineComponent({
  props: {
    skippedPicks: { type: Array as PropType<SkippedPickViewModel[]>, required: true }
  },
  computed: {
    publisherNames(): string[] {
      return [...new Set(this.skippedPicks.map((pick) => pick.publisherName))];
    },
    skippedByManager(): boolean {
      return this.skippedPicks.some((pick) => pick.isManualSkip);
    }
  }
});
</script>
