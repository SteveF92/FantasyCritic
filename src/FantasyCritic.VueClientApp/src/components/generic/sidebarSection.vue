<template>
  <div class="sidebar-section" :class="{ 'sidebar-section-rail': railOnly }">
    <slot></slot>
  </div>
</template>

<script lang="ts">
import { defineComponent } from 'vue';

import { useSidebarRailOnly } from '@/utilities/sidebarRailOnly';

// A run of a sidebar's items. Sections are siblings: a line divides each one with anything in it from the one before.
export default defineComponent({
  setup() {
    return { railOnly: useSidebarRailOnly() };
  }
});
</script>

<style scoped>
/* Each item spans the sidebar; in the rail, each is its icon's 2.5rem, where the collapsed toggle's icon is. */
.sidebar-section {
  display: flex;
  flex-direction: column;
  align-items: stretch;
  gap: 0.25rem;
}

.sidebar-section-rail {
  align-items: flex-start;
}

/* Everything in it hidden (v-if leaves only comments), it takes no room and draws no line. */
.sidebar-section:empty {
  display: none;
}

.sidebar-section:not(:empty) ~ .sidebar-section:not(:empty) {
  margin-top: 0.25rem;
}

/* Across the sidebar, or the rail's 2.5rem. */
.sidebar-section:not(:empty) ~ .sidebar-section:not(:empty)::before {
  content: '';
  align-self: stretch;
  height: 1px;
  margin-bottom: 0.25rem;
  background-color: currentColor;
  opacity: 0.25;
}

.sidebar-section-rail:not(:empty) ~ .sidebar-section-rail:not(:empty)::before {
  align-self: flex-start;
  width: 2.5rem;
}
</style>
