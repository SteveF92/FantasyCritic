<template>
  <div class="save-bar">
    <slot></slot>
  </div>
</template>

<script lang="ts">
import { defineComponent } from 'vue';

// Room under a field for its error, of up to two lines.
const roomForError = 56;

export default defineComponent({
  setup() {
    const watchers: { resize: ResizeObserver | null } = { resize: null };
    return { watchers };
  },
  mounted() {
    // Fires as the bar appears too.
    this.watchers.resize = new ResizeObserver(this.uncoverField);
    this.watchers.resize.observe(this.$el as HTMLElement);
  },
  beforeUnmount() {
    this.watchers.resize?.disconnect();
  },
  methods: {
    // The bar appears and grows while someone is editing, so it can cover the field they're in.
    uncoverField() {
      const bar = this.$el as HTMLElement;
      const field = document.activeElement;
      if (!field?.matches('input, select, textarea') || !bar.parentElement?.contains(field) || bar.contains(field)) {
        return;
      }

      const { top, bottom } = field.getBoundingClientRect();
      const covered = bottom + roomForError - bar.getBoundingClientRect().top;
      if (covered > 0 && top < window.innerHeight) {
        window.scrollBy(0, covered);
      }
    }
  }
});
</script>

<style scoped>
/* A form's save button and errors, at the bottom of the window however long the form is. */
.save-bar {
  position: sticky;
  bottom: 0;
  z-index: 10;
  padding: 1rem 0;
  background-color: rgb(var(--bs-dark-rgb));
}
</style>
