<template>
  <!-- A window with a panel down its left side, filled while the sidebar is open. Font Awesome's sidebar icon is Pro only. -->
  <svg class="sidebar-icon" viewBox="0 0 16 16" aria-hidden="true" focusable="false">
    <rect x="1" y="2" width="14" height="12" rx="2" fill="none" stroke="currentColor" stroke-width="1.5" />
    <path v-if="open" d="M3 2h3v12H3a2 2 0 0 1-2-2V4a2 2 0 0 1 2-2z" fill="currentColor" />
    <path v-else d="M6 2.75v10.5" stroke="currentColor" stroke-width="1.5" />
  </svg>
</template>

<script lang="ts">
import { defineComponent } from 'vue';

export default defineComponent({
  props: {
    open: { type: Boolean, required: true }
  }
});
</script>

<style scoped>
/* Sized and aligned like a Font Awesome icon, without the site's margin after every svg. */
.sidebar-icon {
  width: 1em;
  height: 1em;
  margin-right: 0;
  vertical-align: -0.125em;
  overflow: visible;
}
</style>
