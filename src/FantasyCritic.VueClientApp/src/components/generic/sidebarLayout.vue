<template>
  <div class="sidebar-layout" :class="{ 'sidebar-collapsed': collapsed }">
    <div class="sidebar-layout-aside">
      <div class="sidebar-layout-rail">
        <b-button
          variant="secondary"
          class="sidebar-collapse-toggle d-none d-lg-inline-flex"
          :aria-controls="drawerId"
          :aria-expanded="!collapsed"
          :aria-label="collapsed ? 'Show Sidebar' : undefined"
          @click="toggleCollapsed">
          <sidebarIcon :open="!collapsed" />
          <span v-if="!collapsed" class="ms-2">Hide Sidebar</span>
        </b-button>
        <!-- The page's sidebar, in place from lg up and a sheet from the bottom below it. Collapsed, the same markup is
             the rail: sidebarItem, sidebarSection and sidebarActionGroup draw themselves for it, and a group opens it. In place, b-offcanvas still calls itself a modal dialog, which would hide the rest of the page from a screen reader.
             Its default label points at a title our header doesn't have. -->
        <b-offcanvas
          :id="drawerId"
          v-model="drawerOpen"
          responsive="lg"
          placement="bottom"
          class="sidebar-layout-drawer"
          :role="inPlace ? undefined : 'dialog'"
          :aria-modal="inPlace ? undefined : 'true'"
          :aria-label="inPlace ? undefined : 'Sidebar'"
          :aria-labelledby="undefined"
          :no-animation="browserAnimated"
          @hidden="browserAnimated = false"
          @breakpoint="onBreakpoint"
          @click.capture="closeDrawerOnAction">
          <template #header="{ hide }">
            <div class="sidebar-sheet-header" @touchstart.passive="startSwipe" @touchend.passive="onSheetHeaderTouchEnd">
              <span class="sidebar-grip"></span>
              <button type="button" class="btn-close" aria-label="Close" @click="hide()"></button>
            </div>
          </template>
          <slot name="sidebar"></slot>
        </b-offcanvas>
      </div>
    </div>
    <div class="sidebar-layout-content slides-with-modal">
      <slot></slot>
    </div>
    <!-- Below lg the sidebar is a sheet from the bottom. This bar, at the window's bottom, shows the first four of the
         page's bar items, then a button that opens the sheet. A swipe up that starts on the bar opens it too. It slides
         away while the page's end is in view, so it's never over the footer. -->
    <div class="sidebar-bar slides-with-modal d-lg-none" :class="{ 'sidebar-bar-away': barAway }" @touchstart.passive="startSwipe" @touchmove.passive="onBarTouchMove">
      <div class="sidebar-bar-items">
        <slot name="bar"></slot>
      </div>
      <sidebarActionButton :action="openSheetAction" layout="bar" :show-text="true" aria-haspopup="dialog" :aria-controls="drawerId" :aria-expanded="drawerOpen" />
    </div>
  </div>
</template>

<script lang="ts">
import { computed, defineComponent, ref, useId } from 'vue';
import type { BvTriggerableEvent } from 'bootstrap-vue-next';

import type { SidebarAction } from '@/types/sidebarAction';
import { sidebarExpandKey, sidebarRailOnlyKey } from '@/utilities/sidebarRailOnly';
import SidebarActionButton from '@/components/generic/sidebarActionButton.vue';
import SidebarIcon from '@/components/generic/sidebarIcon.vue';
import { useModalBack } from '@/composables/useModalBack';

// How far, in pixels, a swipe moves up or down before it opens or closes the drawer.
const swipeThreshold = 40;

// Where the sidebar starts open if the user hasn't opened or collapsed it before. Narrower than this, the open sidebar
// takes too much of the page.
const startsOpenQuery = '(min-width: 1200px)';

function getStartsCollapsed(storageKey: string): boolean {
  const saved = localStorage.getItem(storageKey);
  return saved === null ? !window.matchMedia(startsOpenQuery).matches : saved === 'true';
}

export default defineComponent({
  components: {
    SidebarActionButton,
    SidebarIcon
  },
  props: {
    collapsedStorageKey: { type: String, required: true }
  },
  provide() {
    return {
      // Collapsed and in place: on a phone, the sheet always shows the sidebar open.
      [sidebarRailOnlyKey]: computed(() => this.collapsed && this.inPlace),
      [sidebarExpandKey]: () => {
        if (this.collapsed) {
          this.toggleCollapsed();
        }
      }
    };
  },
  setup() {
    const id = useId();
    const drawerOpen = ref(false);
    const inPlace = ref(false);
    // Below lg the open sheet is over the page like a modal, and Back closes it.
    const browserAnimated = useModalBack(
      drawerOpen,
      computed(() => !inPlace.value),
      () => null
    );
    // Where a touch started, and what watches for the page's end. Not reactive: nothing renders from them.
    const swipe = { x: 0, y: 0 };
    const watchers: { frame: number; resize: ResizeObserver | null } = { frame: 0, resize: null };
    return { drawerId: `${id}-drawer`, drawerOpen, inPlace, browserAnimated, swipe, watchers };
  },
  data() {
    return {
      collapsed: getStartsCollapsed(this.collapsedStorageKey),
      barAway: false
    };
  },
  computed: {
    openSheetAction(): SidebarAction {
      return {
        key: 'open-sheet',
        icon: { fontAwesome: 'chevron-up' },
        text: 'Expand',
        action: { onClick: () => (this.drawerOpen = true) }
      };
    }
  },
  mounted() {
    window.addEventListener('scroll', this.scheduleBarCheck, { passive: true });
    window.addEventListener('resize', this.scheduleBarCheck, { passive: true });
    // The page's height changes as it loads and as groups open, with no scroll.
    this.watchers.resize = new ResizeObserver(this.scheduleBarCheck);
    this.watchers.resize.observe(this.$el as HTMLElement);
    this.checkBar();
  },
  beforeUnmount() {
    window.removeEventListener('scroll', this.scheduleBarCheck);
    window.removeEventListener('resize', this.scheduleBarCheck);
    this.watchers.resize?.disconnect();
    cancelAnimationFrame(this.watchers.frame);
  },
  methods: {
    scheduleBarCheck(): void {
      cancelAnimationFrame(this.watchers.frame);
      this.watchers.frame = requestAnimationFrame(this.checkBar);
    },
    // Away once the layout's end, and so the footer below it, is in view, but only after some scrolling: a page whose
    // end shows before any keeps the bar until it's scrolled, since nothing could bring the bar back.
    checkBar(): void {
      const end = (this.$el as HTMLElement).getBoundingClientRect().bottom;
      this.barAway = window.scrollY > 0 && end <= window.innerHeight;
    },
    onBreakpoint(_event: BvTriggerableEvent, opened: boolean): void {
      this.inPlace = opened;
    },
    toggleCollapsed(): void {
      this.collapsed = !this.collapsed;
      localStorage.setItem(this.collapsedStorageKey, this.collapsed.toString());
    },
    onBarTouchMove(event: TouchEvent): void {
      if (!this.drawerOpen && this.swipeDistance(event) < -swipeThreshold) {
        this.drawerOpen = true;
      }
    },
    onSheetHeaderTouchEnd(event: TouchEvent): void {
      if (this.swipeDistance(event) > swipeThreshold) {
        this.drawerOpen = false;
      }
    },
    startSwipe(event: TouchEvent): void {
      const touch = event.changedTouches[0];
      this.swipe.x = touch.clientX;
      this.swipe.y = touch.clientY;
    },
    // How far a touch has moved up or down, downwards positive, or 0 if it's moved further sideways.
    swipeDistance(event: TouchEvent): number {
      const touch = event.changedTouches[0];
      const x = touch.clientX - this.swipe.x;
      const y = touch.clientY - this.swipe.y;
      return Math.abs(y) > Math.abs(x) ? y : 0;
    },
    // Runs before the action's own click, so the drawer is closing as whatever it opens opens. A button that controls
    // part of the drawer itself, such as a group's, and a disabled action leave it open. A modal's trigger also says
    // what it controls, but the modal is outside the drawer.
    closeDrawerOnAction(event: MouseEvent): void {
      if (this.inPlace || !(event.target instanceof Element) || !(event.currentTarget instanceof Element)) {
        return;
      }
      const control = event.target.closest('button, a');
      if (!control || control.getAttribute('aria-disabled') === 'true') {
        return;
      }
      const controlledId = control.getAttribute('aria-controls');
      const controlled = controlledId ? document.getElementById(controlledId) : null;
      if (!controlled || !event.currentTarget.contains(controlled)) {
        this.drawerOpen = false;
      }
    }
  }
});
</script>

<style scoped>
/* Across the window's bottom; its items share its width. Away, it slides down out of view, and once it's gone it's out
   of the tab order too. */
.sidebar-bar {
  position: fixed;
  right: 0;
  bottom: 0;
  left: 0;
  /* Over whatever the page stacks (pagination's current page and the toggle switch's knob are 3), under Bootstrap's
     dropdowns (1000) and everything above them. */
  z-index: 990;
  display: flex;
  min-height: 3.25rem;
  padding: 0.25rem calc(0.25rem + var(--scrollbar-space)) 0.25rem 0.25rem;
  background-color: rgb(var(--bs-dark-rgb));
  touch-action: none;
  transition:
    transform 0.2s ease-in-out,
    visibility 0.2s,
    translate var(--modal-slide);
}

.sidebar-bar-away {
  visibility: hidden;
  transform: translateY(100%);
}

/* The page's items take their places in the bar beside the sheet's button: at most four of them, like an app's bar, at
   every width. A tablet's are wider, not more. */
.sidebar-bar-items {
  display: contents;
}

.sidebar-bar-items > :nth-child(n + 5) {
  display: none;
}

.sidebar-grip {
  width: 2.5rem;
  height: 0.25rem;
  border-radius: 0.125rem;
  background-color: rgba(255, 255, 255, 0.4);
}

/* The grip centred across the sheet's top, the close button at the right. */
.sidebar-sheet-header {
  position: relative;
  display: flex;
  justify-content: center;
  align-items: center;
  width: 100%;
  min-height: 1.5rem;
  touch-action: none;
}

.sidebar-sheet-header .btn-close {
  position: absolute;
  right: 0;
}

/* As tall as the page leaves room for, so the sidebar reaches the footer. */
.sidebar-layout {
  flex-grow: 1;
}

.sidebar-layout-content {
  padding-bottom: 20px;
}

/* From lg up the sidebar runs down the window's left edge, from the nav to the end of the page, in the nav's colour so
   the two frame the page. It's for a page with fullWidth, inside main's column, whose padding it reaches past on both
   sides. Collapsed, it narrows to a rail as wide as its button. Its contents keep the full width, clipped, so they
   don't rewrap on the way. */
@media (min-width: 992px) {
  .sidebar-layout {
    display: flex;
    margin-right: calc(-0.5 * var(--bs-gutter-x));
    margin-left: calc(-0.5 * var(--bs-gutter-x));
  }

  .sidebar-layout-aside {
    --sidebar-width: 18rem;
    --sidebar-padding: 0.75rem;
    flex: 0 0 var(--sidebar-width);
    min-width: 0;
    overflow-x: clip;
    background-color: rgb(var(--bs-dark-rgb));
    transition: flex-basis 0.2s ease-in-out;
  }

  /* The button's own width, 2.5rem, and the padding either side. */
  .sidebar-collapsed .sidebar-layout-aside {
    flex-basis: calc(2.5rem + 2 * var(--sidebar-padding));
  }

  /* The aside stretches to the content's height, so the rail stays in view within it, below the top nav. The list
     below the button scrolls on its own when it's taller than the rest of the window. */
  .sidebar-layout-rail {
    position: sticky;
    top: var(--top-nav-height, 0px);
    display: flex;
    flex-direction: column;
    width: var(--sidebar-width);
    max-height: calc(100vh - var(--top-nav-height, 0px));
    padding-top: var(--sidebar-padding);
  }

  /* The same height with and without its text, and not squeezed by a long list below, so the actions under it don't
     move as it opens. */
  .sidebar-collapse-toggle {
    flex-shrink: 0;
    align-self: flex-start;
    height: 2.5rem;
    margin: 0 var(--sidebar-padding) var(--sidebar-padding);
    padding-left: calc((2.5rem - 1em - 2 * var(--bs-btn-border-width)) / 2);
  }

  .sidebar-collapsed .sidebar-collapse-toggle {
    width: 2.5rem;
    padding-right: 0;
    padding-left: 0;
  }

  /* Scrolls when it's taller than the window: collapsed too, by wheel or touch, without a scrollbar to push the icons
     off centre. */
  .sidebar-layout-rail :deep(.offcanvas-lg) {
    min-height: 0;
    overflow-y: auto;
    scrollbar-width: thin;
    padding: 0 var(--sidebar-padding) var(--sidebar-padding);
  }

  .sidebar-collapsed .sidebar-layout-rail :deep(.offcanvas-lg) {
    scrollbar-width: none;
  }

  /* Bootstrap makes it a flex row in place, whose items don't grow. */
  .sidebar-layout-rail :deep(.offcanvas-body) {
    display: block;
  }

  .sidebar-layout-content {
    flex: 1 1 0;
    min-width: 0;
    padding: 1rem 1.5rem 20px;
  }
}

@media (prefers-reduced-motion: reduce) {
  .sidebar-layout-aside,
  .sidebar-bar {
    transition: none;
  }
}
</style>

<!-- Below lg the drawer is teleported to the body, out of reach of scoped styles. As tall as its list, up to most of the
     window, the list scrolling within it. -->
<style>
.sidebar-layout-drawer {
  --bs-offcanvas-bg: rgb(var(--bs-dark-rgb));
  --bs-offcanvas-height: auto;
}

@media (max-width: 991.98px) {
  .offcanvas-lg.offcanvas-bottom.sidebar-layout-drawer {
    max-height: 85svh;
  }
}
</style>
