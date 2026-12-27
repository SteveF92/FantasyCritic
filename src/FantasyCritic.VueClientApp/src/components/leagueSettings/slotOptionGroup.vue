<template>
  <div class="option-group">
    <button type="button" class="option-group-header" :aria-expanded="open" :aria-controls="bodyID" @click="$emit('toggle')">
      <span class="option-group-text">
        <span class="option-group-label">{{ label }}</span>
        <span v-if="$slots.value" class="option-group-value"><slot name="value"></slot></span>
      </span>
      <span v-if="problem">
        <font-awesome-icon icon="exclamation-triangle" size="lg" />
        <span class="visually-hidden">{{ problem }}</span>
      </span>
      <font-awesome-icon :icon="open ? 'chevron-up' : 'chevron-down'" />
    </button>
    <BCollapse :id="bodyID" :model-value="open">
      <div class="option-group-body">
        <slot></slot>
      </div>
    </BCollapse>
  </div>
</template>

<script lang="ts">
import { defineComponent, useId } from 'vue';
import { BCollapse } from 'bootstrap-vue-next';

// A button that opens one kind of slot option. Closed, it still shows what is set, and whether that has a problem.
export default defineComponent({
  setup() {
    return { bodyID: `slot-option-group-${useId()}` };
  },
  components: {
    BCollapse
  },
  props: {
    label: { type: String, required: true },
    open: { type: Boolean },
    problem: { type: String, default: undefined }
  },
  emits: ['toggle']
});
</script>

<style scoped>
.option-group {
  border: 1px solid var(--bs-border-color);
}

.option-group + .option-group {
  border-top: 0;
}

.option-group-header {
  display: flex;
  align-items: center;
  gap: 0.75rem;
  width: 100%;
  padding: 0.75rem;
  border: 0;
  background: none;
  color: inherit;
  text-align: left;
}

.option-group-header:hover {
  background-color: rgba(255, 255, 255, 0.05);
}

.option-group-text {
  flex: 1;
  min-width: 0;
}

.option-group-label {
  display: block;
  font-weight: 500;
}

.option-group-value {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 0.25rem 0.5rem;
  margin-top: 0.25rem;
}

.option-group-body {
  padding: 0.25rem 0.75rem 1rem;
}

.option-group-body > :slotted(:last-child) {
  margin-bottom: 0;
}
</style>
