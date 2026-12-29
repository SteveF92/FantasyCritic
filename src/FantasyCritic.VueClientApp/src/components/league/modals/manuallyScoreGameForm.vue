<template>
  <responsiveModal id="manually-score-game-form" ref="modal" title="Manually Score Publisher Game" no-footer @show="clearData">
    <div class="alert alert-warning">
      Warning! This feature is intended to deal with exceptional circumstances. See the
      <a href="/faq#scoring" target="_blank">FAQ</a>
      page for more info.
    </div>
    <form @submit.prevent="setManualScore">
      <publisherGameSelects v-model="choice" :disabled="submit.isBusy" @update:model-value="chooseGame"></publisherGameSelects>
      <template v-if="choice.game">
        <div class="mb-3">
          <label for="manualScore" class="form-label">Score</label>
          <input id="manualScore" v-model="manualScore" name="manualScore" type="number" step="any" class="form-control" :disabled="submit.isBusy" />
        </div>
        <div class="mb-3">
          <label for="manualBonus" class="form-label">STEVEWRITES</label>
          <input id="manualBonus" v-model="manualBonus" name="manualBonus" type="number" step="any" class="form-control" :disabled="submit.isBusy" />
        </div>
        <p>STEVEWRITES</p>
      </template>
      <b-button type="submit" variant="primary" class="w-100" :disabled="!canSubmit">{{ removesEverything ? 'Remove Manual Score' : 'Set Manual Score' }}</b-button>
    </form>
    <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true" class="mt-3">{{ submit.errorInfo }}</b-alert>
  </responsiveModal>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapActions } from 'pinia';

import { leagueManagerClient, type PublisherGameViewModel } from '@/api/clients';
import { useLeagueStore } from '@/store/leagueStore';
import type { PublisherGameChoice } from '@/types/publisherGameChoice';
import ResponsiveModal from '@/components/generic/responsiveModal.vue';
import PublisherGameSelects from '@/components/league/publisherGameSelects.vue';
import { useRequest } from '@/composables/useRequest';

interface ManuallyScoreGameFormData {
  choice: PublisherGameChoice;
  // A number input's v-model gives '' when the box is empty. Saving an empty box clears that value.
  manualScore: number | '';
  manualBonus: number | '';
}

function getManualScore(game: PublisherGameViewModel | null): number | '' {
  return game?.manualCriticScore ? (game.criticScore ?? '') : '';
}

function getManualBonus(game: PublisherGameViewModel | null): number | '' {
  return game?.manualBonusFantasyPoints ?? '';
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
      manualBonus: ''
    };
  },
  computed: {
    scoreChanged(): boolean {
      return this.manualScore !== getManualScore(this.choice.game);
    },
    bonusChanged(): boolean {
      return this.manualBonus !== getManualBonus(this.choice.game);
    },
    removesEverything(): boolean {
      return this.manualScore === '' && this.manualBonus === '' && (this.scoreChanged || this.bonusChanged);
    },
    canSubmit(): boolean {
      return !!this.choice.game && (this.scoreChanged || this.bonusChanged) && !this.submit.isBusy;
    }
  },
  methods: {
    ...mapActions(useLeagueStore, ['notifyAction']),
    chooseGame(choice: PublisherGameChoice): void {
      this.manualScore = getManualScore(choice.game);
      this.manualBonus = getManualBonus(choice.game);
      this.submit.reset();
    },
    async setManualScore(): Promise<void> {
      const { publisher, game } = this.choice;
      if (!publisher || !game || !this.canSubmit) {
        return;
      }

      const { manualScore, manualBonus, scoreChanged, bonusChanged } = this;
      const result = await this.submit.makeRequest(
        () =>
          leagueManagerClient.manuallyScorePublisherGame({
            publisherID: publisher.publisherID,
            publisherGameID: game.publisherGameID,
            manualCriticScore: manualScore === '' ? undefined : manualScore,
            manualBonusFantasyPoints: manualBonus === '' ? undefined : manualBonus
          }),
        'Something went wrong when setting the manual score.'
      );
      if (!result.ok) {
        return;
      }

      const messages: string[] = [];
      if (scoreChanged) {
        messages.push(manualScore === '' ? `${game.gameName}'s manual score was removed.` : `${game.gameName} was given a score of ${manualScore}.`);
      }
      if (bonusChanged) {
        messages.push(`STEVEWRITES ${game.gameName} ${manualBonus}`);
      }

      (this.$refs.modal as InstanceType<typeof ResponsiveModal> | undefined)?.hide();
      await this.notifyAction(messages.join(' '));
    },
    clearData(): void {
      this.choice = { publisher: null, game: null };
      this.chooseGame(this.choice);
    }
  }
});
</script>
