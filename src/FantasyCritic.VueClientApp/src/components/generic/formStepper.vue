<template>
  <div ref="stepper" class="form-stepper">
    <ol class="stepper-header">
      <li v-for="(step, index) in steps" :key="step.key" class="stepper-item" :class="`stepper-item-${states[index]}`">
        <button type="button" class="stepper-button" :disabled="!isCurrent(step) && !reachable[index]" :aria-current="isCurrent(step) ? 'step' : undefined" @click="open(step)">
          <span class="stepper-marker" aria-hidden="true">
            <font-awesome-icon v-if="states[index] === 'done'" icon="check" />
            <font-awesome-icon v-else-if="states[index] === 'problem'" icon="exclamation-triangle" />
            <template v-else>{{ index + 1 }}</template>
          </span>
          <span class="stepper-title">{{ step.title }}</span>
          <span v-if="states[index] === 'done'" class="visually-hidden">Done</span>
          <span v-else-if="states[index] === 'problem'" class="visually-hidden">Issue with this step</span>
        </button>
      </li>
    </ol>
    <p class="stepper-current-title" aria-hidden="true">{{ currentStep?.title }}</p>

    <div v-for="step in steps" v-show="isCurrent(step)" :key="step.key" :ref="(element) => setBody(step.key, element)" class="stepper-body" tabindex="-1">
      <slot :name="step.key"></slot>
    </div>

    <div class="button-row stepper-navigation">
      <b-button v-if="previousKey" variant="secondary" @click="$emit('update:modelValue', previousKey)">Previous Step</b-button>
      <b-button v-if="nextKey" variant="primary" :disabled="nextDisabled" @click="$emit('next')">Next Step</b-button>
      <slot v-else name="last-step-actions"></slot>
    </div>
  </div>
</template>

<script lang="ts">
import { defineComponent, nextTick, type ComponentPublicInstance, type PropType } from 'vue';

import { nextStepKey, previousStepKey, stepIsReachable, stepState, type StepperStep, type StepState } from '@/utilities/stepper';

// The steps of one form. The page owns the current step and the visited steps, and decides what every move does, since
// moving on can mean more than changing steps: Next emits next, and Back and the header emit the step they ask for.
// Every step's body stays mounted, so hidden steps keep their fields and validation state.
export default defineComponent({
  props: {
    steps: { type: Array as PropType<StepperStep[]>, required: true },
    modelValue: { type: String, required: true },
    visited: { type: Array as PropType<string[]>, required: true },
    // For a step that waits on something before Next can even be tried.
    nextDisabled: { type: Boolean }
  },
  emits: {
    'update:modelValue': (_key: string) => true,
    'update:visited': (_keys: string[]) => true,
    next: () => true
  },
  setup() {
    return { bodies: new Map<string, HTMLElement>() };
  },
  computed: {
    visitedKeys(): ReadonlySet<string> {
      return new Set(this.visited);
    },
    currentStep(): StepperStep | undefined {
      return this.steps.find((step) => this.isCurrent(step));
    },
    states(): StepState[] {
      return this.steps.map((step) => stepState(step, this.modelValue, this.visitedKeys.has(step.key)));
    },
    reachable(): boolean[] {
      return this.steps.map((_step, index) => stepIsReachable(this.steps, index, this.visitedKeys));
    },
    previousKey(): string | null {
      return previousStepKey(this.steps, this.modelValue);
    },
    nextKey(): string | null {
      return nextStepKey(this.steps, this.modelValue);
    }
  },
  watch: {
    modelValue: {
      async handler(key: string, previousKey: string | undefined) {
        if (!this.visitedKeys.has(key)) {
          this.$emit('update:visited', [...this.visited, key]);
        }
        if (previousKey !== undefined) {
          await nextTick();
          this.showTop(key);
        }
      },
      immediate: true
    }
  },
  methods: {
    isCurrent(step: StepperStep): boolean {
      return step.key === this.modelValue;
    },
    open(step: StepperStep): void {
      if (!this.isCurrent(step)) {
        this.$emit('update:modelValue', step.key);
      }
    },
    setBody(key: string, element: Element | ComponentPublicInstance | null): void {
      if (element instanceof HTMLElement) {
        this.bodies.set(key, element);
      } else {
        this.bodies.delete(key);
      }
    },
    showTop(key: string): void {
      const stepper = this.$refs.stepper as HTMLElement | undefined;
      if (stepper && stepper.getBoundingClientRect().top < 0) {
        stepper.scrollIntoView({ block: 'start' });
      }
      this.bodies.get(key)?.focus({ preventScroll: true });
    }
  }
});
</script>

<style scoped>
.form-stepper {
  scroll-margin-top: 1rem;
}

.stepper-header {
  display: flex;
  margin: 0 0 1rem;
  padding: 0;
  list-style: none;
}

.stepper-item {
  position: relative;
  flex: 1 1 0;
  min-width: 0;
}

/* The line from one step to the next, between their markers. */
.stepper-item:not(:last-child)::after {
  content: '';
  position: absolute;
  top: calc(0.25rem + 0.875rem);
  left: calc(50% + 1.25rem);
  right: calc(-50% + 1.25rem);
  height: 2px;
  background-color: var(--bs-border-color);
}

.stepper-item-done:not(:last-child)::after {
  background-color: var(--bs-primary);
}

.stepper-button {
  display: flex;
  flex-direction: column;
  align-items: center;
  gap: 0.25rem;
  width: 100%;
  padding: 0.25rem;
  border: 0;
  border-radius: var(--bs-border-radius);
  background: none;
  color: inherit;
  font: inherit;
}

.stepper-button:focus-visible {
  outline: 2px solid var(--bs-primary);
  outline-offset: 2px;
}

.stepper-marker {
  display: flex;
  align-items: center;
  justify-content: center;
  width: 1.75rem;
  height: 1.75rem;
  border: 2px solid var(--bs-border-color);
  border-radius: 50%;
  font-size: 0.875rem;
  font-weight: bold;
}

.stepper-marker svg {
  margin-right: 0;
}

.stepper-title {
  font-size: 0.875rem;
  text-align: center;
}

.stepper-item-current .stepper-marker {
  border-color: var(--bs-primary);
  background-color: var(--bs-primary);
  color: var(--bs-dark);
}

.stepper-item-current .stepper-title {
  font-weight: bold;
}

.stepper-item-done .stepper-marker {
  border-color: var(--bs-primary);
  color: var(--bs-primary);
}

.stepper-item-problem .stepper-marker {
  border-color: var(--bs-warning);
  color: var(--bs-warning);
}

.stepper-item-disabled {
  opacity: 0.35;
}

.stepper-current-title {
  display: none;
}

.stepper-body:focus {
  outline: none;
}

.stepper-navigation {
  justify-content: flex-end;
  margin-top: 1rem;
}

/* On phones only the markers fit across, so the current step's title shows below them. */
@media (max-width: 767.98px) {
  .stepper-header {
    margin-bottom: 0.25rem;
  }

  .stepper-title {
    position: absolute;
    width: 1px;
    height: 1px;
    overflow: hidden;
    clip-path: inset(50%);
    white-space: nowrap;
  }

  .stepper-current-title {
    display: block;
    margin-bottom: 1rem;
    font-weight: bold;
    text-align: center;
  }
}
</style>
