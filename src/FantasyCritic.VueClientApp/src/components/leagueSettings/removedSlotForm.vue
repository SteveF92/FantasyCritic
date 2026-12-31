<template>
  <div>
    <div class="form-heading">
      <h3>{{ title }}</h3>
      <span class="badge text-bg-danger">Removed</span>
    </div>
    <b-alert variant="warning" :model-value="true">
      You've chosen to remove a real, pre-existing slot from your league. If any publishers currently have a game in this slot, that game will be moved to another slot, where it may or may not be
      eligible. If deleting this slot would leave any games with no place to fit, this change will be rejected by the server.
    </b-alert>
    <b-button ref="restore" variant="secondary" size="sm" :disabled="!canRestore" @click="$emit('restore')">Restore Slot</b-button>
  </div>
</template>

<script lang="ts">
import { defineComponent, type ComponentPublicInstance } from 'vue';

// In place of a slot's form while the slot is due to be removed by the next save.
export default defineComponent({
  props: {
    title: { type: String, required: true },
    canRestore: { type: Boolean }
  },
  emits: {
    restore: () => true
  },
  methods: {
    focusRestoreButton(): void {
      (this.$refs.restore as ComponentPublicInstance).$el.focus({ preventScroll: true });
    }
  }
});
</script>

<style scoped>
.form-heading {
  display: flex;
  align-items: center;
  gap: 0.5rem;
  margin-bottom: 0.5rem;
}

.form-heading h3 {
  flex: 1;
  margin-bottom: 0;
}
</style>
