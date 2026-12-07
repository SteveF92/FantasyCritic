<template>
  <responsiveModal id="set-pause-modal" ref="modal" :title="actionText" no-footer @show="initialize">
    <form @submit.prevent="setPause">
      <p v-if="pausing">Do you wish to pause the draft? No one will be able to draft any games while the draft is paused.</p>
      <p v-else>Do you wish to unpause the draft? Things will resume as normal.</p>
      <b-button type="submit" variant="primary" class="w-100" :disabled="submit.isBusy">{{ actionText }}</b-button>
    </form>
    <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true" class="mt-3">{{ submit.errorInfo }}</b-alert>
  </responsiveModal>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapActions, mapState } from 'pinia';

import { leagueManagerClient, type DraftPauseRequest } from '@/api/clients';
import { useLeagueStore } from '@/store/leagueStore';
import ResponsiveModal from '@/components/generic/responsiveModal.vue';
import { useRequest } from '@/composables/useRequest';

interface SetPauseModalData {
  // Set as the modal opens, so it doesn't change to the other choice as it closes.
  pausing: boolean;
}

export default defineComponent({
  components: {
    ResponsiveModal
  },
  setup() {
    return { submit: useRequest() };
  },
  data(): SetPauseModalData {
    return {
      pausing: true
    };
  },
  computed: {
    ...mapState(useLeagueStore, ['requiredLeagueYear', 'draftIsPaused']),
    actionText(): string {
      return this.pausing ? 'Pause Draft' : 'Resume Draft';
    }
  },
  methods: {
    ...mapActions(useLeagueStore, ['notifyAction']),
    initialize(): void {
      this.pausing = !this.draftIsPaused;
      this.submit.reset();
    },
    async setPause(): Promise<void> {
      if (this.submit.isBusy) {
        return;
      }

      const request: DraftPauseRequest = {
        leagueID: this.requiredLeagueYear.league.leagueID,
        year: this.requiredLeagueYear.year,
        pause: this.pausing
      };

      const result = await this.submit.makeRequest(() => leagueManagerClient.setDraftPause(request), 'Something went wrong when pausing or resuming the draft.');
      if (!result.ok) {
        return;
      }

      (this.$refs.modal as InstanceType<typeof ResponsiveModal> | undefined)?.hide();
      await this.notifyAction(request.pause ? 'Draft has been paused.' : 'Draft has been un-paused.');
    }
  }
});
</script>
