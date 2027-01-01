<template>
  <b-alert variant="warning" :model-value="true">
    <p v-if="problem.isScheduled">There are issues that will prevent {{ draftNameToSay }} from being started on {{ formatDateLong(problem.date) }}:</p>
    <p v-else>There are issues that will prevent {{ draftNameToSay }} from being started:</p>
    <ul class="mb-0">
      <li v-if="problem.games">
        You've chosen to draft {{ problem.games.toDraft }} {{ problem.games.toDraft === 1 ? 'game' : 'games' }}, but only {{ problem.games.fillable }} of your slots will be usable at draft time, due
        to the restrictions you placed on them.
      </li>
      <li v-if="problem.counterPicks">
        You've chosen to draft {{ problem.counterPicks.toDraft }} {{ problem.counterPicks.toDraft === 1 ? 'counter pick' : 'counter picks' }}, but only {{ problem.counterPicks.fillable }} of your
        slots will be usable at draft time, due to the restrictions you placed on them.
      </li>
      <li v-if="problem.missesSlots">At least one of your slots will be locked out by the time the draft starts, due to the restrictions you placed on it.</li>
    </ul>
  </b-alert>
</template>

<script lang="ts">
import { defineComponent, type PropType } from 'vue';

import type { DraftStartProblem } from '@/utilities/draftStart';
import { formatDateLong } from '@/utilities/formatters';

// Says that a draft won't be able to start on its date, or today when it has none, and which of its slots are why.
export default defineComponent({
  props: {
    problem: { type: Object as PropType<DraftStartProblem>, required: true },
    // Left out when the league has only one draft, whose name doesn't matter.
    draftName: { type: String, default: undefined }
  },
  methods: {
    formatDateLong
  },
  computed: {
    draftNameToSay(): string {
      return this.draftName ?? 'the draft';
    }
  }
});
</script>
