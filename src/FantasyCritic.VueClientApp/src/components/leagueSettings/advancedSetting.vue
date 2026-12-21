<template>
  <div v-if="row" class="setting-row" :class="{ changed }">
    <button type="button" class="setting-row-header" :aria-expanded="open" :aria-controls="bodyId" @click="open = !open">
      <span class="setting-row-name">{{ label }}</span>
      <span class="setting-row-value">
        {{ value }}
        <span v-if="legacy" class="legacy-marker">
          <font-awesome-icon icon="triangle-exclamation" aria-hidden="true" />
          <span class="visually-hidden">Legacy Setting</span>
        </span>
      </span>
      <font-awesome-icon :icon="open ? 'chevron-up' : 'chevron-down'" class="setting-row-chevron" />
    </button>
    <BCollapse :id="bodyId" v-model="open">
      <div class="setting-row-body">
        <label v-if="fieldId" :for="fieldId" class="visually-hidden">{{ label }}</label>
        <slot></slot>
      </div>
    </BCollapse>
  </div>
  <div v-else class="setting-field">
    <label v-if="fieldId" :for="fieldId" class="form-label">
      {{ label }}
      <span v-if="legacy" class="legacy-marker">
        <font-awesome-icon icon="triangle-exclamation" aria-hidden="true" />
        <span class="visually-hidden">Legacy Setting</span>
      </span>
    </label>
    <slot></slot>
  </div>
</template>

<script lang="ts">
import { defineComponent, useId } from 'vue';
import { BCollapse } from 'bootstrap-vue-next';

export default defineComponent({
  components: {
    BCollapse
  },
  props: {
    label: { type: String, required: true },
    fieldId: { type: String, default: undefined },
    row: { type: Boolean },
    value: { type: String, default: '' },
    changed: { type: Boolean },
    // Set to an option that's still allowed but no longer recommended.
    legacy: { type: Boolean }
  },
  setup() {
    return { bodyId: `advanced-setting-${useId()}` };
  },
  // A row set to a legacy option starts open, and opens when it becomes one, so its warning is seen.
  data() {
    return {
      open: this.legacy
    };
  },
  watch: {
    legacy(legacy: boolean): void {
      if (legacy) {
        this.open = true;
      }
    }
  }
});
</script>

<style scoped>
label {
  font-size: 18px;
}

.setting-field:not(:last-child) {
  margin-bottom: 1rem;
}

.setting-row {
  border-top: 1px solid var(--bs-border-color);
}

.setting-row:last-child {
  border-bottom: 1px solid var(--bs-border-color);
}

.setting-row-header {
  display: flex;
  flex-wrap: wrap;
  gap: 0.125rem 0.75rem;
  align-items: center;
  width: 100%;
  padding: 0.75rem 0.5rem;
  border: 0;
  border-radius: 5px;
  background: none;
  color: inherit;
  text-align: left;
}

.setting-row-header:hover {
  background-color: rgba(255, 255, 255, 0.05);
}

.setting-row-name {
  flex: 1 1 15rem;
  font-weight: 500;
}

.setting-row-value {
  flex: 1 1 12rem;
}

.changed .setting-row-value {
  color: var(--bs-primary);
  font-weight: 500;
}

.legacy-marker {
  margin-left: 0.25rem;
}

.setting-row-body {
  padding: 0.25rem 0.5rem 1rem;
}

.setting-row-body > :slotted(:last-child) {
  margin-bottom: 0;
}
</style>
