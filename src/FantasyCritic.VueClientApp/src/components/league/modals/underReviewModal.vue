<template>
  <responsiveModal id="under-review-modal" ref="modal" :title="actionText" no-footer @show="initialize">
    <form @submit.prevent="setUnderReview">
      <template v-if="turningOn">
        <p>
          <strong>Marking this league as Under Review</strong>
          will enable manager editing actions after the year has finished. Use this when you need to apply corrections (e.g., fixes to results, scoring, or roster issues) after the season is over.
        </p>
        <!-- prettier-ignore -->
        <div class="alert alert-warning">
          <strong>Time limit:</strong>
          This can only be enabled through
          <strong>January 31, {{ requiredLeagueYear.year + 1 }}</strong>. After that date, the league can no longer be placed Under Review.
        </div>
      </template>
      <p v-else>
        <strong>This league is currently Under Review.</strong>
        While Under Review, manager editing actions are enabled even though the year has finished. Turn this off when you’re done making corrections.
      </p>
      <b-button type="submit" variant="primary" class="w-100" :disabled="submit.isBusy">{{ actionText }}</b-button>
    </form>
    <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true" class="mt-3">{{ submit.errorInfo }}</b-alert>
  </responsiveModal>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapActions, mapState } from 'pinia';

import { leagueManagerClient, type SetUnderReviewStatusRequest } from '@/api/clients';
import { useLeagueStore } from '@/store/leagueStore';
import ResponsiveModal from '@/components/generic/responsiveModal.vue';
import { useRequest } from '@/composables/useRequest';

interface UnderReviewModalData {
  // Set as the modal opens, so it doesn't change to the other choice as it closes.
  turningOn: boolean;
}

export default defineComponent({
  components: {
    ResponsiveModal
  },
  setup() {
    return { submit: useRequest() };
  },
  data(): UnderReviewModalData {
    return {
      turningOn: true
    };
  },
  computed: {
    ...mapState(useLeagueStore, ['requiredLeagueYear']),
    actionText(): string {
      return this.turningOn ? 'Mark Under Review' : 'Disable Under Review';
    }
  },
  methods: {
    ...mapActions(useLeagueStore, ['notifyAction']),
    initialize(): void {
      this.turningOn = !this.requiredLeagueYear.underReview;
      this.submit.reset();
    },
    async setUnderReview(): Promise<void> {
      if (this.submit.isBusy) {
        return;
      }

      const request: SetUnderReviewStatusRequest = {
        leagueID: this.requiredLeagueYear.leagueID,
        year: this.requiredLeagueYear.year,
        underReview: this.turningOn
      };

      const result = await this.submit.makeRequest(() => leagueManagerClient.setUnderReviewStatus(request), 'Request failed.');
      if (!result.ok) {
        return;
      }

      (this.$refs.modal as InstanceType<typeof ResponsiveModal> | undefined)?.hide();
      await this.notifyAction(request.underReview ? "League has been marked as 'under review'." : "League is no longer in 'under review' status.");
    }
  }
});
</script>
