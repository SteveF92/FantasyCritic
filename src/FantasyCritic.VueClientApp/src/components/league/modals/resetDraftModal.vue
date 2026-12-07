<template>
  <responsiveModal id="reset-draft-modal" ref="modal" title="Reset Draft" no-footer @show="clearData">
    <p>Are you sure you want to reset the draft? Any games that have been drafted will be reset, and you will be able to change players/draft order/game settings again.</p>

    <form @submit.prevent="resetDraft">
      <div class="mb-3">
        <label for="resetConfirmation" class="form-label">If you are sure, type "RESET DRAFT" into the box below.</label>
        <input id="resetConfirmation" v-model="resetConfirmation" type="text" autocomplete="off" class="form-control" />
      </div>
      <b-button type="submit" variant="danger" class="w-100" :disabled="!canReset">Reset Draft</b-button>
    </form>
    <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true" class="mt-3">{{ submit.errorInfo }}</b-alert>
  </responsiveModal>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapActions, mapState } from 'pinia';

import { leagueManagerClient, type ResetDraftRequest } from '@/api/clients';
import { useLeagueStore } from '@/store/leagueStore';
import ResponsiveModal from '@/components/generic/responsiveModal.vue';
import { useRequest } from '@/composables/useRequest';

interface ResetDraftModalData {
  resetConfirmation: string;
}

export default defineComponent({
  components: {
    ResponsiveModal
  },
  setup() {
    return { submit: useRequest() };
  },
  data(): ResetDraftModalData {
    return {
      resetConfirmation: ''
    };
  },
  computed: {
    ...mapState(useLeagueStore, ['requiredLeagueYear', 'activeDraft']),
    canReset(): boolean {
      return this.resetConfirmation.trim().toUpperCase() === 'RESET DRAFT' && !this.submit.isBusy;
    }
  },
  methods: {
    ...mapActions(useLeagueStore, ['notifyAction']),
    async resetDraft(): Promise<void> {
      if (!this.activeDraft || !this.canReset) {
        return;
      }

      const request: ResetDraftRequest = {
        leagueID: this.requiredLeagueYear.league.leagueID,
        year: this.requiredLeagueYear.year,
        draftID: this.activeDraft.draftID
      };

      const result = await this.submit.makeRequest(() => leagueManagerClient.resetDraft(request), 'Something went wrong when resetting the draft.');
      if (!result.ok) {
        return;
      }

      (this.$refs.modal as InstanceType<typeof ResponsiveModal> | undefined)?.hide();
      await this.notifyAction('Draft has been reset.');
    },
    clearData(): void {
      this.resetConfirmation = '';
      this.submit.reset();
    }
  }
});
</script>
