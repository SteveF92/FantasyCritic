<template>
  <responsiveModal
    id="player-draft-game-form"
    ref="modal"
    v-slot="{ isFullScreen }"
    size="lg"
    title="Select Draft Game"
    no-footer
    :on-back="chosenGame || enteringUnlistedGame ? backToGames : null"
    @show="initialize">
    <leagueGameSearch v-show="!chosenGame && !enteringUnlistedGame" ref="gameSearch" my-watchlist @select="chooseGame">
      <template #after-results="{ searchedName, anyFound }">
        <div class="button-row mt-3">
          <span v-if="anyFound">Don't see the game you are looking for?</span>
          <b-button id="player-draft-select-unlisted" variant="secondary" @click="chooseUnlistedGame(searchedName)">Select unlisted game</b-button>
        </div>
      </template>
    </leagueGameSearch>

    <section v-if="chosenGame || enteringUnlistedGame" ref="selectedGame" tabindex="-1" aria-label="Selected Game" class="selected-game">
      <b-button v-if="!isFullScreen" variant="secondary" class="mb-3" @click="backToGames">Go Back</b-button>
      <masterGameSummary v-if="chosenGame" :master-game="chosenGame"></masterGameSummary>

      <form :class="{ 'mt-3': chosenGame }" @submit.prevent="draftGame">
        <div v-if="enteringUnlistedGame" class="mb-3">
          <label for="player-draft-unlisted-name" class="form-label">Custom Game Name</label>
          <input id="player-draft-unlisted-name" ref="unlistedName" v-model="unlistedGameName" type="text" maxlength="150" class="form-control" aria-describedby="player-draft-unlisted-hint" />
          <div id="player-draft-unlisted-hint" class="mt-2">
            <p class="mb-1">Enter the full name of the game you want.</p>
            <p class="mb-0">{{ isManager ? 'You as league manager' : 'Your league manager' }} can link this custom game with a "master game" later.</p>
          </div>
        </div>

        <!-- Above the button, since it has a question to answer before drafting the game. -->
        <template v-if="draftResult?.noEligibleSpaceError">
          <b-alert variant="warning" :model-value="true">
            <p class="fs-5 mb-2">Warning!</p>
            <ul class="mb-0">
              <li v-for="error in draftResult.errors" :key="error">{{ error }}</li>
            </ul>
            <p class="mt-2 mb-0">This game is going to end up in an ineligible slot.</p>
          </b-alert>
          <b-form-checkbox v-model="allowIneligibleSlot" class="mb-3">Do you want to draft this game anyway?</b-form-checkbox>
        </template>

        <b-button type="submit" variant="primary" class="w-100" :disabled="!canDraftGame">Draft Game</b-button>
      </form>

      <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true" class="mt-3">{{ submit.errorInfo }}</b-alert>
      <b-alert v-if="draftResult && !draftResult.noEligibleSpaceError" :variant="draftResult.showAsWarning ? 'warning' : 'danger'" :model-value="true" class="mt-3">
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

import { leagueClient, type DraftGameRequest, type MasterGameYearViewModel, type PlayerClaimResultViewModel } from '@/api/clients';
import { useLeagueStore } from '@/store/leagueStore';
import ResponsiveModal from '@/components/generic/responsiveModal.vue';
import LeagueGameSearch from '@/components/league/leagueGameSearch.vue';
import MasterGameSummary from '@/components/shared/masterGameSummary.vue';
import { useRequest } from '@/composables/useRequest';

interface PlayerDraftGameFormData {
  // One or the other once there's a game to draft, on the form's second step.
  chosenGame: MasterGameYearViewModel | null;
  enteringUnlistedGame: boolean;
  unlistedGameName: string;
  allowIneligibleSlot: boolean;
  // What was wrong with the pick.
  draftResult: PlayerClaimResultViewModel | null;
  // So a second click as the modal closes doesn't try to draft it again.
  drafted: boolean;
}

export default defineComponent({
  setup() {
    return { submit: useRequest() };
  },
  components: {
    LeagueGameSearch,
    MasterGameSummary,
    ResponsiveModal
  },
  data(): PlayerDraftGameFormData {
    return {
      chosenGame: null,
      enteringUnlistedGame: false,
      unlistedGameName: '',
      allowIneligibleSlot: false,
      draftResult: null,
      drafted: false
    };
  },
  computed: {
    ...mapState(useLeagueStore, ['requiredUserPublisher', 'isManager']),
    gameName(): string {
      return this.chosenGame?.gameName ?? this.unlistedGameName.trim();
    },
    canDraftGame(): boolean {
      const ineligibleSlotAllowed = !this.draftResult?.noEligibleSpaceError || this.allowIneligibleSlot;
      return this.gameName.length > 0 && ineligibleSlotAllowed && !this.submit.isBusy && !this.drafted;
    }
  },
  methods: {
    ...mapActions(useLeagueStore, ['notifyAction']),
    async initialize(): Promise<void> {
      this.chosenGame = null;
      this.enteringUnlistedGame = false;
      this.clearPick();
      await this.getGameSearch().start();
    },
    async chooseGame(game: MasterGameYearViewModel): Promise<void> {
      await this.getModal().slideForward(() => {
        this.clearPick();
        this.chosenGame = game;
      });
      (this.$refs.selectedGame as HTMLElement | undefined)?.focus();
    },
    async chooseUnlistedGame(searchedName: string): Promise<void> {
      await this.getModal().slideForward(() => {
        this.clearPick();
        this.unlistedGameName = searchedName;
        this.enteringUnlistedGame = true;
      });
      (this.$refs.unlistedName as HTMLInputElement | undefined)?.focus();
    },
    async backToGames(): Promise<void> {
      const game = this.chosenGame;
      await this.getModal().slideBack(() => {
        this.chosenGame = null;
        this.enteringUnlistedGame = false;
      });

      if (game) {
        this.getGameSearch().focusGame(game.masterGameID);
      } else {
        document.getElementById('player-draft-select-unlisted')?.focus();
      }
    },
    getGameSearch(): InstanceType<typeof LeagueGameSearch> {
      return this.$refs.gameSearch as InstanceType<typeof LeagueGameSearch>;
    },
    getModal(): InstanceType<typeof ResponsiveModal> {
      return this.$refs.modal as InstanceType<typeof ResponsiveModal>;
    },
    async draftGame(): Promise<void> {
      if (!this.canDraftGame) {
        return;
      }

      const request: DraftGameRequest = {
        publisherID: this.requiredUserPublisher.publisherID,
        gameName: this.gameName,
        counterPick: false,
        masterGameID: this.chosenGame?.masterGameID,
        allowIneligibleSlot: this.allowIneligibleSlot
      };

      // The question about an ineligible slot stays up, with its answer, until there's a result.
      if (!this.draftResult?.noEligibleSpaceError) {
        this.draftResult = null;
      }
      const result = await this.submit.makeRequest(() => leagueClient.draftGame(request), 'Failed to draft game.');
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
      await this.notifyAction('You have drafted: ' + request.gameName);
    },
    // On a phone, the button is near the bottom of the screen and what went wrong would be below it.
    async showProblem(): Promise<void> {
      await this.$nextTick();
      (this.$refs.selectedGame as HTMLElement | undefined)?.scrollIntoView({ block: 'end' });
    },
    clearPick(): void {
      this.submit.reset();
      this.unlistedGameName = '';
      this.allowIneligibleSlot = false;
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
