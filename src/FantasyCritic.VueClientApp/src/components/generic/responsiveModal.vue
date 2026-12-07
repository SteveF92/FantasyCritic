<template>
  <b-modal
    :id="id"
    v-model="open"
    :title="title"
    fullscreen="md"
    :header-class="{ 'py-2': isFullScreen }"
    :modal-class="{ 'modal-slide': isFullScreen }"
    :no-animation="browserAnimated"
    @hidden="browserAnimated = false">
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

import { slideTransition, type SlideDirection } from '@/utilities/slideTransition';
import { useMediaQuery } from '@/composables/useMediaQuery';
import { useModalBack, type ModalBackHandler } from '@/composables/useModalBack';

// A modal that's a box on a large window and, on a phone, fills the screen like a page one deeper: a back arrow in place
// of the X, and Back does what the arrow does. BModal's other props and events (size, no-footer, show) pass through to it.
export default defineComponent({
  setup(props) {
    const open = ref(false);
    // Where fullscreen="md" applies.
    const isFullScreen = useMediaQuery('(max-width: 767.98px)');
    const browserAnimated = useModalBack(open, isFullScreen, () => props.onBack);
    // How far down each level the modal has gone forward from was, the deepest last. Not reactive: nothing renders from it.
    const scrollPositions: number[] = [];
    return { open, isFullScreen, browserAnimated, scrollPositions };
  },
  props: {
    id: { type: String, required: true },
    title: { type: String, required: true },
    // For a modal that's more than one level deep: takes it back a level. Null closes the modal.
    onBack: { type: Function as PropType<ModalBackHandler | null>, default: null }
  },
  watch: {
    open(): void {
      this.scrollPositions.length = 0;
    }
  },
  methods: {
    show(): void {
      this.open = true;
    },
    hide(): void {
      this.open = false;
    },
    // For a modal to call with whatever takes it a level deeper, or back. Full screen, its contents slide, a deeper level
    // starts at its top, and going back returns to where the level was scrolled. Resolves once the contents have changed.
    async slideForward(change: () => void): Promise<void> {
      await this.slide('forward', change, (body) => {
        this.scrollPositions.push(body.scrollTop);
        return 0;
      });
    },
    async slideBack(change: () => void): Promise<void> {
      await this.slide('back', change, () => this.scrollPositions.pop() ?? 0);
    },
    async slide(direction: SlideDirection, change: () => void, getNewScroll: (body: HTMLElement) => number): Promise<void> {
      const body = document.getElementById(`${this.id}-body`);
      if (!this.isFullScreen || !body) {
        change();
        await this.$nextTick();
        return;
      }

      const update = async (): Promise<void> => {
        const newScroll = getNewScroll(body);
        change();
        await this.$nextTick();
        body.scrollTop = newScroll;
      };
      await (this.browserAnimated ? update() : slideTransition(body, direction, update));
    }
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
