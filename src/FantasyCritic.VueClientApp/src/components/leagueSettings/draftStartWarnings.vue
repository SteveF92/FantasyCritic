<template>
  <template v-for="(problem, index) in problems" :key="index">
    <draftStartWarning v-if="problem" :problem="problem" :draft-name="drafts.length > 1 ? drafts[index].name : undefined"></draftStartWarning>
  </template>
</template>

<script lang="ts">
import { defineComponent, type PropType } from 'vue';

import type { LeagueDraftViewModel } from '@/api/clients';
import type { DraftStartProblem } from '@/utilities/draftStart';
import DraftStartWarning from '@/components/leagueSettings/draftStartWarning.vue';

export default defineComponent({
  components: {
    DraftStartWarning
  },
  props: {
    problems: { type: Array as PropType<(DraftStartProblem | null)[]>, required: true },
    drafts: { type: Array as PropType<Pick<LeagueDraftViewModel, 'name'>[]>, required: true }
  }
});
</script>
