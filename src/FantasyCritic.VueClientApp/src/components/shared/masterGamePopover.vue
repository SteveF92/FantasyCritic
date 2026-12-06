<template>
  <button :id="triggerID" ref="trigger" type="button" class="link-button" :class="{ 'text-white': showAsWarning }" :aria-expanded="isOpen">
    <slot>{{ masterGame.gameName }}</slot>
  </button>
  <b-popover
    :id="popoverID"
    v-model="isOpen"
    :target="triggerID"
    click
    :placement="placement"
    :teleport-to="teleportTo"
    :boundary-padding="8"
    close-on-hide
    lazy
    class="master-game-popover"
    @show="place"
    @shown="focusPopover"
    @keydown.tab="returnFocusAtEitherEnd"
    @focusout="closeIfFocusLeft">
    <masterGameSummary :master-game="masterGame" :hide-image="hideImage"></masterGameSummary>
  </b-popover>
</template>

<script lang="ts">
import { defineComponent, useId, type PropType } from 'vue';

import { MasterGameViewModel, MasterGameYearViewModel } from '@/api/clients';
import MasterGameSummary from '@/components/shared/masterGameSummary.vue';

interface MasterGamePopoverData {
  isOpen: boolean;
  placement: 'right' | 'bottom';
  teleportTo: HTMLElement | 'body';
}

export default defineComponent({
  setup() {
    const id = useId();
    return { triggerID: `mg-trigger-${id}`, popoverID: `mg-popover-${id}` };
  },
  components: {
    MasterGameSummary
  },
  props: {
    masterGame: { type: Object as PropType<MasterGameViewModel | MasterGameYearViewModel>, required: true },
    showAsWarning: { type: Boolean },
    hideImage: { type: Boolean }
  },
  data(): MasterGamePopoverData {
    return {
      isOpen: false,
      placement: 'right',
      teleportTo: 'body'
    };
  },
  watch: {
    // Caught at the window, on its way down: a modal around the popover listens for Escape on its way down too, and would
    // close.
    isOpen(isOpen: boolean): void {
      if (isOpen) {
        window.addEventListener('keydown', this.closeOnEscape, { capture: true });
      } else {
        this.stopWaitingForEscape();
      }
    }
  },
  beforeUnmount() {
    this.stopWaitingForEscape();
  },
  methods: {
    // On a phone there's seldom room beside the name, so it goes below it, or above when there's more room there. In a
    // modal it's part of the modal, which keeps the focus within itself, and goes when the modal does.
    place(): void {
      this.placement = window.matchMedia('(max-width: 767.98px)').matches ? 'bottom' : 'right';
      this.teleportTo = (this.$refs.trigger as HTMLButtonElement).closest<HTMLElement>('.modal') ?? 'body';
    },
    focusPopover(): void {
      document.getElementById(this.popoverID)?.focus();
    },
    closeOnEscape(event: KeyboardEvent): void {
      if (event.key === 'Escape') {
        event.stopPropagation();
        this.closeAndReturnFocus();
      }
    },
    stopWaitingForEscape(): void {
      window.removeEventListener('keydown', this.closeOnEscape, { capture: true });
    },
    closeAndReturnFocus(): void {
      this.isOpen = false;
      (this.$refs.trigger as HTMLButtonElement).focus();
    },
    returnFocusAtEitherEnd(event: KeyboardEvent): void {
      const popover = document.getElementById(this.popoverID);
      const links = popover ? [...popover.querySelectorAll<HTMLElement>('a[href]')] : [];
      const leavingBackward = event.shiftKey && (document.activeElement === popover || document.activeElement === links[0]);
      const leavingForward = !event.shiftKey && document.activeElement === links[links.length - 1];
      if (leavingBackward || leavingForward) {
        event.preventDefault();
        this.closeAndReturnFocus();
      }
    },
    closeIfFocusLeft(event: FocusEvent): void {
      const next = event.relatedTarget as Node | null;
      const popover = document.getElementById(this.popoverID);
      if (next && !popover?.contains(next) && next !== this.$refs.trigger) {
        this.isOpen = false;
      }
    }
  }
});
</script>

<style scoped>
@media only screen and (max-width: 600px) {
  :global(.master-game-popover) {
    max-width: 300px;
  }
}

@media only screen and (min-width: 601px) {
  :global(.master-game-popover) {
    max-width: 500px;
  }
}
</style>
