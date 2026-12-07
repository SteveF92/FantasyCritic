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

      <masterGameNameSearch v-show="choice.game" ref="gameSearch" @select="chooseGame"></masterGameNameSearch>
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
import { mapActions } from 'pinia';

import { leagueManagerClient, type AssociateGameRequest, type MasterGameYearViewModel } from '@/api/clients';
import { useLeagueStore } from '@/store/leagueStore';
import type { PublisherGameChoice } from '@/types/publisherGameChoice';
import ResponsiveModal from '@/components/generic/responsiveModal.vue';
import ManagerClaimSubmit from '@/components/league/managerClaimSubmit.vue';
import MasterGameNameSearch from '@/components/league/masterGameNameSearch.vue';
import PublisherGameSelects from '@/components/league/publisherGameSelects.vue';
import MasterGameSummary from '@/components/shared/masterGameSummary.vue';
import { useManagerClaim } from '@/composables/useManagerClaim';

interface ManagerAssociateGameFormData {
  // The game to link.
  choice: PublisherGameChoice;
  // The master game to link it to.
  chosenGame: MasterGameYearViewModel | null;
}

export default defineComponent({
  setup() {
    return { claim: useManagerClaim() };
  },
  components: {
    ManagerClaimSubmit,
    MasterGameNameSearch,
    MasterGameSummary,
    PublisherGameSelects,
    ResponsiveModal
  },
  data(): ManagerAssociateGameFormData {
    return {
      choice: { publisher: null, game: null },
      chosenGame: null
    };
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
      this.getGameSearch().start(choice.game?.gameName);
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
      this.getGameSearch().focusGame(game.masterGameID);
    },
    getGameSearch(): InstanceType<typeof MasterGameNameSearch> {
      return this.$refs.gameSearch as InstanceType<typeof MasterGameNameSearch>;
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
