<template>
  <!-- In the rail, its icon like an action's, and its items' icons below while it's open, row for row with the open
       sidebar. Clicked, the sidebar opens with the group open, in the same place. The items are the same elements in
       both, so they can slide between the two. -->
  <div class="sidebar-action-group" :class="{ 'sidebar-action-group-rail': railOnly }">
    <sidebarActionButton v-if="railOnly" :action="railAction" layout="rail" :show-text="false" />
    <button v-else type="button" class="sidebar-action-group-toggle" :aria-expanded="open" :aria-controls="contentId" @click="open = !open">
      <sidebarActionIcon :icon="icon" />
      <span class="sidebar-action-group-text">{{ text }}</span>
      <font-awesome-icon icon="chevron-down" class="sidebar-action-group-chevron" :class="{ 'sidebar-action-group-closed': !open }" aria-hidden="true" />
    </button>
    <b-collapse :id="contentId" ref="collapse" v-model="open">
      <div class="sidebar-action-group-actions">
        <slot></slot>
      </div>
    </b-collapse>
  </div>
</template>

<script lang="ts">
import { defineComponent, useId, type PropType } from 'vue';
import type { BCollapse } from 'bootstrap-vue-next';

import type { SidebarAction } from '@/types/sidebarAction';
import { useSidebarExpand, useSidebarRailOnly } from '@/utilities/sidebarRailOnly';
import SidebarActionButton from '@/components/generic/sidebarActionButton.vue';
import SidebarActionIcon from '@/components/generic/sidebarActionIcon.vue';

// A sidebar's items under a heading of their own, opened and closed together.
export default defineComponent({
  components: {
    SidebarActionButton,
    SidebarActionIcon
  },
  props: {
    icon: { type: Object as PropType<SidebarAction['icon']>, required: true },
    text: { type: String, required: true },
    startExpanded: { type: Boolean }
  },
  setup() {
    const id = useId();
    return { contentId: `${id}-group`, railKey: `${id}-rail`, railOnly: useSidebarRailOnly(), expandSidebar: useSidebarExpand() };
  },
  data() {
    return {
      open: this.startExpanded
    };
  },
  computed: {
    railAction(): SidebarAction {
      return {
        key: this.railKey,
        icon: this.icon,
        text: this.text,
        hoverText: this.text,
        action: { onClick: () => void this.openFromRail() }
      };
    }
  },
  methods: {
    // Wrapped text above it can push it down once the sidebar is open, so it's brought back into view, after it's fully
    // open.
    async openFromRail(): Promise<void> {
      this.expandSidebar();
      await (this.$refs.collapse as InstanceType<typeof BCollapse>).show();
      (this.$el as HTMLElement).scrollIntoView({ block: 'nearest' });
    }
  }
});
</script>

<style scoped>
.sidebar-action-group {
  --sidebar-group-indent: 0.75rem;
}

/* A row like an action's: its icon, its text, and a chevron at the end. */
.sidebar-action-group-toggle {
  display: flex;
  align-items: center;
  gap: 0.5rem;
  width: 100%;
  min-height: 2.25rem;
  padding: 0.25rem 0.5rem;
  font-size: 0.875rem;
  border: 0;
  border-radius: var(--bs-border-radius);
  background: none;
  color: var(--bs-body-color);
  text-align: left;
}

.sidebar-action-group-toggle:hover {
  background-color: rgba(255, 255, 255, 0.1);
}

.sidebar-action-group-toggle:focus-visible {
  outline: 2px solid var(--bs-primary);
  outline-offset: -2px;
}

.sidebar-action-group-toggle .sidebar-action-icon {
  font-size: 1rem;
}

.sidebar-action-group-text {
  flex: 1 1 auto;
  min-width: 0;
}

/* Points down while open, right while closed. The site's margin after every svg would push it off the end. */
.sidebar-action-group-chevron {
  margin-right: 0;
  transition: transform 0.2s ease-in-out;
}

.sidebar-action-group-closed {
  transform: rotate(-90deg);
}

.sidebar-action-group-actions {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
  padding-top: 0.25rem;
  padding-left: var(--sidebar-group-indent);
  transition: translate 0.2s ease-in-out;
}

/* Shifted back over the indent, so every icon in the rail lines up. Moved rather than laid out again, in step with the
   sidebar's width, so the items slide without their text rewrapping on the way. */
.sidebar-action-group-rail .sidebar-action-group-actions {
  align-items: flex-start;
  translate: calc(-1 * var(--sidebar-group-indent));
}

@media (prefers-reduced-motion: reduce) {
  .sidebar-action-group-chevron,
  .sidebar-action-group-actions {
    transition: none;
  }
}
</style>
