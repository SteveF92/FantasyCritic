<template>
  <!-- A filter that is set, shown in a line of them, with a button that takes it off -->
  <span class="badge filter-chip">
    <span>{{ label }}</span>
    <button type="button" class="filter-chip-remove" :aria-label="`Remove ${label}`" @click="$emit('remove')">&times;</button>
  </span>
</template>

<script lang="ts">
import { defineComponent } from 'vue';

export default defineComponent({
  props: {
    label: { type: String, required: true }
  },
  emits: ['remove']
});
</script>

<style scoped>
.filter-chip {
  display: inline-flex;
  align-items: center;
  max-width: 100%;
  border: 1px solid var(--bs-border-color);
  background-color: var(--bs-secondary-bg);
  color: var(--bs-body-color);
  font-weight: normal;
  white-space: normal;
  text-align: left;
}

.filter-chip-remove {
  margin-left: 0.5em;
  padding: 0;
  border: none;
  background: none;
  color: inherit;
  font: inherit;
  line-height: 1;
}
</style>
