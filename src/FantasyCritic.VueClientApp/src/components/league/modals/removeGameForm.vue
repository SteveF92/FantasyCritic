<template>
  <responsiveModal id="remove-game-form" ref="modal" title="Remove Publisher Game" no-footer @show="clearData">
    <div class="alert alert-warning">
      Warning! This feature is intended to fix mistakes and other exceptional circumstances. In general, managers should not be removing games from player's rosters.
    </div>
    <form @submit.prevent="removePublisherGame">
      <publisherGameSelects v-model="choice" :disabled="submit.isBusy" @update:model-value="submit.reset()"></publisherGameSelects>
      <b-button type="submit" variant="danger" class="w-100" :disabled="!canRemove">Remove Game</b-button>
    </form>
    <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true" class="mt-3">{{ submit.errorInfo }}</b-alert>
  </responsiveModal>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapActions } from 'pinia';

import { leagueManagerClient, type GameRemoveRequest } from '@/api/clients';
import { useLeagueStore } from '@/store/leagueStore';
import type { PublisherGameChoice } from '@/types/publisherGameChoice';
import ResponsiveModal from '@/components/generic/responsiveModal.vue';
import PublisherGameSelects from '@/components/league/publisherGameSelects.vue';
import { useRequest } from '@/composables/useRequest';

interface RemoveGameFormData {
  choice: PublisherGameChoice;
}

export default defineComponent({
  components: {
    PublisherGameSelects,
    ResponsiveModal
  },
  setup() {
    return { submit: useRequest() };
  },
  data(): RemoveGameFormData {
    return {
      choice: { publisher: null, game: null }
    };
  },
  computed: {
    canRemove(): boolean {
      return !!this.choice.game && !this.submit.isBusy;
    }
  },
  methods: {
    ...mapActions(useLeagueStore, ['notifyAction']),
    async removePublisherGame(): Promise<void> {
      const { publisher, game } = this.choice;
      if (!publisher || !game || !this.canRemove) {
        return;
      }

      const request: GameRemoveRequest = {
        publisherGameID: game.publisherGameID,
        publisherID: publisher.publisherID
      };

      const result = await this.submit.makeRequest(() => leagueManagerClient.removePublisherGame(request), 'Something went wrong when removing the game.');
      if (!result.ok) {
        return;
      }

      (this.$refs.modal as InstanceType<typeof ResponsiveModal> | undefined)?.hide();
      await this.notifyAction(`${game.gameName} removed from ${publisher.publisherName}`);
    },
    clearData(): void {
      this.choice = { publisher: null, game: null };
      this.submit.reset();
    }
  }
});
</script>
