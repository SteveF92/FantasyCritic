<script setup lang="ts" generic="T extends string">
import { useId } from 'vue';
import type { IconProp } from '@fortawesome/fontawesome-svg-core';

export interface OptionCard<TValue extends string> {
  value: TValue;
  title: string;
  icon: IconProp;
  mirrorIcon?: boolean;
  description?: string;
}

const { options, label, hideLabel, readonly, wide } = defineProps<{
  options: readonly OptionCard<T>[];
  label: string;
  hideLabel?: boolean;
  readonly?: boolean;
  // Across the whole width, stacked on a phone, for a few options with long titles.
  wide?: boolean;
}>();

const model = defineModel<T>({ required: true });
defineSlots<{ default?(): unknown }>();

const groupID = `option-cards-${useId()}`;
const descriptionID = (index: number) => `${groupID}-description-${index}`;
</script>

<template>
  <fieldset class="option-cards" :class="{ readonly, wide }" :disabled="readonly">
    <legend :class="hideLabel ? 'visually-hidden' : 'option-cards-legend'">{{ label }}</legend>
    <div class="option-cards-row" :style="{ '--option-count': options.length }">
      <label v-for="(option, index) in options" :key="option.value" class="option-card" :class="{ selected: option.value === model }">
        <input v-model="model" type="radio" class="visually-hidden" :name="groupID" :value="option.value" :aria-describedby="option.description ? descriptionID(index) : undefined" />
        <font-awesome-icon :icon="option.icon" :flip="option.mirrorIcon ? 'horizontal' : undefined" class="option-card-icon" />
        <span class="option-card-title">{{ option.title }}</span>
      </label>
    </div>
    <template v-for="(option, index) in options" :key="option.value">
      <p v-if="option.description" v-show="option.value === model" :id="descriptionID(index)" class="option-card-description">{{ option.description }}</p>
    </template>
    <div v-if="$slots.default" class="option-card-description">
      <slot></slot>
    </div>
  </fieldset>
</template>

<style scoped>
.option-cards {
  margin-bottom: 1rem;
}

.option-cards-legend {
  margin-bottom: 0.5rem;
  font-size: 18px;
  font-weight: bold;
}

.option-cards-row {
  display: grid;
  grid-template-columns: repeat(var(--option-count), minmax(0, 9rem));
  place-items: stretch;
  gap: 0.75rem;
}

.option-card {
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  gap: 0.5rem;
  aspect-ratio: 1;
  padding: 0.5rem;
  border: 2px solid var(--bs-border-color);
  border-radius: var(--bs-border-radius);
  text-align: center;
  cursor: pointer;
}

.wide .option-cards-row {
  grid-template-columns: repeat(var(--option-count), minmax(0, 1fr));
}

.wide .option-card {
  aspect-ratio: auto;
  padding: 1rem;
}

@media (max-width: 575.98px) {
  .wide .option-cards-row {
    grid-template-columns: minmax(0, 1fr);
  }
}

.option-card:hover {
  border-color: var(--bs-secondary-color);
}

.option-card.selected {
  border-color: var(--bs-primary);
  color: var(--bs-primary);
}

.readonly .option-card {
  border-color: transparent;
  background-color: rgba(0, 0, 0, 0.2);
  color: inherit;
  cursor: default;
}

.readonly .option-card:not(.selected) {
  opacity: 0.4;
}

.readonly .option-card.selected {
  border-color: var(--bs-border-color);
}

.option-card:has(input:focus-visible) {
  outline: 2px solid var(--bs-primary);
  outline-offset: 2px;
}

.option-card-icon {
  margin-right: 0;
  font-size: 2rem;
}

.option-card-title {
  font-weight: bold;
}

.option-card-description {
  margin: 0.5rem 0 0;
}
</style>
