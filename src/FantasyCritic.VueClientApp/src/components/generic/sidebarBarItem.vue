<template>
  <sidebarActionButton
    :action="action"
    layout="bar"
    :show-text="true"
    :popover-open="mouseIsOver"
    @pointerenter="onPointerEnter"
    @pointerleave="mouseIsOver = false"
    @pointerdown="mouseIsOver = false" />
</template>

<script lang="ts">
import { defineComponent, type PropType } from 'vue';

import type { SidebarAction } from '@/types/sidebarAction';
import SidebarActionButton from '@/components/generic/sidebarActionButton.vue';

// One action in the markup of a sidebarLayout's phone bar: its icon over its text. Its popover is only for a mouse over it:
// one that a tap or the focus opened would stay, over the modal the action opens. It closes as the mouse is
// pressed, not on the click: v-b-modal adds its click listener again on every render, so a render then would lose the click.
export default defineComponent({
  components: {
    SidebarActionButton
  },
  props: {
    action: { type: Object as PropType<SidebarAction>, required: true }
  },
  data() {
    return {
      mouseIsOver: false
    };
  },
  methods: {
    onPointerEnter(event: PointerEvent): void {
      this.mouseIsOver = event.pointerType === 'mouse';
    }
  }
});
</script>
