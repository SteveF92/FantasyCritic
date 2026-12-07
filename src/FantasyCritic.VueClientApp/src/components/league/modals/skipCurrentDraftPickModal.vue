<template>
  <responsiveModal id="skip-current-draft-pick-modal" ref="modal" title="Skip Current Pick" no-footer @show="clearData">
    <form @submit.prevent="skipCurrentDraftPick">
      <p>Are you sure you want to skip the current pick?</p>
      <!-- prettier-ignore -->
      <p v-if="pick?.nextPickPublisherName">
        This will skip
        <strong>{{ pick.nextPickPublisherName }}</strong>'s turn (round {{ pick.nextPickRoundNumber }}, {{ pick.nextPickIsCounterPick ? 'counter-pick' : 'standard game' }}).
      </p>
      <b-button type="submit" variant="danger" class="w-100" :disabled="!!skippedPick">Skip Current Pick</b-button>
    </form>
    <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true" class="mt-3">{{ submit.errorInfo }}</b-alert>
  </responsiveModal>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapActions, mapState } from 'pinia';

import { leagueManagerClient, type LeagueDraftViewModel, type SkipCurrentDraftPickRequest } from '@/api/clients';
import { useLeagueStore } from '@/store/leagueStore';
import ResponsiveModal from '@/components/generic/responsiveModal.vue';
import { useRequest } from '@/composables/useRequest';

interface SkipCurrentDraftPickModalData {
  // The draft as it was when the skip was sent, so as the modal closes it doesn't change to the next turn, and a second
  // click doesn't skip that one too.
  skippedPick: LeagueDraftViewModel | null;
}

export default defineComponent({
  components: {
    ResponsiveModal
  },
  setup() {
    return { submit: useRequest() };
  },
  data(): SkipCurrentDraftPickModalData {
    return {
      skippedPick: null
    };
  },
  computed: {
    ...mapState(useLeagueStore, ['requiredLeagueYear', 'activeDraft']),
    pick(): LeagueDraftViewModel | null {
      return this.skippedPick ?? this.activeDraft;
    }
  },
  methods: {
    ...mapActions(useLeagueStore, ['notifyAction']),
    async skipCurrentDraftPick(): Promise<void> {
      if (!this.activeDraft || this.skippedPick) {
        return;
      }

      const request: SkipCurrentDraftPickRequest = {
        leagueID: this.requiredLeagueYear.league.leagueID,
        year: this.requiredLeagueYear.year,
        draftID: this.activeDraft.draftID
      };

      this.skippedPick = this.activeDraft;
      const result = await this.submit.makeRequest(() => leagueManagerClient.skipCurrentDraftPick(request), 'Something went wrong when skipping the current pick.');
      if (!result.ok) {
        this.skippedPick = null;
        return;
      }

      (this.$refs.modal as InstanceType<typeof ResponsiveModal> | undefined)?.hide();
      await this.notifyAction('Turn was skipped.');
    },
    clearData(): void {
      this.skippedPick = null;
      this.submit.reset();
    }
  }
});
</script>
