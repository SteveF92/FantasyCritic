<template>
  <span class="sidebar-action-icon" aria-hidden="true">
    <template v-if="'emoji' in icon">{{ icon.emoji }}</template>
    <font-awesome-layers v-else-if="'fontAwesomeLayers' in icon" fixed-width>
      <font-awesome-icon v-for="(layer, index) in icon.fontAwesomeLayers" :key="index" :icon="layer.icon" :transform="layer.transform" :mask="layer.mask" />
    </font-awesome-layers>
    <span v-else-if="'image' in icon" class="sidebar-action-image" :style="{ maskImage: `url(${icon.image})` }"></span>
    <font-awesome-icon v-else :icon="icon.fontAwesome" fixed-width />
  </span>
</template>

<script lang="ts">
import { defineComponent, type PropType } from 'vue';

import type { SidebarAction } from '@/types/sidebarAction';

export default defineComponent({
  props: {
    icon: { type: Object as PropType<SidebarAction['icon']>, required: true }
  }
});
</script>

<style scoped>
.sidebar-action-icon {
  display: inline-flex;
  flex: 0 0 auto;
  justify-content: center;
  align-items: center;
  width: 1.5rem;
  font-size: 1.125rem;
  line-height: 1;
}

/* As wide and tall as a fixed-width Font Awesome icon, filled with the text colour in the image's shape. */
.sidebar-action-image {
  display: inline-block;
  width: 1.25em;
  height: 1em;
  background-color: currentColor;
  mask-position: center;
  mask-repeat: no-repeat;
  mask-size: contain;
}

/* The site's margin after every svg would push the icon off centre. A layer's own svgs are placed by Font Awesome. */
.sidebar-action-icon > :deep(svg) {
  margin-right: 0;
}
</style>
