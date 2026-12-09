<template>
  <!-- Focusable, so its popover still shows, but with nothing to do. -->
  <button v-if="action.disabled" v-b-popover.hover.focus.body="popover" type="button" class="sidebar-action" :class="classes" aria-disabled="true" :aria-label="nameIfHidden">
    <sidebarActionIcon :icon="action.icon" />
    <span v-if="showText" class="sidebar-action-text">{{ action.text }}</span>
  </button>
  <router-link v-else-if="'to' in action.action" v-b-popover.hover.focus.body="popover" :to="action.action.to" class="sidebar-action" :class="classes" :aria-label="nameIfHidden">
    <sidebarActionIcon :icon="action.icon" />
    <span v-if="showText" class="sidebar-action-text">{{ action.text }}</span>
  </router-link>
  <button
    v-else-if="'modalId' in action.action"
    v-b-modal="action.action.modalId"
    v-b-popover.hover.focus.body="popover"
    type="button"
    class="sidebar-action"
    :class="classes"
    :aria-label="nameIfHidden">
    <sidebarActionIcon :icon="action.icon" />
    <span v-if="showText" class="sidebar-action-text">{{ action.text }}</span>
  </button>
  <button v-else v-b-popover.hover.focus.body="popover" type="button" class="sidebar-action" :class="classes" :aria-label="nameIfHidden" @click="action.action.onClick()">
    <sidebarActionIcon :icon="action.icon" />
    <span v-if="showText" class="sidebar-action-text">{{ action.text }}</span>
  </button>
</template>

<script lang="ts">
import { defineComponent, type PropType } from 'vue';

import type { SidebarAction } from '@/types/sidebarAction';
import SidebarActionIcon from '@/components/generic/sidebarActionIcon.vue';

export default defineComponent({
  components: {
    SidebarActionIcon
  },
  props: {
    action: { type: Object as PropType<SidebarAction>, required: true },
    // A row in the sidebar, beside its text or alone in the collapsed rail, or an item in the phone's bar, above it.
    layout: { type: String as PropType<'rail' | 'bar'>, required: true },
    showText: { type: Boolean, required: true },
    // Whether the popover shows, for a caller that decides. Otherwise it shows on hover and focus.
    popoverOpen: { type: Boolean as PropType<boolean | undefined>, default: undefined }
  },
  computed: {
    // With no body, the directive makes no popover: none when it would only repeat the text beside the icon.
    // Noninteractive, so it closes as the mouse leaves the button, even onto the popover.
    popover(): { body?: string; placement: 'right' | 'top'; noninteractive: boolean; manual: boolean; modelValue?: boolean } {
      //const body = this.showText && this.action.hoverText === this.action.text ? undefined : this.action.hoverText;
      //Turning sidebar popovers off temporarily, I may bring them back.
      const body = undefined;
      return { body, placement: this.layout === 'rail' ? 'right' : 'top', noninteractive: true, manual: this.popoverOpen !== undefined, modelValue: this.popoverOpen };
    },
    classes(): string[] {
      const classes = [`sidebar-action-${this.layout}`];
      if (this.action.highlighted) {
        classes.push('sidebar-action-highlighted');
      }
      return classes;
    },
    nameIfHidden(): string | undefined {
      return this.showText ? undefined : this.action.text;
    }
  }
});
</script>

<style scoped>
.sidebar-action {
  display: flex;
  align-items: center;
  border: 0;
  border-radius: var(--bs-border-radius);
  background: none;
  color: var(--bs-body-color);
  text-decoration: none;
}

.sidebar-action:hover {
  background-color: rgba(255, 255, 255, 0.1);
  color: var(--bs-body-color);
}

.sidebar-action-highlighted,
.sidebar-action-highlighted:hover {
  background-color: var(--bs-success);
  color: var(--bs-white);
}

.sidebar-action-highlighted:hover {
  filter: brightness(1.15);
}

.sidebar-action[aria-disabled='true'] {
  opacity: 0.5;
  cursor: default;
}

.sidebar-action[aria-disabled='true']:hover {
  background: none;
}

.sidebar-action:focus-visible {
  outline: 2px solid var(--bs-primary);
  outline-offset: -2px;
}

/* Collapsed, as wide as the rail's toggle, with the icon centred where the toggle's is; a little shorter and smaller,
   so a manager's list fits the window. Long text wraps. */
.sidebar-action-rail {
  gap: 0.5rem;
  min-width: 2.5rem;
  min-height: 2.25rem;
  padding: 0.25rem 0.5rem;
  font-size: 0.875rem;
  text-align: left;
}

.sidebar-action-rail .sidebar-action-icon {
  font-size: 1rem;
}

.sidebar-action-bar {
  flex: 1 1 0;
  flex-direction: column;
  justify-content: center;
  gap: 0.125rem;
  min-width: 0;
  padding: 0.25rem 0.125rem;
}

.sidebar-action-bar .sidebar-action-text {
  max-width: 100%;
  overflow: hidden;
  font-size: 0.6875rem;
  white-space: nowrap;
  text-overflow: ellipsis;
}
</style>
