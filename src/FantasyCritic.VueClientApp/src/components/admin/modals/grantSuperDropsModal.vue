<template>
  <responsiveModal id="grantSuperDropsModal" ref="modal" title="Grant Super Drops" no-footer @show="confirmation = ''">
    <p>This queues a job that grants super drops to every eligible publisher that has not already received them.</p>
    <form @submit.prevent="confirm">
      <div class="mb-3">
        <label for="superDropConfirmation" class="form-label fw-normal">
          If you are sure, type
          <strong>I want to grant super drops</strong>
          into the box below and click the button.
        </label>
        <input id="superDropConfirmation" v-model="confirmation" type="text" autocomplete="off" class="form-control" />
      </div>
      <b-button type="submit" variant="danger" class="w-100" :disabled="!isConfirmed">Queue job</b-button>
    </form>
  </responsiveModal>
</template>

<script lang="ts">
import { defineComponent } from 'vue';

import ResponsiveModal from '@/components/generic/responsiveModal.vue';

interface GrantSuperDropsModalData {
  confirmation: string;
}

// Only asks. The Admin Console queues the job, as it does every other, and its banner says what became of it.
export default defineComponent({
  components: {
    ResponsiveModal
  },
  emits: {
    confirmed: () => true
  },
  data(): GrantSuperDropsModalData {
    return {
      confirmation: ''
    };
  },
  computed: {
    isConfirmed(): boolean {
      return this.confirmation.trim() === 'I want to grant super drops';
    }
  },
  methods: {
    show(): void {
      (this.$refs.modal as InstanceType<typeof ResponsiveModal> | undefined)?.show();
    },
    confirm(): void {
      if (!this.isConfirmed) {
        return;
      }

      (this.$refs.modal as InstanceType<typeof ResponsiveModal> | undefined)?.hide();
      this.$emit('confirmed');
    }
  }
});
</script>
