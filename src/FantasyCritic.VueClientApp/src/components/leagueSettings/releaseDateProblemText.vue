<template>
  <span v-if="problem === 'OutsideYear'">All minimum/maximum release dates must be within {{ year }}.</span>
  <span v-else-if="problem === 'MinimumAfterMaximum'">'Minimum Release Date' cannot be after 'Maximum Release Date'.</span>
  <span v-else-if="problem === 'RangeTooShort'">The range of dates you've chosen is too short. You must have at least a 28 day window for a game to release in.</span>
  <span v-else-if="problem === 'OpensTooLate'">A slot's maximum release date must be at least 28 days after its opening date.</span>
  <span v-else-if="problem === 'OpensAfterMinimum'">A slot's opening date cannot be after its 'Minimum Release Date'.</span>
  <span v-else-if="problem === 'ClosesAfterMaximum'">A slot's closing date cannot be after its 'Maximum Release Date'.</span>
</template>

<script lang="ts">
import { defineComponent, type PropType } from 'vue';

import type { ReleaseDateProblem } from '@/utilities/leagueSlots';

export default defineComponent({
  props: {
    problem: { type: String as PropType<ReleaseDateProblem>, required: true },
    year: { type: Number, required: true }
  }
});
</script>
