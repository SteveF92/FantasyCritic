<template>
  <responsiveModal
    id="manager-draft-counter-pick-form"
    ref="modal"
    v-slot="{ isFullScreen }"
    size="lg"
    title="Select Counter Pick"
    no-footer
    :on-back="chosenGame ? backToGames : null"
    @show="initialize">
    <div v-show="!chosenGame">
      <p v-if="publisher">
        Select the next counter pick for publisher:
        <strong>{{ publisher.publisherName }} (Display Name: {{ publisher.playerName }})</strong>
      </p>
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

    <section v-if="publisher && chosenGame" ref="selectedGame" tabindex="-1" aria-label="Selected Game" class="selected-game">
      <b-button v-if="!isFullScreen" variant="secondary" class="mb-3" @click="backToGames">Go Back</b-button>
      <masterGameSummary v-if="chosenGame.masterGame" :master-game="chosenGame.masterGame"></masterGameSummary>
      <h4 v-else class="text-center">{{ chosenGame.gameName }}</h4>
      <p v-if="chosenGame.publisherName" class="mt-3 mb-0 text-center">Currently owned by {{ chosenGame.publisherName }}</p>

      <form class="mt-3" @submit.prevent="draftCounterPick">
        <p class="text-center">
          Select the next counter pick for publisher:
          <strong>{{ publisher.publisherName }} (Display Name: {{ publisher.playerName }})</strong>
        </p>
        <managerClaimSubmit :claim="claim" button-text="Select Game as Counter Pick" ineligible-slot-question="Do you want to draft this game anyway?"></managerClaimSubmit>
      </form>
    </section>
  </responsiveModal>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapActions, mapState } from 'pinia';

import { leagueClient, leagueManagerClient, type ManagerDraftGameRequest, type PublisherGameViewModel, type PublisherViewModel } from '@/api/clients';
import { useLeagueStore } from '@/store/leagueStore';
import LoadingSpinner from '@/components/generic/loadingSpinner.vue';
import ResponsiveModal from '@/components/generic/responsiveModal.vue';
import ManagerClaimSubmit from '@/components/league/managerClaimSubmit.vue';
import PossibleCounterPicksTable from '@/components/league/possibleCounterPicksTable.vue';
import MasterGameSummary from '@/components/shared/masterGameSummary.vue';
import { useManagerClaim } from '@/composables/useManagerClaim';
import { useRequest } from '@/composables/useRequest';

interface ManagerDraftCounterPickFormData {
  // Who was next when the modal opened. If they pick for themselves while it's open, the server refuses this one, rather
  // than give it to whoever is next then.
  publisher: PublisherViewModel | null;
  // Null until they've loaded.
  availableCounterPicks: PublisherGameViewModel[] | null;
  chosenGame: PublisherGameViewModel | null;
}

export default defineComponent({
  setup() {
    return { load: useRequest(), claim: useManagerClaim() };
  },
  components: {
    LoadingSpinner,
    ManagerClaimSubmit,
    MasterGameSummary,
    PossibleCounterPicksTable,
    ResponsiveModal
  },
  data(): ManagerDraftCounterPickFormData {
    return {
      publisher: null,
      availableCounterPicks: null,
      chosenGame: null
    };
  },
  computed: {
    ...mapState(useLeagueStore, ['nextPublisherUp'])
  },
  methods: {
    ...mapActions(useLeagueStore, ['notifyAction']),
    async initialize(): Promise<void> {
      const publisher = this.nextPublisherUp;
      this.publisher = publisher;
      this.chosenGame = null;
      this.availableCounterPicks = null;
      this.claim.reset();
      if (!publisher) {
        return;
      }

      const result = await this.load.makeRequest(() => leagueClient.possibleCounterPicks(publisher.publisherID), 'Failed to load counter picks.');
      if (!result.ok) {
        return;
      }
      this.availableCounterPicks = result.value;
    },
    async chooseGame(game: PublisherGameViewModel): Promise<void> {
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
      (this.$refs.gamesTable as InstanceType<typeof PossibleCounterPicksTable> | undefined)?.focusGame(game.publisherGameID);
    },
    getModal(): InstanceType<typeof ResponsiveModal> {
      return this.$refs.modal as InstanceType<typeof ResponsiveModal>;
    },
    async draftCounterPick(): Promise<void> {
      const publisher = this.publisher;
      const game = this.chosenGame;
      if (!publisher || !game || !this.claim.canSend) {
        return;
      }

      const request: ManagerDraftGameRequest = {
        publisherID: publisher.publisherID,
        gameName: game.gameName,
        counterPick: true,
        masterGameID: game.masterGame?.masterGameID,
        managerOverride: this.claim.managerOverride,
        allowIneligibleSlot: this.claim.allowIneligibleSlot
      };

      const drafted = await this.claim.send(() => leagueManagerClient.managerDraftGame(request), 'Something went wrong when selecting the counter pick.');
      if (!drafted) {
        return;
      }

      this.getModal().hide();
      await this.notifyAction(`${game.gameName} selected as a counter pick by ${publisher.publisherName}`);
    }
  }
});
</script>

<style scoped>
.selected-game:focus {
  outline: none;
}
</style>
