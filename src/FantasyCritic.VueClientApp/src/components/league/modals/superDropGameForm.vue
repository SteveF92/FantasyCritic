<template>
  <b-modal id="super-drop-game-form" ref="superDropGameFormRef" size="lg" title="Super Drop a Game" no-footer @show="clearData">
    <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true">{{ submit.errorInfo }}</b-alert>

    <div class="alert alert-info">
      Super drops work differently from normal drops. You can drop any game you wish, and drops happen immediately, rather than having to wait until Saturday.
      <br />
      <br />
      <template v-if="requiredUserPublisher.superDropsAvailable > 1">You currently have {{ requiredUserPublisher.superDropsAvailable }} super drops.</template>
      <template v-if="requiredUserPublisher.superDropsAvailable === 1">You currently have 1 super drop.</template>
      <template v-if="!requiredUserPublisher.superDropsAvailable">You do not currently have any super drops.</template>
    </div>
    <form class="form-horizontal" @submit.prevent="dropGame">
      <div class="form-group">
        <label for="game-to-super-drop" class="control-label">Game</label>
        <b-form-select id="game-to-super-drop" v-model="gameToDrop">
          <option v-for="publisherGame in requiredUserPublisher.games" :key="publisherGame.publisherGameID" :value="publisherGame">
            {{ publisherGame.gameName }}
          </option>
        </b-form-select>
      </div>

      <div v-if="gameToDrop">
        <input type="submit" class="btn btn-danger full-width-button" value="Super Drop Game" :disabled="submit.isBusy" />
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

interface SuperDropGameFormData {
  dropResult: DropGameResultViewModel | null;
  gameToDrop: PublisherGameViewModel | null;
}

export default defineComponent({
  setup() {
    return { submit: useRequest() };
  },
  data(): SuperDropGameFormData {
    return {
      dropResult: null,
      gameToDrop: null
    };
  },
  computed: {
    ...mapState(useLeagueStore, ['requiredUserPublisher'])
  },
  methods: {
    ...mapActions(useLeagueStore, ['notifyAction']),
    async dropGame(): Promise<void> {
      if (!this.gameToDrop) {
        throw new Error('Attempted to drop a game with none selected.');
      }

      const request: DropGameRequestRequest = {
        publisherID: this.requiredUserPublisher.publisherID,
        publisherGameID: this.gameToDrop.publisherGameID
      };

      this.dropResult = null;
      const result = await this.submit.makeRequest(() => leagueClient.useSuperDrop(request), 'Failed to use super drop.');
      if (!result.ok) {
        return;
      }

      if (result.value.success) {
        (this.$refs.superDropGameFormRef as InstanceType<typeof BModal> | undefined)?.hide();
        await this.notifyAction(this.gameToDrop.gameName + ' has been super dropped.');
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
