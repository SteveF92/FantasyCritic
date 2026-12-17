<template>
  <div>
    <slot></slot>
  </div>
</template>

<script lang="ts">
import { defineComponent, watch } from 'vue';

import { useValidationForm } from '@/validation';

// Gives the fields inside it a validation form of their own, apart from the rest of the page, as one step of a form in
// steps needs. Its validity is a v-model, and validate() shows every field's error at once.
export default defineComponent({
  emits: {
    'update:valid': (_valid: boolean) => true
  },
  setup(_props, { emit, expose }) {
    const { meta, validate } = useValidationForm();
    watch(
      () => meta.value.valid,
      (valid) => emit('update:valid', valid),
      { immediate: true }
    );

    expose({ validate });
    return {};
  }
});
</script>
