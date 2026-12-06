<template>
  <responsiveModal id="super-drop-game-form" ref="modal" size="lg" title="Super Drop a Game" no-footer :on-back="onBack" @show="clearData">
    <div class="alert alert-info">
      <p>Super drops work differently from normal drops. You can drop any game you wish, and drops happen immediately, rather than having to wait until Saturday.</p>
      <p class="mb-0">
        <template v-if="requiredUserPublisher.superDropsAvailable > 1">You currently have {{ requiredUserPublisher.superDropsAvailable }} super drops.</template>
        <template v-else-if="requiredUserPublisher.superDropsAvailable === 1">You currently have 1 super drop.</template>
        <template v-else>You do not currently have any super drops.</template>
      </p>
    </div>

    <div v-if="requiredUserPublisher.games.length === 0" class="alert alert-info">No games were found.</div>
    <form v-else @submit.prevent="confirmDrop">
      <div class="mb-3">
        <label for="game-to-super-drop" class="form-label">Game</label>
        <b-form-select id="game-to-super-drop" v-model="gameToDropID" @update:model-value="clearResult">
          <option v-for="publisherGame in requiredUserPublisher.games" :key="publisherGame.publisherGameID" :value="publisherGame.publisherGameID">
            {{ publisherGame.counterPick ? `${publisherGame.gameName} (Counter Pick)` : publisherGame.gameName }}
          </option>
        </b-form-select>
      </div>

      <masterGameSummary v-if="gameToDrop?.masterGame" :master-game="gameToDrop.masterGame" hide-image class="mb-3"></masterGameSummary>

      <b-button type="submit" variant="danger" class="w-100" :disabled="!canDropGame">Super Drop Game</b-button>
    </form>

    <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true" class="mt-3">{{ submit.errorInfo }}</b-alert>
    <b-alert v-if="dropResult" variant="danger" :model-value="true" class="mt-3">
      <p class="fs-5 mb-2">Error!</p>
      <ul class="mb-0">
        <li v-for="error in dropResult.errors" :key="error">{{ error }}</li>
      </ul>
    </b-alert>

    <b-modal id="confirm-super-drop-modal" v-model="confirmingDrop" aria-labelledby="confirm-super-drop-question" @ok="dropGame">
      <p id="confirm-super-drop-question">
        Are you absolutely sure you want to use a super drop on
        <!-- prettier-ignore -->
        <strong>{{ gameToDrop?.gameName }}</strong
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
import MasterGameSummary from '@/components/shared/masterGameSummary.vue';
import type { ModalBackHandler } from '@/composables/useModalBack';
import { useRequest } from '@/composables/useRequest';

interface SuperDropGameFormData {
  gameToDropID: string | null;
  confirmingDrop: boolean;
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
  data(): SuperDropGameFormData {
    return {
      gameToDropID: null,
      confirmingDrop: false,
      dropResult: null
    };
  },
  computed: {
    ...mapState(useLeagueStore, ['requiredUserPublisher']),
    gameToDrop(): PublisherGameViewModel | undefined {
      return this.requiredUserPublisher.games.find((x) => x.publisherGameID === this.gameToDropID);
    },
    // What Back does on a phone, besides closing the modal.
    onBack(): ModalBackHandler | null {
      return this.confirmingDrop ? this.closeConfirmation : null;
    },
    canDropGame(): boolean {
      return !!this.gameToDrop && this.requiredUserPublisher.superDropsAvailable > 0 && !this.submit.isBusy;
    }
  },
  methods: {
    ...mapActions(useLeagueStore, ['notifyAction']),
    confirmDrop(): void {
      if (this.canDropGame) {
        this.confirmingDrop = true;
      }
    },
    closeConfirmation(): void {
      this.confirmingDrop = false;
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
      const result = await this.submit.makeRequest(() => leagueClient.useSuperDrop(request), 'Failed to use super drop.');
      if (!result.ok) {
        return;
      }

      if (!result.value.success) {
        this.dropResult = result.value;
        return;
      }

      (this.$refs.modal as InstanceType<typeof ResponsiveModal>).hide();
      await this.notifyAction(`${gameToDrop.gameName} has been super dropped.`);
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
