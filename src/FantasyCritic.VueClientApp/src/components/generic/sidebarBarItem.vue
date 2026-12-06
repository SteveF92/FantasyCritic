<template>
  <sidebarActionButton :action="action" layout="bar" :show-text="true" />
</template>

<script lang="ts">
import { defineComponent, type PropType } from 'vue';

import type { SidebarAction } from '@/types/sidebarAction';
import SidebarActionButton from '@/components/generic/sidebarActionButton.vue';

// One action in the markup of a sidebarLayout's phone bar: its icon over its text.
export default defineComponent({
  components: {
    SidebarActionButton
  },
  props: {
    action: { type: Object as PropType<SidebarAction>, required: true }
  }
});
</script>
