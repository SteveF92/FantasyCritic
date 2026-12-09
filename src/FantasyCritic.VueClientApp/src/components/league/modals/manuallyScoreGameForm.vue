<template>
  <responsiveModal id="manually-score-game-form" ref="modal" title="Manually Score Publisher Game" no-footer @show="clearData">
    <div class="alert alert-warning">
      Warning! This feature is intended to deal with exceptional circumstances. See the
      <a href="/faq#scoring" target="_blank">FAQ</a>
      page for more info.
    </div>
    <form @submit.prevent="setManualScore">
      <publisherGameSelects v-model="choice" :disabled="submit.isBusy" @update:model-value="chooseGame"></publisherGameSelects>
      <b-form-checkbox v-if="choice.game?.manualCriticScore" v-model="removeManualScore" class="mb-3">Remove Manual Score?</b-form-checkbox>
      <div v-if="choice.game && !removeManualScore" class="mb-3">
        <label for="manualScore" class="form-label">Score</label>
        <input id="manualScore" v-model="manualScore" name="manualScore" type="number" step="any" class="form-control" />
      </div>
      <b-button type="submit" variant="primary" class="w-100" :disabled="!canSubmit">{{ removeManualScore ? 'Remove Manual Score' : 'Set Manual Score' }}</b-button>
    </form>
    <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true" class="mt-3">{{ submit.errorInfo }}</b-alert>
  </responsiveModal>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapActions } from 'pinia';

import { leagueManagerClient } from '@/api/clients';
import { useLeagueStore } from '@/store/leagueStore';
import type { PublisherGameChoice } from '@/types/publisherGameChoice';
import ResponsiveModal from '@/components/generic/responsiveModal.vue';
import PublisherGameSelects from '@/components/league/publisherGameSelects.vue';
import { useRequest } from '@/composables/useRequest';

interface ManuallyScoreGameFormData {
  choice: PublisherGameChoice;
  // A number input's v-model gives '' when the box is empty.
  manualScore: number | '';
  removeManualScore: boolean;
}

export default defineComponent({
  components: {
    PublisherGameSelects,
    ResponsiveModal
  },
  setup() {
    return { submit: useRequest() };
  },
  data(): ManuallyScoreGameFormData {
    return {
      choice: { publisher: null, game: null },
      manualScore: '',
      removeManualScore: false
    };
  },
  computed: {
    canSubmit(): boolean {
      return !!this.choice.game && (this.removeManualScore || this.manualScore !== '') && !this.submit.isBusy;
    }
  },
  methods: {
    ...mapActions(useLeagueStore, ['notifyAction']),
    chooseGame(choice: PublisherGameChoice): void {
      this.manualScore = choice.game?.criticScore ?? '';
      this.removeManualScore = false;
      this.submit.reset();
    },
    async setManualScore(): Promise<void> {
      const { publisher, game } = this.choice;
      if (!publisher || !game || !this.canSubmit) {
        return;
      }

      const publisherGame = { publisherGameID: game.publisherGameID, publisherID: publisher.publisherID };
      const manualCriticScore = this.removeManualScore ? null : Number(this.manualScore);
      const result = await this.submit.makeRequest(
        () =>
          manualCriticScore === null ? leagueManagerClient.removeManualPublisherGameScore(publisherGame) : leagueManagerClient.manuallyScorePublisherGame({ ...publisherGame, manualCriticScore }),
        'Something went wrong when setting the manual score.'
      );
      if (!result.ok) {
        return;
      }

      (this.$refs.modal as InstanceType<typeof ResponsiveModal> | undefined)?.hide();
      await this.notifyAction(manualCriticScore === null ? `${game.gameName}'s manual score was removed.` : `${game.gameName} was given a score of ${manualCriticScore}.`);
    },
    clearData(): void {
      this.choice = { publisher: null, game: null };
      this.chooseGame(this.choice);
    }
  }
});
</script>
