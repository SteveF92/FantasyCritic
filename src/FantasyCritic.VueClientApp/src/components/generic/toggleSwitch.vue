<template>
  <span class="toggle-switch" :class="{ disabled }">
    <input :id="id" type="checkbox" role="switch" class="toggle-switch-input" :checked="modelValue" :disabled="disabled" :aria-describedby="stateID" @change.stop="toggle" />
    <span class="toggle-switch-core" :style="coreStyle">
      <span class="toggle-switch-button" :style="buttonStyle"></span>
    </span>
    <span :id="stateID" class="toggle-switch-label" :class="modelValue ? 'checked' : 'unchecked'" :style="labelStyle" aria-hidden="true">
      {{ modelValue ? labels.checked : labels.unchecked }}
    </span>
  </span>
</template>

<script lang="ts">
import { defineComponent, useId, type PropType } from 'vue';

const buttonMargin = 3;

interface ToggleLabels {
  checked: string;
  unchecked: string;
}

export default defineComponent({
  props: {
    modelValue: { type: Boolean, required: true },
    labels: { type: Object as PropType<ToggleLabels>, required: true },
    id: { type: String, default: undefined },
    width: { type: Number, default: 60 },
    height: { type: Number, default: 28 },
    disabled: { type: Boolean, default: false }
  },
  emits: {
    'update:modelValue': (_value: boolean) => true,
    change: (_value: boolean) => true
  },
  setup() {
    return { stateID: `toggle-state-${useId()}` };
  },
  computed: {
    coreStyle() {
      return {
        width: `${this.width}px`,
        height: `${this.height}px`,
        borderRadius: `${Math.round(this.height / 2)}px`
      };
    },
    buttonStyle() {
      const size = this.height - buttonMargin * 2;
      const left = this.modelValue ? this.width - this.height + buttonMargin : buttonMargin;
      return {
        width: `${size}px`,
        height: `${size}px`,
        transform: `translate3d(${left}px, ${buttonMargin}px, 0)`
      };
    },
    labelStyle() {
      return {
        lineHeight: `${this.height}px`
      };
    }
  },
  methods: {
    toggle() {
      const toggled = !this.modelValue;
      this.$emit('update:modelValue', toggled);
      this.$emit('change', toggled);
    }
  }
});
</script>

<style scoped>
.toggle-switch {
  display: inline-block;
  position: relative;
  vertical-align: middle;
  user-select: none;
}

/* The margin it had as a form-label, low enough that a caller's own margin still wins. */
:where(.toggle-switch) {
  margin-bottom: 0.5rem;
}

.toggle-switch.disabled {
  opacity: 0.6;
}

/* Over the whole switch, so a click anywhere on it reaches the checkbox. */
.toggle-switch-input {
  position: absolute;
  inset: 0;
  width: 100%;
  height: 100%;
  margin: 0;
  opacity: 0;
  cursor: pointer;
  z-index: 3;
}

.toggle-switch-input:disabled {
  cursor: default;
}

.toggle-switch-input:focus-visible + .toggle-switch-core {
  box-shadow: var(--bs-focus-ring-x, 0) var(--bs-focus-ring-y, 0) var(--bs-focus-ring-blur, 0) var(--bs-focus-ring-width) var(--bs-focus-ring-color);
}

.toggle-switch-core {
  display: block;
  position: relative;
  box-sizing: border-box;
  margin: 0;
  background-color: #414141;
}

.toggle-switch-button {
  display: block;
  position: absolute;
  overflow: hidden;
  top: 0;
  left: 0;
  border-radius: 100%;
  background-color: white;
  transition: transform 300ms;
  z-index: 2;
}

.toggle-switch-label {
  position: absolute;
  top: 0;
  font-size: 13px;
  font-weight: 600;
  color: white;
  z-index: 1;
}

.toggle-switch-label.checked {
  left: 10px;
}

.toggle-switch-label.unchecked {
  right: 10px;
}
</style>
