<template>
  <responsiveModal id="manually-score-game-form" size="lg" title="Manually Score Publisher Game" no-footer @show="clearData">
    <div v-if="hasCustomSlots" class="alert alert-info">
      Your league uses slots with Custom Scoring Logic. The points for those games can be set here. In all other cases, this feature should only be used to deal with exceptional circumstances. See the
      <a href="/faq#scoring" target="_blank">FAQ</a>
      page for more info.
    </div>
    <div v-else class="alert alert-warning">
      Warning! This feature is intended to deal with exceptional circumstances. See the
      <a href="/faq#scoring" target="_blank">FAQ</a>
      page for more info.
    </div>
    <form @submit.prevent="setManualScore">
      <publisherGameSelects v-model="choice" :disabled="submit.isBusy" @update:model-value="updateNumbersBasedOnChoice"></publisherGameSelects>
      <template v-if="choice.game">
        <explainerBox>
          There are two ways you can override a game's score, you can use either or both.
          <ol>
            <li>Override a game's critic score. The game will then give the publisher points based on your scoring algorithm. So, setting an 85 here would grant 15 points.</li>
            <li>Directly add fantasy points to a game in the form of "bonus fantasy points". This skips the critic score math. Assigning 10 points here directly gives 10 points to the publisher.</li>
          </ol>
          You can use these together if you want. The fantasy points override can also be used on top of a real critic score as "bonus points".
        </explainerBox>
        <div class="mb-3">
          <label for="manualScore" class="form-label">Critic Score</label>
          <input id="manualScore" v-model="manualScore" name="manualScore" type="number" step="any" class="form-control" :disabled="submit.isBusy" />
        </div>
        <div class="mb-3">
          <label for="manualBonus" class="form-label">Bonus Fantasy Points</label>
          <input id="manualBonus" v-model="manualBonus" name="manualBonus" type="number" step="any" class="form-control" :disabled="submit.isBusy" />
        </div>
      </template>
      <b-button type="submit" variant="primary" class="w-100" :disabled="!canSubmit">{{ removesEverything ? 'Remove Manual Score' : 'Set Manual Score' }}</b-button>
    </form>
    <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true" class="mt-3">{{ submit.errorInfo }}</b-alert>
  </responsiveModal>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapActions, mapState } from 'pinia';

import { leagueManagerClient, type PublisherGameViewModel } from '@/api/clients';
import { useLeagueStore } from '@/store/leagueStore';
import type { PublisherGameChoice } from '@/types/publisherGameChoice';
import ExplainerBox from '@/components/generic/explainerBox.vue';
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
    ResponsiveModal,
    ExplainerBox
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
    ...mapState(useLeagueStore, ['requiredLeagueYear']),
    hasCustomSlots(): boolean {
      const { standardGameSlots, counterPickSlots } = this.requiredLeagueYear.settings.slots;
      return [...standardGameSlots, ...counterPickSlots].some((slot) => slot.usesCustomScores);
    },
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
    updateNumbersBasedOnChoice(choice: PublisherGameChoice): void {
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
        messages.push(manualBonus === '' ? `${game.gameName}'s bonus points were removed.` : `${game.gameName} was given ${manualBonus} bonus points.`);
      }

      await this.notifyAction(messages.join(' '));
      this.updateChoiceAfterSubmit();
    },
    updateChoiceAfterSubmit(): void {
      const updatedPublisher = this.requiredLeagueYear.publishers.find((x) => x.publisherID === this.choice.publisher?.publisherID);
      if (!updatedPublisher) {
        throw new Error('Could not find publisher after update.');
      }
      const updatedGame = updatedPublisher.games.find((x) => x.publisherGameID === this.choice.game?.publisherGameID);
      if (!updatedGame) {
        throw new Error('Could not find game after update.');
      }
      this.choice = { publisher: updatedPublisher, game: updatedGame };
    },
    clearData(): void {
      this.choice = { publisher: null, game: null };
      this.updateNumbersBasedOnChoice(this.choice);
    }
  }
});
</script>
