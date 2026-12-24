<template>
  <span>
    The following {{ publisherNames.length === 1 ? 'player' : 'players' }} will have at least one
    <template v-if="counterPick">counter pick</template>
    <template v-else>standard game</template>
    round skipped in
    <template v-if="inThisDraft">this draft</template>
    <template v-else>a draft</template>
    because they have too few slots left to fill: {{ publisherNames.join(', ') }}
  </span>
</template>

<script lang="ts">
import { defineComponent, type PropType } from 'vue';

export default defineComponent({
  props: {
    counterPick: { type: Boolean, required: true },
    publisherNames: { type: Array as PropType<string[]>, required: true },
    inThisDraft: { type: Boolean, default: false }
  }
});
</script>
