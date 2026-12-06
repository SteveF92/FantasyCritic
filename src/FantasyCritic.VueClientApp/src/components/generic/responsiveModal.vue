<template>
  <b-modal :id="id" v-model="open" :title="title" fullscreen="md">
    <template #header="{ id: modalID, close }">
      <button v-if="isFullScreen" type="button" class="back-button" aria-label="Close" @click="close()">
        <font-awesome-icon icon="arrow-left" />
      </button>
      <h5 :id="`${modalID}-label`" class="modal-title">{{ title }}</h5>
      <b-close-button v-if="!isFullScreen" @click="close()"></b-close-button>
    </template>

    <slot></slot>
  </b-modal>
</template>

<script lang="ts">
import { defineComponent, ref } from 'vue';

import { useCloseOnBack } from '@/composables/useCloseOnBack';
import { useMediaQuery } from '@/composables/useMediaQuery';

// A modal that's a box on a large window and, on a phone, fills the screen like a page one deeper: a back arrow in place
// of the X, and Back closes it. BModal's other props and events (size, no-footer, show) pass through to it.
export default defineComponent({
  setup() {
    const open = ref(false);
    // Where fullscreen="md" applies.
    const isFullScreen = useMediaQuery('(max-width: 767.98px)');
    useCloseOnBack(open, isFullScreen);
    return { open, isFullScreen };
  },
  props: {
    id: { type: String, required: true },
    title: { type: String, required: true }
  }
});
</script>

<style scoped>
/* As large a target as the X: the header's padding on each side, taken back by the margin. */
.back-button {
  padding: 1rem;
  margin: -1rem 0 -1rem -1rem;
  border: 0;
  background: none;
  font-size: 1.25rem;
  line-height: 1;
}
</style>
