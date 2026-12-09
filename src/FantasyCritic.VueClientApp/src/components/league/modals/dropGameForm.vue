<template>
  <responsiveModal id="drop-game-form" ref="modal" v-slot="{ isFullScreen }" size="lg" title="Drop a Game" no-footer :on-back="chosenGame ? backToGames : null" @show="clearData">
    <div v-show="!chosenGame">
      <p>You can use this form to request to drop a game. Your league's settings determine how often you can do this. Drop requests are processed on Saturday Nights. See the FAQ for more info.</p>

      <p class="mb-1 fw-bold">Drops Remaining:</p>
      <dl class="label-value-list ps-3">
        <div v-if="requiredUserPublisher.willReleaseDroppableGames !== 0">
          <dt>Will Release:</dt>
          <dd>{{ dropStatus(requiredUserPublisher.willReleaseGamesDropped, requiredUserPublisher.willReleaseDroppableGames) }}</dd>
        </div>
        <div v-if="requiredUserPublisher.willNotReleaseDroppableGames !== 0">
          <dt>Will Not Release:</dt>
          <dd>{{ dropStatus(requiredUserPublisher.willNotReleaseGamesDropped, requiredUserPublisher.willNotReleaseDroppableGames) }}</dd>
        </div>
        <div v-if="requiredUserPublisher.unrestrictedReleaseStatusDroppableGames !== 0">
          <dt>Any Unreleased:</dt>
          <dd>{{ dropStatus(requiredUserPublisher.unrestrictedReleaseStatusGamesDropped, requiredUserPublisher.unrestrictedReleaseStatusDroppableGames) }}</dd>
        </div>
        <div v-if="requiredUserPublisher.superDropsAvailable > 0">
          <dt>Super Drops:</dt>
          <dd>{{ requiredUserPublisher.superDropsAvailable }}</dd>
        </div>
      </dl>

      <div v-if="droppableGames.length === 0" class="alert alert-info">No games were found.</div>
      <droppableGamesTable v-else ref="gamesTable" :games="droppableGames" @select="chooseGame"></droppableGamesTable>
    </div>

    <section v-if="chosenGame" ref="selectedGame" tabindex="-1" aria-label="Selected Game" class="selected-game">
      <b-button v-if="!isFullScreen" variant="secondary" class="mb-3" @click="backToGames">Go Back</b-button>
      <masterGameSummary v-if="chosenGame.masterGame" :master-game="chosenGame.masterGame"></masterGameSummary>
      <h4 v-else class="text-center">{{ chosenGame.gameName }}</h4>
      <b-button variant="danger" class="w-100 mt-3" :disabled="!canDropGame" @click="dropGame">Make Drop Game Request</b-button>

      <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true" class="mt-3">{{ submit.errorInfo }}</b-alert>
      <b-alert v-if="dropResult" variant="danger" :model-value="true" class="mt-3">
        <p class="fs-5 mb-2">Error!</p>
        <ul class="mb-0">
          <li v-for="error in dropResult.errors" :key="error">{{ error }}</li>
        </ul>
      </b-alert>
    </section>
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
import { useRequest } from '@/composables/useRequest';

interface DropGameFormData {
  chosenGame: PublisherGameViewModel | null;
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
  data(): DropGameFormData {
    return {
      chosenGame: null,
      dropResult: null
    };
  },
  computed: {
    ...mapState(useLeagueStore, ['requiredUserPublisher', 'currentDrops']),
    // Not the ones with a drop request already: the server refuses a second.
    droppableGames(): PublisherGameViewModel[] {
      const pendingDropIDs = this.currentDrops.map((x) => x.masterGame.masterGameID);
      return this.requiredUserPublisher.games.filter((x) => !x.counterPick && !(x.masterGame && pendingDropIDs.includes(x.masterGame.masterGameID)));
    },
    canDropGame(): boolean {
      return !this.submit.isBusy;
    }
  },
  methods: {
    ...mapActions(useLeagueStore, ['notifyAction']),
    dropStatus(dropped: number, droppable: number): string {
      if (droppable === -1) {
        return '∞';
      }
      return String(droppable - dropped);
    },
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
      const result = await this.submit.makeRequest(() => leagueClient.makeDropRequest(request), 'Failed to place drop request.');
      if (!result.ok) {
        return;
      }

      if (!result.value.success) {
        this.dropResult = result.value;
        return;
      }

      this.getModal().hide();
      await this.notifyAction(`Drop Request for ${gameToDrop.gameName} was made.`);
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
