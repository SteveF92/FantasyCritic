<template>
  <responsiveModal id="manually-set-will-not-release-form" ref="modal" title="Manually Set Will Not Release" no-footer @show="clearData">
    <p>This form can be used when your league is extremely confident that a player's game will not release this year, even though it is not confirmed.</p>
    <form @submit.prevent="manuallySetWillNotRelease">
      <publisherGameSelects v-model="choice" :disabled="submit.isBusy" @update:model-value="submit.reset()"></publisherGameSelects>
      <b-button type="submit" variant="primary" class="w-100" :disabled="!canSubmit">
        {{ choice.game?.manualWillNotRelease ? "Clear manual 'Will not Release'" : "Set game as 'Will not Release'" }}
      </b-button>
    </form>
    <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true" class="mt-3">{{ submit.errorInfo }}</b-alert>
  </responsiveModal>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapActions } from 'pinia';

import { leagueManagerClient, type ManualPublisherGameWillNotReleaseRequest } from '@/api/clients';
import { useLeagueStore } from '@/store/leagueStore';
import type { PublisherGameChoice } from '@/types/publisherGameChoice';
import ResponsiveModal from '@/components/generic/responsiveModal.vue';
import PublisherGameSelects from '@/components/league/publisherGameSelects.vue';
import { useRequest } from '@/composables/useRequest';

interface ManuallySetWillNotReleaseFormData {
  choice: PublisherGameChoice;
}

export default defineComponent({
  components: {
    PublisherGameSelects,
    ResponsiveModal
  },
  setup() {
    return { submit: useRequest() };
  },
  data(): ManuallySetWillNotReleaseFormData {
    return {
      choice: { publisher: null, game: null }
    };
  },
  computed: {
    canSubmit(): boolean {
      return !!this.choice.game && !this.submit.isBusy;
    }
  },
  methods: {
    ...mapActions(useLeagueStore, ['notifyAction']),
    async manuallySetWillNotRelease(): Promise<void> {
      const { publisher, game } = this.choice;
      if (!publisher || !game || !this.canSubmit) {
        return;
      }

      const request: ManualPublisherGameWillNotReleaseRequest = {
        publisherGameID: game.publisherGameID,
        publisherID: publisher.publisherID,
        willNotRelease: !game.manualWillNotRelease
      };

      const result = await this.submit.makeRequest(() => leagueManagerClient.manuallySetWillNotRelease(request), "Something went wrong when setting 'Will not Release'.");
      if (!result.ok) {
        return;
      }

      (this.$refs.modal as InstanceType<typeof ResponsiveModal> | undefined)?.hide();
      await this.notifyAction('Will not release status updated.');
    },
    clearData(): void {
      this.choice = { publisher: null, game: null };
      this.submit.reset();
    }
  }
});
</script>
