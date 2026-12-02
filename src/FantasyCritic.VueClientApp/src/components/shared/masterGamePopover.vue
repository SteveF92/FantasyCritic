<template>
  <button :id="triggerID" ref="trigger" type="button" class="master-game-trigger" :class="{ 'text-white': showAsWarning }" :aria-expanded="isOpen">
    {{ masterGame.gameName }}
  </button>
  <b-popover
    :id="popoverID"
    v-model="isOpen"
    :target="triggerID"
    click
    placement="right"
    teleport-to="body"
    lazy
    class="master-game-popover"
    @shown="focusPopover"
    @keydown.esc="closeAndReturnFocus"
    @keydown.tab="returnFocusAtEitherEnd"
    @focusout="closeIfFocusLeft">
    <masterGameSummary :master-game="masterGame"></masterGameSummary>
  </b-popover>
</template>

<script lang="ts">
import { defineComponent, useId, type PropType } from 'vue';

import { MasterGameViewModel, MasterGameYearViewModel } from '@/api/clients';
import MasterGameSummary from '@/components/shared/masterGameSummary.vue';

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
    showAsWarning: { type: Boolean }
  },
  data() {
    return {
      isOpen: false
    };
  },
  methods: {
    focusPopover(): void {
      document.getElementById(this.popoverID)?.focus();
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
/* A button for what it does, a link for how it looks. */
.master-game-trigger {
  padding: 0;
  border: 0;
  background: none;
  font: inherit;
  color: var(--bs-link-color);
  text-align: inherit;
}

.master-game-trigger:hover {
  color: var(--bs-link-hover-color);
}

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
