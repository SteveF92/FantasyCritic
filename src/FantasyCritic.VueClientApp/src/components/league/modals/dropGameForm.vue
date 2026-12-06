<template>
  <responsiveModal id="drop-game-form" ref="modal" size="lg" title="Drop a Game" no-footer @show="clearData">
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
    <form v-else @submit.prevent="dropGame">
      <div class="mb-3">
        <label for="game-to-drop" class="form-label">Game</label>
        <b-form-select id="game-to-drop" v-model="gameToDropID" @update:model-value="clearResult">
          <option v-for="publisherGame in droppableGames" :key="publisherGame.publisherGameID" :value="publisherGame.publisherGameID">
            {{ publisherGame.gameName }}
          </option>
        </b-form-select>
      </div>

      <masterGameSummary v-if="gameToDrop?.masterGame" :master-game="gameToDrop.masterGame" hide-image class="mb-3"></masterGameSummary>

      <b-button type="submit" variant="danger" class="w-100" :disabled="!canDropGame">Make Drop Game Request</b-button>
    </form>

    <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true" class="mt-3">{{ submit.errorInfo }}</b-alert>
    <b-alert v-if="dropResult" variant="danger" :model-value="true" class="mt-3">
      <p class="fs-5 mb-2">Error!</p>
      <ul class="mb-0">
        <li v-for="error in dropResult.errors" :key="error">{{ error }}</li>
      </ul>
    </b-alert>
  </responsiveModal>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapActions, mapState } from 'pinia';

import { leagueClient, type DropGameRequestRequest, type DropGameResultViewModel, type PublisherGameViewModel } from '@/api/clients';
import { useLeagueStore } from '@/store/leagueStore';
import ResponsiveModal from '@/components/generic/responsiveModal.vue';
import MasterGameSummary from '@/components/shared/masterGameSummary.vue';
import { useRequest } from '@/composables/useRequest';

interface DropGameFormData {
  gameToDropID: string | null;
  dropResult: DropGameResultViewModel | null;
}

export default defineComponent({
  setup() {
    return { submit: useRequest() };
  },
  components: {
    MasterGameSummary,
    ResponsiveModal
  },
  data(): DropGameFormData {
    return {
      gameToDropID: null,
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
    gameToDrop(): PublisherGameViewModel | undefined {
      return this.droppableGames.find((x) => x.publisherGameID === this.gameToDropID);
    },
    canDropGame(): boolean {
      return !!this.gameToDrop && !this.submit.isBusy;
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
    async dropGame(): Promise<void> {
      const gameToDrop = this.gameToDrop;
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

      (this.$refs.modal as InstanceType<typeof ResponsiveModal>).hide();
      await this.notifyAction(`Drop Request for ${gameToDrop.gameName} was made.`);
    },
    clearData(): void {
      this.gameToDropID = null;
      this.clearResult();
    },
    clearResult(): void {
      this.dropResult = null;
      this.submit.reset();
    }
  }
});
</script>
