<template>
  <responsiveModal id="current-drops-form" title="Pending Drop Requests" no-footer :on-back="confirmingCancel ? closeCancelConfirmation : null" @show="initialize">
    <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true">{{ submit.errorInfo }}</b-alert>
    <div v-if="currentDrops.length === 0" class="alert alert-info">You do not have any pending drops.</div>

    <table v-else class="table table-bordered">
      <thead>
        <tr class="bg-primary">
          <th scope="col" class="w-100">Game</th>
          <th scope="col">Action</th>
        </tr>
      </thead>
      <tbody>
        <tr v-for="drop in currentDrops" :key="drop.dropRequestID">
          <td>
            <masterGamePopover :master-game="drop.masterGame"></masterGamePopover>
          </td>
          <td>
            <b-button variant="danger" size="sm" class="position-relative" :disabled="submit.isBusy" @click="confirmCancelDrop(drop)">
              Cancel
              <span class="visually-hidden">{{ drop.masterGame.gameName }}</span>
            </b-button>
          </td>
        </tr>
      </tbody>
    </table>

    <b-modal id="confirm-cancel-drop-modal" v-model="confirmingCancel" aria-labelledby="confirm-cancel-drop-question" @ok="cancelDrop">
      <!-- prettier-ignore -->
      <p id="confirm-cancel-drop-question">
        Are you sure you want to cancel your drop for
        <strong>{{ dropToCancel?.masterGame.gameName }}</strong>?
      </p>
    </b-modal>
  </responsiveModal>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapActions, mapState } from 'pinia';

import { leagueClient, type DropGameRequestDeleteRequest, type DropGameRequestViewModel } from '@/api/clients';
import { useLeagueStore } from '@/store/leagueStore';
import ResponsiveModal from '@/components/generic/responsiveModal.vue';
import MasterGamePopover from '@/components/shared/masterGamePopover.vue';
import { useRequest } from '@/composables/useRequest';

interface CurrentDropsFormData {
  dropToCancel: DropGameRequestViewModel | null;
  confirmingCancel: boolean;
}

export default defineComponent({
  setup() {
    return { submit: useRequest() };
  },
  components: {
    MasterGamePopover,
    ResponsiveModal
  },
  data(): CurrentDropsFormData {
    return {
      dropToCancel: null,
      confirmingCancel: false
    };
  },
  computed: {
    ...mapState(useLeagueStore, ['requiredUserPublisher', 'currentDrops'])
  },
  methods: {
    ...mapActions(useLeagueStore, ['notifyAction']),
    initialize(): void {
      this.submit.reset();
      this.dropToCancel = null;
    },
    confirmCancelDrop(drop: DropGameRequestViewModel): void {
      this.dropToCancel = drop;
      this.confirmingCancel = true;
    },
    closeCancelConfirmation(): void {
      this.confirmingCancel = false;
    },
    async cancelDrop(): Promise<void> {
      const drop = this.dropToCancel;
      if (!drop || this.submit.isBusy) {
        return;
      }

      const request: DropGameRequestDeleteRequest = {
        publisherID: this.requiredUserPublisher.publisherID,
        dropRequestID: drop.dropRequestID
      };

      const result = await this.submit.makeRequest(() => leagueClient.deleteDropRequest(request), 'Failed to cancel drop request.');
      if (result.ok) {
        await this.notifyAction(`Drop Request for ${drop.masterGame.gameName} was cancelled.`);
      }
    }
  }
});
</script>
