<template>
  <span v-if="problem" class="section-marker problem" :class="{ 'on-primary': onPrimary }">
    <font-awesome-icon icon="exclamation-triangle" aria-hidden="true" />
    <span class="visually-hidden">{{ forOtherSections ? 'another section has a problem' : 'has a problem' }}</span>
  </span>
  <span v-else-if="changed" class="section-marker changed" :class="{ 'on-primary': onPrimary }">
    <font-awesome-icon icon="pen" aria-hidden="true" />
    <span class="visually-hidden">{{ forOtherSections ? 'another section has unsaved changes' : 'has unsaved changes' }}</span>
  </span>
</template>

<script lang="ts">
import { defineComponent } from 'vue';

// Marks a page's section as having a problem or, without one, unsaved changes. A screen reader reads the hidden text right
// after the section's name: "Draft has a problem".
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
