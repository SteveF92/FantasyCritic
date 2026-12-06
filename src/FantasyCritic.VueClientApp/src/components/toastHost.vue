<template>
  <div class="toast-container toast-host position-fixed end-0 p-3">
    <b-toast
      v-for="toast in toasts"
      :key="toast.id"
      :model-value="5000"
      no-progress
      solid
      no-close-button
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
   the bottom, above a page's bar: at the top it would cover a full screen modal's header and its way back. */
.toast-host {
  top: 0;
}

@media (max-width: 767.98px) {
  .toast-host {
    top: auto;
    bottom: 0;
  }

  :global(body:has(.sidebar-bar) .toast-host) {
    bottom: 3.25rem;
  }
}

@media (min-width: 992px) {
  .toast-host {
    top: var(--top-nav-height, 0px);
  }
}

.toast-close:hover {
  color: black;
}
</style>
