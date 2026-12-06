<template>
  <responsiveModal
    id="player-draft-counter-pick-form"
    ref="modal"
    v-slot="{ isFullScreen }"
    size="lg"
    title="Select Counter Pick"
    no-footer
    :on-back="chosenGame ? backToGames : null"
    @show="initialize">
    <div v-show="!chosenGame">
      <b-alert v-if="load.errorInfo" variant="danger" :model-value="true">{{ load.errorInfo }}</b-alert>
      <loadingSpinner v-if="load.isBusy" />

      <template v-if="availableCounterPicks">
        <template v-if="availableCounterPicks.length > 0">
          <h3>Available Counter Picks</h3>
          <possibleCounterPicksTable ref="gamesTable" :possible-games="availableCounterPicks" @update:model-value="chooseGame"></possibleCounterPicksTable>
        </template>
        <b-alert v-else variant="info" :model-value="true">No games are available for counter picks.</b-alert>
      </template>
    </div>

    <section v-if="chosenGame" ref="selectedGame" tabindex="-1" aria-label="Selected Game" class="selected-game">
      <b-button v-if="!isFullScreen" variant="secondary" class="mb-3" @click="backToGames">Go Back</b-button>
      <masterGameSummary v-if="chosenGame.masterGame" :master-game="chosenGame.masterGame"></masterGameSummary>
      <h4 v-else class="text-center">{{ chosenGame.gameName }}</h4>
      <p v-if="chosenGame.publisherName" class="mt-3 mb-0 text-center">Currently owned by {{ chosenGame.publisherName }}</p>
      <b-button variant="primary" class="w-100 mt-3" :disabled="!canDraftGame" @click="draftCounterPick">Select Game as Counter Pick</b-button>

      <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true" class="mt-3">{{ submit.errorInfo }}</b-alert>
      <b-alert v-if="draftResult" :variant="draftResult.showAsWarning ? 'warning' : 'danger'" :model-value="true" class="mt-3">
        <p class="fs-5 mb-2">{{ draftResult.showAsWarning ? 'Warning!' : 'Error!' }}</p>
        <ul class="mb-0">
          <li v-for="error in draftResult.errors" :key="error">{{ error }}</li>
        </ul>
        <p v-if="draftResult.overridable && isManager" class="mt-2 mb-0">You as league manager can override these warnings. Use the "Draft Game for Next Player" button in the sidebar.</p>
        <p v-else-if="draftResult.overridable" class="mt-2 mb-0">Your league manager can override these warnings.</p>
      </b-alert>
    </section>
  </responsiveModal>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapActions, mapState } from 'pinia';

import { leagueClient, type DraftGameRequest, type PlayerClaimResultViewModel, type PublisherGameViewModel } from '@/api/clients';
import { useLeagueStore } from '@/store/leagueStore';
import LoadingSpinner from '@/components/generic/loadingSpinner.vue';
import ResponsiveModal from '@/components/generic/responsiveModal.vue';
import PossibleCounterPicksTable from '@/components/league/possibleCounterPicksTable.vue';
import MasterGameSummary from '@/components/shared/masterGameSummary.vue';
import { useRequest } from '@/composables/useRequest';

interface PlayerDraftCounterPickFormData {
  // Null until they've loaded.
  availableCounterPicks: PublisherGameViewModel[] | null;
  chosenGame: PublisherGameViewModel | null;
  // What was wrong with the pick.
  draftResult: PlayerClaimResultViewModel | null;
  // So a second click as the modal closes doesn't try to draft it again.
  drafted: boolean;
}

export default defineComponent({
  setup() {
    return { load: useRequest(), submit: useRequest() };
  },
  components: {
    LoadingSpinner,
    MasterGameSummary,
    PossibleCounterPicksTable,
    ResponsiveModal
  },
  data(): PlayerDraftCounterPickFormData {
    return {
      availableCounterPicks: null,
      chosenGame: null,
      draftResult: null,
      drafted: false
    };
  },
  computed: {
    ...mapState(useLeagueStore, ['requiredUserPublisher', 'isManager']),
    canDraftGame(): boolean {
      return !this.submit.isBusy && !this.drafted;
    }
  },
  methods: {
    ...mapActions(useLeagueStore, ['notifyAction']),
    async initialize(): Promise<void> {
      this.chosenGame = null;
      this.availableCounterPicks = null;
      this.clearPick();

      const result = await this.load.makeRequest(() => leagueClient.possibleCounterPicks(this.requiredUserPublisher.publisherID), 'Failed to load counter picks.');
      if (!result.ok) {
        return;
      }
      this.availableCounterPicks = result.value;
    },
    async chooseGame(game: PublisherGameViewModel): Promise<void> {
      await this.getModal().slideForward(() => {
        this.clearPick();
        this.chosenGame = game;
      });
      (this.$refs.selectedGame as HTMLElement | undefined)?.focus();
    },
    async backToGames(): Promise<void> {
      const game = this.chosenGame;
      if (!game) {
        return;
      }

      await this.getModal().slideBack(() => {
        this.chosenGame = null;
      });
      (this.$refs.gamesTable as InstanceType<typeof PossibleCounterPicksTable> | undefined)?.focusGame(game.publisherGameID);
    },
    getModal(): InstanceType<typeof ResponsiveModal> {
      return this.$refs.modal as InstanceType<typeof ResponsiveModal>;
    },
    async draftCounterPick(): Promise<void> {
      const game = this.chosenGame;
      if (!game || !this.canDraftGame) {
        return;
      }

      const request: DraftGameRequest = {
        publisherID: this.requiredUserPublisher.publisherID,
        gameName: game.gameName,
        counterPick: true,
        masterGameID: game.masterGame?.masterGameID,
        allowIneligibleSlot: false
      };

      this.draftResult = null;
      const result = await this.submit.makeRequest(() => leagueClient.draftGame(request), 'Something went wrong when selecting your counter pick.');
      if (!result.ok) {
        await this.showProblem();
        return;
      }

      if (!result.value.success) {
        this.draftResult = result.value;
        await this.showProblem();
        return;
      }

      this.drafted = true;
      this.getModal().hide();
      await this.notifyAction('You have selected ' + game.gameName + ' as a counter pick.');
    },
    // On a phone, the button is near the bottom of the screen and what went wrong would be below it.
    async showProblem(): Promise<void> {
      await this.$nextTick();
      (this.$refs.selectedGame as HTMLElement | undefined)?.scrollIntoView({ block: 'end' });
    },
    clearPick(): void {
      this.submit.reset();
      this.draftResult = null;
      this.drafted = false;
    }
  }
});
</script>

<style scoped>
.selected-game:focus {
  outline: none;
}
</style>
