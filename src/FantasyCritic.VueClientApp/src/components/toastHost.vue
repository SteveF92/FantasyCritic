<template>
  <div class="toast-container toast-host position-fixed p-3">
    <b-toast
      v-for="toast in toasts"
      :key="toast.id"
      :model-value="5000"
      no-progress
      solid
      no-close-button
      body-class="w-100"
      :variant="toast.variant"
      :is-status="toast.variant !== 'danger'"
      @hidden="removeToast(toast.id)">
      <template #default="{ hide }">
        <div class="d-flex justify-content-between align-items-center">
          <span>{{ toast.message }}</span>
          <button type="button" class="font-awesome-button" aria-label="Close" @click="hide()">
            <font-awesome-icon class="toast-close" icon="xmark" size="xl" />
          </button>
        </div>
      </template>
    </b-toast>
  </div>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapActions, mapState } from 'pinia';

import { useToastStore } from '@/store/toastStore';

export default defineComponent({
  computed: {
    ...mapState(useToastStore, ['toasts'])
  },
  methods: {
    ...mapActions(useToastStore, ['removeToast'])
  }
});
</script>

<style scoped>
/* At the window's top right, below the top nav from lg up, where the nav stays there and the user's menu is. On a phone, at
   the bottom: at the top it would cover a full screen modal's header and its way back. */
.toast-host {
  top: 0;
  right: var(--scrollbar-space);
}

@media (max-width: 767.98px) {
  .toast-host {
    top: auto;
    bottom: 0;
    transition: bottom var(--modal-slide);
  }

  /* Above the page's bar while it's in view: not at the page's end, or with a full screen modal over the page. It moves as
     the bar comes and goes, since a toast often shows just as a modal closes. */
  :global(body:has(.sidebar-bar:not(.sidebar-bar-away)):not(:has(.modal.modal-slide.show:not(.showing))) .toast-host) {
    bottom: 3.25rem;
  }
}

@media (prefers-reduced-motion: reduce) {
  .toast-host {
    transition: none;
  }
}

@media (min-width: 992px) {
  .toast-host {
    top: var(--top-nav-height, 0px);
  }
}

/* Bootstrap's border and shadow are too faint to see on the dark page, or on an alert of the toast's own colour. The border is
   over the toast's colour, not the page's, so it looks the same wherever the toast is. */
.toast {
  --bs-toast-border-color: rgba(255, 255, 255, 0.5);
  --bs-toast-box-shadow: 0 0.5rem 1.5rem rgba(0, 0, 0, 0.75);
  background-clip: border-box;
}

.toast-close:hover {
  color: black;
}
</style>
