<template>
  <header class="page-header">
    <div>
      <h1>Pending Discord Game Updates</h1>
      <router-link :to="{ name: 'adminConsole' }"><span aria-hidden="true">←</span> Back to Admin Console</router-link>
    </div>
  </header>
  <p>These are the messages that are planned to be sent with the next cache refresh. If you don't want one to go out, you can delete it here.</p>
  <b-alert v-if="remove.errorInfo" variant="danger" :model-value="true">{{ remove.errorInfo }}</b-alert>
  <b-alert v-if="load.errorInfo" variant="danger" :model-value="true">{{ load.errorInfo }}</b-alert>

  <loadingSpinner v-if="!pendingUpdates && load.isBusy"></loadingSpinner>
  <template v-if="pendingUpdates">
    <section>
      <h2>New Games</h2>
      <div v-if="pendingUpdates.newGames.length === 0" class="alert alert-info">No new games pending.</div>
      <div v-else class="table-responsive">
        <table class="table table-sm table-bordered table-striped">
          <thead>
            <tr class="bg-primary">
              <th scope="col">Game</th>
              <th scope="col" class="text-center">Action</th>
            </tr>
          </thead>
          <tbody>
            <tr v-for="update in pendingUpdates.newGames" :key="update.masterGameUpdateID">
              <td><masterGamePopover :master-game="update.masterGame"></masterGamePopover></td>
              <td class="text-center">
                <b-button variant="danger" size="sm" class="position-relative" :disabled="anyIsBusy" @click="deleteUpdate(update)">
                  Delete
                  <span class="visually-hidden">{{ update.masterGame.gameName }}</span>
                </b-button>
              </td>
            </tr>
          </tbody>
        </table>
      </div>
    </section>

    <section>
      <h2>Score Updates</h2>
      <div v-if="pendingUpdates.scoreUpdates.length === 0" class="alert alert-info">No score updates pending.</div>
      <div v-else class="table-responsive">
        <table class="table table-sm table-bordered table-striped">
          <thead>
            <tr class="bg-primary">
              <th scope="col">Game</th>
              <th scope="col">Old Score</th>
              <th scope="col">New Score</th>
              <th scope="col" class="text-center">Action</th>
            </tr>
          </thead>
          <tbody>
            <tr v-for="update in pendingUpdates.scoreUpdates" :key="update.masterGameUpdateID">
              <td><masterGamePopover :master-game="update.masterGame"></masterGamePopover></td>
              <td>{{ formatScore(update.oldCriticScore, 1) }}</td>
              <td>{{ formatScore(update.newCriticScore, 1) }}</td>
              <td class="text-center">
                <b-button variant="danger" size="sm" class="position-relative" :disabled="anyIsBusy" @click="deleteUpdate(update)">
                  Delete
                  <span class="visually-hidden">{{ update.masterGame.gameName }}</span>
                </b-button>
              </td>
            </tr>
          </tbody>
        </table>
      </div>
    </section>

    <section>
      <h2>Edits</h2>
      <div v-if="pendingUpdates.edits.length === 0" class="alert alert-info">No edits pending.</div>
      <div v-else class="table-responsive">
        <table class="table table-sm table-bordered table-striped">
          <thead>
            <tr class="bg-primary">
              <th scope="col">Game</th>
              <th scope="col">Changes</th>
              <th scope="col" class="text-center">Action</th>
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
              <td class="text-center">
                <b-button variant="danger" size="sm" class="position-relative" :disabled="anyIsBusy" @click="deleteUpdate(update)">
                  Delete
                  <span class="visually-hidden">{{ update.masterGame.gameName }}</span>
                </b-button>
              </td>
            </tr>
          </tbody>
        </table>
      </div>
    </section>
  </template>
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
import LoadingSpinner from '@/components/generic/loadingSpinner.vue';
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
    LoadingSpinner,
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
