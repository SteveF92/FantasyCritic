<template>
  <responsiveModal id="super-drop-game-form" ref="modal" v-slot="{ isFullScreen }" size="lg" title="Super Drop a Game" no-footer :on-back="onBack" @show="clearData">
    <div v-show="!chosenGame">
      <div class="alert alert-info">
        <p>Super drops work differently from normal drops. You can drop any game you wish, and drops happen immediately, rather than having to wait until Saturday.</p>
        <p class="mb-0">
          <template v-if="requiredUserPublisher.superDropsAvailable > 1">You currently have {{ requiredUserPublisher.superDropsAvailable }} super drops.</template>
          <template v-else-if="requiredUserPublisher.superDropsAvailable === 1">You currently have 1 super drop.</template>
          <template v-else>You do not currently have any super drops.</template>
        </p>
      </div>

      <template v-if="requiredUserPublisher.superDropsAvailable > 0">
        <div v-if="requiredUserPublisher.games.length === 0" class="alert alert-info">No games were found.</div>
        <droppableGamesTable v-else ref="gamesTable" :games="requiredUserPublisher.games" @select="chooseGame"></droppableGamesTable>
      </template>
    </div>

    <section v-if="chosenGame" ref="selectedGame" tabindex="-1" aria-label="Selected Game" class="selected-game">
      <b-button v-if="!isFullScreen" variant="secondary" class="mb-3" @click="backToGames">Go Back</b-button>
      <masterGameSummary v-if="chosenGame.masterGame" :master-game="chosenGame.masterGame"></masterGameSummary>
      <h4 v-else class="text-center">{{ chosenGame.gameName }}</h4>
      <p v-if="chosenGame.counterPick" class="mt-3 mb-0 text-center">Counter Pick</p>
      <b-button variant="danger" class="w-100 mt-3" :disabled="!canDropGame" @click="confirmDrop">Super Drop Game</b-button>

      <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true" class="mt-3">{{ submit.errorInfo }}</b-alert>
      <b-alert v-if="dropResult" variant="danger" :model-value="true" class="mt-3">
        <p class="fs-5 mb-2">Error!</p>
        <ul class="mb-0">
          <li v-for="error in dropResult.errors" :key="error">{{ error }}</li>
        </ul>
      </b-alert>
    </section>

    <b-modal id="confirm-super-drop-modal" v-model="confirmingDrop" aria-labelledby="confirm-super-drop-question" @ok="dropGame">
      <p id="confirm-super-drop-question">
        Are you absolutely sure you want to use a super drop on
        <!-- prettier-ignore -->
        <strong>{{ chosenGame?.gameName }}</strong
        >? The game will immediately be dropped.
        <template v-if="requiredUserPublisher.superDropsAvailable > 1">You currently have {{ requiredUserPublisher.superDropsAvailable }} super drops to use.</template>
        <template v-else-if="requiredUserPublisher.superDropsAvailable === 1">This would use the only super drop you have available right now.</template>
      </p>
    </b-modal>
  </responsiveModal>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapActions, mapState } from 'pinia';

import { leagueClient, type DropGameRequestRequest, type DropGameResultViewModel, type PublisherGameViewModel } from '@/api/clients';
import { useLeagueStore } from '@/store/leagueStore';
import ResponsiveModal from '@/components/generic/responsiveModal.vue';
import DroppableGamesTable from '@/components/league/droppableGamesTable.vue';
import MasterGameSummary from '@/components/shared/masterGameSummary.vue';
import type { ModalBackHandler } from '@/composables/useModalBack';
import { useRequest } from '@/composables/useRequest';

interface SuperDropGameFormData {
  chosenGame: PublisherGameViewModel | null;
  confirmingDrop: boolean;
  dropResult: DropGameResultViewModel | null;
}

export default defineComponent({
  setup() {
    return { submit: useRequest() };
  },
  components: {
    DroppableGamesTable,
    MasterGameSummary,
    ResponsiveModal
  },
  data(): SuperDropGameFormData {
    return {
      chosenGame: null,
      confirmingDrop: false,
      dropResult: null
    };
  },
  computed: {
    ...mapState(useLeagueStore, ['requiredUserPublisher']),
    // What Back does on a phone, besides closing the modal.
    onBack(): ModalBackHandler | null {
      if (this.confirmingDrop) {
        return this.closeConfirmation;
      }
      return this.chosenGame ? this.backToGames : null;
    },
    canDropGame(): boolean {
      return this.requiredUserPublisher.superDropsAvailable > 0 && !this.submit.isBusy;
    }
  },
  methods: {
    ...mapActions(useLeagueStore, ['notifyAction']),
    async chooseGame(game: PublisherGameViewModel): Promise<void> {
      await this.getModal().slideForward(() => {
        this.clearResult();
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
      (this.$refs.gamesTable as InstanceType<typeof DroppableGamesTable> | undefined)?.focusGame(game);
    },
    getModal(): InstanceType<typeof ResponsiveModal> {
      return this.$refs.modal as InstanceType<typeof ResponsiveModal>;
    },
    confirmDrop(): void {
      if (this.canDropGame) {
        this.confirmingDrop = true;
      }
    },
    closeConfirmation(): void {
      this.confirmingDrop = false;
    },
    async dropGame(): Promise<void> {
      const gameToDrop = this.chosenGame;
      if (!gameToDrop || !this.canDropGame) {
        return;
      }

      const request: DropGameRequestRequest = {
        publisherID: this.requiredUserPublisher.publisherID,
        publisherGameID: gameToDrop.publisherGameID
      };

      this.dropResult = null;
      const result = await this.submit.makeRequest(() => leagueClient.useSuperDrop(request), 'Failed to use super drop.');
      if (!result.ok) {
        return;
      }

      if (!result.value.success) {
        this.dropResult = result.value;
        return;
      }

      this.getModal().hide();
      await this.notifyAction(`${gameToDrop.gameName} has been super dropped.`);
    },
    clearData(): void {
      this.chosenGame = null;
      this.clearResult();
    },
    clearResult(): void {
      this.dropResult = null;
      this.submit.reset();
    }
  }
});
</script>

<style scoped>
.selected-game:focus {
  outline: none;
}
</style>
