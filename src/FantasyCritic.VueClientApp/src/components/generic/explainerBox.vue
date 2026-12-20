<template>
  <div class="explainer-box">
    <font-awesome-icon icon="info-circle" class="explainer-icon" />
    <div class="explainer-text">
      <slot></slot>
    </div>
  </div>
</template>

<script lang="ts">
import { defineComponent } from 'vue';

export default defineComponent({});
</script>

<style scoped>
.explainer-box {
  display: flex;
  gap: 0.75rem;
  margin-bottom: 1rem;
  padding: 1rem;
  border-radius: 5px;
  background-color: rgba(0, 0, 0, 0.35);
}

.explainer-icon {
  flex-shrink: 0;
  margin: 0.125rem 0 0;
  font-size: 1.25rem;
  color: var(--bs-primary);
}

.explainer-text > :slotted(:last-child) {
  margin-bottom: 0;
}
</style>
