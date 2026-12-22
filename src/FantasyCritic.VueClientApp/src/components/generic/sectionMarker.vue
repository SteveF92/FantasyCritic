<template>
  <span v-if="problem" class="section-marker problem" :class="{ 'on-primary': onPrimary }">
    <font-awesome-icon icon="exclamation-triangle" aria-hidden="true" />
    <span class="visually-hidden">{{ forOtherSections ? 'There are problems with the options selected on other pages.' : "There's a problem with the options chosen on this page." }}</span>
  </span>
  <span v-else-if="changed" class="section-marker changed" :class="{ 'on-primary': onPrimary }">
    <font-awesome-icon icon="pen" aria-hidden="true" />
    <span class="visually-hidden">{{ forOtherSections ? 'Options have been changed on other pages.' : 'The options on this page have been changed.' }}</span>
  </span>
</template>

<script lang="ts">
import { defineComponent } from 'vue';

// Marks a page's section as having a problem or, without one, unsaved changes.
export default defineComponent({
  props: {
    changed: { type: Boolean, default: false },
    problem: { type: Boolean, default: false },
    // Beside the current section's name but about the others, as on sectionDropdown's closed button.
    forOtherSections: { type: Boolean, default: false },
    // On the brand orange, where its own colours can't be seen.
    onPrimary: { type: Boolean, default: false }
  }
});
</script>

<style scoped>
.section-marker svg {
  margin-right: 0;
}

.problem:not(.on-primary) {
  color: var(--bs-warning);
}

.changed:not(.on-primary) {
  color: var(--bs-primary);
}
</style>
