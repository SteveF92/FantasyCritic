<template>
  <b-modal :id="id" v-model="open" :title="title" fullscreen="md" :header-class="{ 'py-2': isFullScreen }">
    <template #header="{ id: modalID, close }">
      <button v-if="isFullScreen" type="button" class="back-button" :aria-label="onBack ? 'Go Back' : 'Close'" @click="onBack ? onBack() : close()">
        <font-awesome-icon icon="arrow-left" />
      </button>
      <h5 :id="`${modalID}-label`" class="modal-title">{{ title }}</h5>
      <b-close-button v-if="!isFullScreen" @click="close()"></b-close-button>
    </template>

    <slot :is-full-screen="isFullScreen"></slot>
  </b-modal>
</template>

<script lang="ts">
import { defineComponent, ref, type PropType } from 'vue';

import { useMediaQuery } from '@/composables/useMediaQuery';
import { useModalBack, type ModalBackHandler } from '@/composables/useModalBack';

// A modal that's a box on a large window and, on a phone, fills the screen like a page one deeper: a back arrow in place
// of the X, and Back does what the arrow does. BModal's other props and events (size, no-footer, show) pass through to it.
export default defineComponent({
  setup(props) {
    const open = ref(false);
    // Where fullscreen="md" applies.
    const isFullScreen = useMediaQuery('(max-width: 767.98px)');
    useModalBack(open, isFullScreen, () => props.onBack);
    return { open, isFullScreen };
  },
  props: {
    id: { type: String, required: true },
    title: { type: String, required: true },
    // For a modal that's more than one level deep: takes it back a level. Null closes the modal.
    onBack: { type: Function as PropType<ModalBackHandler | null>, default: null }
  }
});
</script>

<style scoped>
/* The full height of the header, whose padding the margin takes back, and as wide as it's tall. */
.back-button {
  align-self: stretch;
  min-width: 46px;
  margin: -0.5rem 0.25rem -0.5rem -0.75rem;
  border: 0;
  background: none;
  font-size: 1.25rem;
  line-height: 1;
}
</style>
