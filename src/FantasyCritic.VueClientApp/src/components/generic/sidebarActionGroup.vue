<template>
  <!-- In the rail, its icon like an action's, and its items' icons below while it's open, row for row with the open
       sidebar. Clicked, the sidebar opens with the group open, in the same place. -->
  <template v-if="railOnly">
    <sidebarActionButton :action="railAction" layout="rail" :show-text="false" />
    <slot v-if="open"></slot>
  </template>
  <div v-else class="sidebar-action-group">
    <button type="button" class="sidebar-action-group-toggle" :aria-expanded="open" :aria-controls="contentId" @click="open = !open">
      <sidebarActionIcon :icon="icon" />
      <span class="sidebar-action-group-text">{{ text }}</span>
      <font-awesome-icon icon="chevron-down" class="sidebar-action-group-chevron" :class="{ 'sidebar-action-group-closed': !open }" aria-hidden="true" />
    </button>
    <b-collapse :id="contentId" v-model="open">
      <div class="sidebar-action-group-actions">
        <slot></slot>
      </div>
    </b-collapse>
  </div>
</template>

<script lang="ts">
import { defineComponent, nextTick, useId, type PropType } from 'vue';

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
    // Open groups and wrapped text above it can push it down once the sidebar is open, so it's brought back into view.
    async openFromRail(): Promise<void> {
      this.open = true;
      this.expandSidebar();
      await nextTick();
      (this.$el as HTMLElement).scrollIntoView({ block: 'nearest' });
    }
  }
});
</script>

<style scoped>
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
}

@media (prefers-reduced-motion: reduce) {
  .sidebar-action-group-chevron {
    transition: none;
  }
}
</style>
