<template>
  <div>
    <h1>Pending Discord Game Updates</h1>
    <b-button variant="info" :to="{ name: 'adminConsole' }">Admin Console</b-button>
  </div>
  <hr />
  <p>These are the messages that are planned to be sent with the next cache refresh. If you don't want one to go out, you can delete it here.</p>
  <b-alert v-if="remove.errorInfo" variant="danger" :model-value="true">{{ remove.errorInfo }}</b-alert>
  <b-alert v-if="load.errorInfo" variant="danger" :model-value="true">{{ load.errorInfo }}</b-alert>

  <div v-if="pendingUpdates">
    <h3>New Games</h3>
    <b-alert v-if="pendingUpdates.newGames.length === 0" variant="info" :model-value="true">No new games pending.</b-alert>
    <div v-else class="table-responsive">
      <table class="table table-sm table-bordered table-striped">
        <thead>
          <tr class="bg-primary">
            <th scope="col" class="game-column">Game</th>
            <th scope="col"></th>
          </tr>
        </thead>
        <tbody>
          <tr v-for="update in pendingUpdates.newGames" :key="update.masterGameUpdateID">
            <td><masterGamePopover :master-game="update.masterGame"></masterGamePopover></td>
            <td class="select-cell">
              <b-button variant="danger" size="sm" :disabled="anyIsBusy" @click="deleteUpdate(update)">Delete</b-button>
            </td>
          </tr>
        </tbody>
      </table>
    </div>

    <h3>Score Updates</h3>
    <b-alert v-if="pendingUpdates.scoreUpdates.length === 0" variant="info" :model-value="true">No score updates pending.</b-alert>
    <div v-else class="table-responsive">
      <table class="table table-sm table-bordered table-striped">
        <thead>
          <tr class="bg-primary">
            <th scope="col" class="game-column">Game</th>
            <th scope="col">Old Score</th>
            <th scope="col">New Score</th>
            <th scope="col"></th>
          </tr>
        </thead>
        <tbody>
          <tr v-for="update in pendingUpdates.scoreUpdates" :key="update.masterGameUpdateID">
            <td><masterGamePopover :master-game="update.masterGame"></masterGamePopover></td>
            <td>{{ formatScore(update.oldCriticScore, 1) }}</td>
            <td>{{ formatScore(update.newCriticScore, 1) }}</td>
            <td class="select-cell">
              <b-button variant="danger" size="sm" :disabled="anyIsBusy" @click="deleteUpdate(update)">Delete</b-button>
            </td>
          </tr>
        </tbody>
      </table>
    </div>

    <h3>Edits</h3>
    <b-alert v-if="pendingUpdates.edits.length === 0" variant="info" :model-value="true">No edits pending.</b-alert>
    <div v-else>
      <div class="table-responsive">
        <table class="table table-sm table-bordered table-striped">
          <thead>
            <tr class="bg-primary">
              <th scope="col" class="game-column">Game</th>
              <th scope="col">Changes</th>
              <th scope="col"></th>
            </tr>
          </thead>
          <tbody>
            <tr v-for="update in pendingUpdates.edits" :key="update.masterGameUpdateID">
              <td><masterGamePopover :master-game="update.masterGame"></masterGamePopover></td>
              <td>
                <ul class="mb-0">
                  <li v-for="(change, index) in update.changes" :key="index">{{ change }}</li>
                </ul>
              </td>
              <td class="select-cell">
                <b-button variant="danger" size="sm" :disabled="anyIsBusy" @click="deleteUpdate(update)">Delete</b-button>
              </td>
            </tr>
          </tbody>
        </table>
      </div>
    </div>
  </div>
</template>

<script lang="ts">
import { defineComponent } from 'vue';

import {
  factCheckerClient,
  type DeletePendingMasterGameUpdateRequest,
  type PendingMasterGameEditViewModel,
  type PendingMasterGameUpdatesViewModel,
  type PendingNewMasterGameViewModel,
  type PendingScoreUpdateViewModel
} from '@/api/clients';
import { useConfirm } from '@/utilities/confirm';
import { formatScore } from '@/utilities/formatters';
import MasterGamePopover from '@/components/shared/masterGamePopover.vue';
import { useRequest } from '@/composables/useRequest';

definePage({
  name: 'pendingMasterGameUpdates',
  meta: {
    title: 'Pending Discord Game Updates',
    adminOnly: true
  }
});

type PendingUpdate = PendingNewMasterGameViewModel | PendingScoreUpdateViewModel | PendingMasterGameEditViewModel;

interface PendingMasterGameUpdatesData {
  pendingUpdates: PendingMasterGameUpdatesViewModel | null;
}

export default defineComponent({
  setup() {
    return { confirm: useConfirm(), load: useRequest(), remove: useRequest() };
  },
  components: {
    MasterGamePopover
  },
  data(): PendingMasterGameUpdatesData {
    return {
      pendingUpdates: null
    };
  },
  computed: {
    anyIsBusy(): boolean {
      return this.load.isBusy || this.remove.isBusy;
    }
  },
  async created() {
    await this.fetchPendingUpdates();
  },
  methods: {
    formatScore,
    async fetchPendingUpdates(): Promise<void> {
      const result = await this.load.makeRequest(() => factCheckerClient.pendingMasterGameUpdates(), 'Could not load the pending updates.');
      if (!result.ok) {
        return;
      }
      this.pendingUpdates = result.value;
    },
    async deleteUpdate(update: PendingUpdate): Promise<void> {
      const confirmed = await this.confirm(`Delete the pending update for ${update.masterGame.gameName}? It will not go to Discord.`, {
        title: 'Delete Pending Update',
        okTitle: 'Delete',
        okVariant: 'danger',
        cancelTitle: 'Cancel'
      });
      if (!confirmed) {
        return;
      }

      const request: DeletePendingMasterGameUpdateRequest = { masterGameUpdateID: update.masterGameUpdateID };

      //The list is refreshed even after a failure: a 400 usually means the update went out while the page was open.
      await this.remove.makeRequest(() => factCheckerClient.deletePendingMasterGameUpdate(request), 'Something went wrong when deleting the update.');
      await this.fetchPendingUpdates();
    }
  }
});
</script>

<style scoped>
.select-cell {
  text-align: center;
}
</style>
