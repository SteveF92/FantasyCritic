<template>
  <b-modal id="drop-game-form" ref="dropGameFormRef" size="lg" title="Drop a Game" no-footer @show="clearData">
    <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true">{{ submit.errorInfo }}</b-alert>

    <p>
      You can use this form to request to drop a game.
      <br />
      Your league's settings determine how often you can do this.
      <br />
      Drop requests are processed on Saturday Nights. See the FAQ for more info.
    </p>
    <div class="drop-counts">
      <strong>Drops Remaining:</strong>
      <ul>
        <li v-if="requiredUserPublisher.willReleaseDroppableGames !== 0">
          Will Release: {{ dropStatus(requiredUserPublisher.willReleaseGamesDropped, requiredUserPublisher.willReleaseDroppableGames) }}
        </li>
        <li v-if="requiredUserPublisher.willNotReleaseDroppableGames !== 0">
          Will Not Release: {{ dropStatus(requiredUserPublisher.willNotReleaseGamesDropped, requiredUserPublisher.willNotReleaseDroppableGames) }}
        </li>
        <li v-if="requiredUserPublisher.unrestrictedReleaseStatusDroppableGames !== 0">
          Any Unreleased: {{ dropStatus(requiredUserPublisher.unrestrictedReleaseStatusGamesDropped, requiredUserPublisher.unrestrictedReleaseStatusDroppableGames) }}
        </li>
        <li v-if="requiredUserPublisher.superDropsAvailable > 0">Super Drops: {{ requiredUserPublisher.superDropsAvailable }}</li>
      </ul>
    </div>
    <form class="form-horizontal" @submit.prevent="dropGame">
      <div class="form-group">
        <label for="game-to-drop" class="control-label">Game</label>
        <b-form-select id="game-to-drop" v-model="gameToDrop">
          <option v-for="publisherGame in droppableGames" :key="publisherGame.publisherGameID" :value="publisherGame">
            {{ publisherGame.gameName }}
          </option>
        </b-form-select>
      </div>

      <div v-if="gameToDrop">
        <input type="submit" class="btn btn-danger full-width-button" value="Make Drop Game Request" :disabled="submit.isBusy" />
      </div>
      <div v-if="dropResult && !dropResult.success" class="alert alert-danger bid-error">
        <h3 class="alert-heading">Error!</h3>
        <ul>
          <li v-for="error in dropResult.errors" :key="error">{{ error }}</li>
        </ul>
      </div>
    </form>
  </b-modal>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapActions, mapState } from 'pinia';
import type { BModal } from 'bootstrap-vue-next';

import { leagueClient, type DropGameRequestRequest, type DropGameResultViewModel, type PublisherGameViewModel } from '@/api/clients';
import { useLeagueStore } from '@/store/leagueStore';
import { useRequest } from '@/composables/useRequest';

interface DropGameFormData {
  dropResult: DropGameResultViewModel | null;
  gameToDrop: PublisherGameViewModel | null;
}

export default defineComponent({
  setup() {
    return { submit: useRequest() };
  },
  data(): DropGameFormData {
    return {
      dropResult: null,
      gameToDrop: null
    };
  },
  computed: {
    ...mapState(useLeagueStore, ['requiredUserPublisher']),
    droppableGames(): PublisherGameViewModel[] {
      return this.requiredUserPublisher.games.filter((x) => !x.counterPick);
    }
  },
  methods: {
    ...mapActions(useLeagueStore, ['notifyAction']),
    dropStatus(dropped: number, droppable: number): string {
      if (droppable === -1) {
        return '\u221E';
      }
      return String(droppable - dropped);
    },
    async dropGame(): Promise<void> {
      if (!this.gameToDrop) {
        throw new Error('Attempted to drop a game with none selected.');
      }

      const request: DropGameRequestRequest = {
        publisherID: this.requiredUserPublisher.publisherID,
        publisherGameID: this.gameToDrop.publisherGameID
      };

      this.dropResult = null;
      const result = await this.submit.makeRequest(() => leagueClient.makeDropRequest(request), 'Failed to place drop request.');
      if (!result.ok) {
        return;
      }

      if (result.value.success) {
        (this.$refs.dropGameFormRef as InstanceType<typeof BModal> | undefined)?.hide();
        await this.notifyAction('Drop Request for ' + this.gameToDrop.gameName + ' was made.');
        return;
      }

      this.dropResult = result.value;
    },
    clearData(): void {
      this.dropResult = null;
      this.gameToDrop = null;
      this.submit.reset();
    }
  }
});
</script>
