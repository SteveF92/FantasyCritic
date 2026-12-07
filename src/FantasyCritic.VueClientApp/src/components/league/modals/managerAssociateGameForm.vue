<template>
  <responsiveModal
    id="manager-associate-game-form"
    ref="modal"
    v-slot="{ isFullScreen }"
    size="lg"
    title="Associate Publisher Game"
    no-footer
    :on-back="chosenGame ? backToGames : null"
    @show="clearData">
    <div v-show="!chosenGame">
      <p>This form allows you to link a game that currently says "Not Linked to Master Game" with the correct master game.</p>
      <publisherGameSelects v-model="choice" @update:model-value="choosePublisherGame"></publisherGameSelects>

      <template v-if="choice.game">
        <gameSearchBox v-model="searchGameName" :busy="search.isBusy" @search="searchGame" />
        <b-alert v-if="search.errorInfo" variant="danger" :model-value="true">{{ search.errorInfo }}</b-alert>
        <loadingSpinner v-if="search.isBusy" />
        <template v-if="possibleMasterGames">
          <possibleMasterGamesTable v-if="possibleMasterGames.length > 0" ref="gamesTable" :possible-games="possibleMasterGames" @update:model-value="chooseGame"></possibleMasterGamesTable>
          <b-alert v-else variant="info" :model-value="true">No games were found.</b-alert>
        </template>
      </template>
    </div>

    <section v-if="chosenGame" ref="selectedGame" tabindex="-1" aria-label="Selected Game" class="selected-game">
      <b-button v-if="!isFullScreen" variant="secondary" class="mb-3" @click="backToGames">Go Back</b-button>
      <masterGameSummary :master-game="chosenGame"></masterGameSummary>

      <form class="mt-3" @submit.prevent="associateGame">
        <managerClaimSubmit :claim="claim" button-text="Associate game"></managerClaimSubmit>
      </form>
    </section>
  </responsiveModal>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapActions, mapState } from 'pinia';

import { leagueClient, leagueManagerClient, type AssociateGameRequest, type MasterGameYearViewModel, type PossibleMasterGameYearViewModel } from '@/api/clients';
import { useLeagueStore } from '@/store/leagueStore';
import type { PublisherGameChoice } from '@/types/publisherGameChoice';
import LoadingSpinner from '@/components/generic/loadingSpinner.vue';
import ResponsiveModal from '@/components/generic/responsiveModal.vue';
import ManagerClaimSubmit from '@/components/league/managerClaimSubmit.vue';
import PossibleMasterGamesTable from '@/components/league/possibleMasterGamesTable.vue';
import PublisherGameSelects from '@/components/league/publisherGameSelects.vue';
import GameSearchBox from '@/components/shared/gameSearchBox.vue';
import MasterGameSummary from '@/components/shared/masterGameSummary.vue';
import { useManagerClaim } from '@/composables/useManagerClaim';
import { useRequest } from '@/composables/useRequest';

interface ManagerAssociateGameFormData {
  // The game to link.
  choice: PublisherGameChoice;
  searchGameName: string;
  // Null until there's been a search.
  possibleMasterGames: PossibleMasterGameYearViewModel[] | null;
  // The master game to link it to.
  chosenGame: MasterGameYearViewModel | null;
}

export default defineComponent({
  setup() {
    return { search: useRequest(), claim: useManagerClaim() };
  },
  components: {
    GameSearchBox,
    LoadingSpinner,
    ManagerClaimSubmit,
    MasterGameSummary,
    PossibleMasterGamesTable,
    PublisherGameSelects,
    ResponsiveModal
  },
  data(): ManagerAssociateGameFormData {
    return {
      choice: { publisher: null, game: null },
      searchGameName: '',
      possibleMasterGames: null,
      chosenGame: null
    };
  },
  computed: {
    ...mapState(useLeagueStore, ['requiredLeagueYear'])
  },
  methods: {
    ...mapActions(useLeagueStore, ['notifyAction']),
    clearData(): void {
      this.choice = { publisher: null, game: null };
      this.chosenGame = null;
      this.choosePublisherGame(this.choice);
      this.claim.reset();
    },
    // The master game usually has the name the unlinked one was given.
    choosePublisherGame(choice: PublisherGameChoice): void {
      this.searchGameName = choice.game?.gameName ?? '';
      this.possibleMasterGames = null;
      this.search.reset();
    },
    async searchGame(): Promise<void> {
      this.possibleMasterGames = null;

      const result = await this.search.makeRequest(
        () => leagueClient.possibleMasterGames(this.searchGameName, this.requiredLeagueYear.year, this.requiredLeagueYear.leagueID),
        'Something went wrong when searching.'
      );
      if (!result.ok) {
        return;
      }

      this.possibleMasterGames = result.value;
    },
    async chooseGame(game: MasterGameYearViewModel): Promise<void> {
      await this.getModal().slideForward(() => {
        this.claim.reset();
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
      (this.$refs.gamesTable as InstanceType<typeof PossibleMasterGamesTable> | undefined)?.focusGame(game.masterGameID);
    },
    getModal(): InstanceType<typeof ResponsiveModal> {
      return this.$refs.modal as InstanceType<typeof ResponsiveModal>;
    },
    async associateGame(): Promise<void> {
      const { publisher, game: publisherGame } = this.choice;
      const masterGame = this.chosenGame;
      if (!publisher || !publisherGame || !masterGame || !this.claim.canSend) {
        return;
      }

      const request: AssociateGameRequest = {
        publisherID: publisher.publisherID,
        publisherGameID: publisherGame.publisherGameID,
        masterGameID: masterGame.masterGameID,
        managerOverride: this.claim.managerOverride
      };

      const associated = await this.claim.send(() => leagueManagerClient.managerAssociateGame(request), 'Something went wrong when associating the game.');
      if (!associated) {
        return;
      }

      this.getModal().hide();
      await this.notifyAction(`${masterGame.gameName} successfully associated.`);
    }
  }
});
</script>

<style scoped>
.selected-game:focus {
  outline: none;
}
</style>
