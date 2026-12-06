<template>
  <sidebarActionButton :action="action" layout="rail" :show-text="!railOnly" />
</template>

<script lang="ts">
import { defineComponent, type PropType } from 'vue';

import type { SidebarAction } from '@/types/sidebarAction';
import { useSidebarRailOnly } from '@/utilities/sidebarRailOnly';
import SidebarActionButton from '@/components/generic/sidebarActionButton.vue';

// One action in a sidebar's markup: with its text in the open sidebar and the phone's sheet, its icon alone in the rail.
export default defineComponent({
  components: {
    SidebarActionButton
  },
  props: {
    action: { type: Object as PropType<SidebarAction>, required: true }
  },
  setup() {
    return { railOnly: useSidebarRailOnly() };
  }
});
</script>
