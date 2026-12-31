<template>
  <div v-show="!copying || copying === 'All' || isCopied" class="option-group" :class="{ copied: isCopied }">
    <div class="option-group-top">
      <button type="button" class="option-group-header" :aria-expanded="isOpen" :aria-controls="bodyID" :disabled="!!copying" @click="$emit('toggle')">
        <span class="option-group-text">
          <span :id="`${bodyID}-label`" class="option-group-label">{{ label }}</span>
          <span v-if="$slots.value" class="option-group-value"><slot name="value"></slot></span>
        </span>
        <span v-if="problem">
          <font-awesome-icon icon="exclamation-triangle" size="lg" />
          <span class="visually-hidden">{{ problem }}</span>
        </span>
        <font-awesome-icon v-if="!copying" :icon="open ? 'chevron-up' : 'chevron-down'" />
      </button>
      <b-button
        v-if="copying !== 'All'"
        :id="`${bodyID}-copy`"
        class="copy-button"
        size="sm"
        :variant="isCopied ? 'primary' : 'secondary'"
        :aria-labelledby="`${bodyID}-copy ${bodyID}-label`"
        @click="$emit('toggleCopying')">
        <template v-if="isCopied">Stop Copying</template>
        <template v-else>Copy to...</template>
      </b-button>
    </div>
    <BCollapse :id="bodyID" :model-value="isOpen">
      <div class="option-group-body">
        <slot></slot>
      </div>
    </BCollapse>
  </div>
</template>

<script lang="ts">
import { defineComponent, useId, type PropType } from 'vue';
import { BCollapse } from 'bootstrap-vue-next';

import type { CopiedOptions, SlotOptionGroupName } from '@/types/vueTypes';

// A button that opens one kind of slot option. Closed, it still shows what is set, and whether that has a problem.
export default defineComponent({
  setup() {
    return { bodyID: `slot-option-group-${useId()}` };
  },
  components: {
    BCollapse
  },
  props: {
    name: { type: String as PropType<SlotOptionGroupName>, required: true },
    label: { type: String, required: true },
    open: { type: Boolean },
    // What is being copied to the slots that are clicked. Until that stops, no group opens and the ones not being copied are hidden.
    copying: { type: String as PropType<CopiedOptions>, default: undefined },
    problem: { type: String, default: undefined }
  },
  emits: ['toggle', 'toggleCopying'],
  computed: {
    isCopied(): boolean {
      return this.copying === this.name;
    },
    isOpen(): boolean {
      return this.open && !this.copying;
    }
  }
});
</script>

<style scoped>
.option-group {
  border: 1px solid var(--bs-border-color);
}

.option-group + .option-group {
  border-top: 0;
}

.option-group.copied {
  border-top: 1px solid var(--bs-border-color);
}

.option-group-top {
  display: flex;
  align-items: center;
}

.copy-button {
  flex-shrink: 0;
  margin-right: 0.75rem;
}

.option-group-header {
  display: flex;
  align-items: center;
  gap: 0.75rem;
  flex: 1;
  min-width: 0;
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
