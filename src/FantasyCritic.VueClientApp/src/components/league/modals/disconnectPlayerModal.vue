<template>
  <responsiveModal id="disconnect-player-modal" ref="modal" title="Disconnect a Player" no-footer @show="clearData">
    <p>You can use this option to remove a player from the league.</p>
    <ul>
      <li>The player is marked inactive this year and can no longer act for the publisher.</li>
      <li>The publisher, and any games it already contains, remains in place for the rest of the year, but it is effectively "frozen in time" as it no longer has a player attached to it.</li>
      <li>Any pending bids or drops the player placed are deleted, and any open trades they are involved in are automatically rejected.</li>
      <li>If the player had any games on their publisher's watch list, they will be cleared.</li>
      <li>If this is a multi draft league, the publisher will be skipped in any future drafts.</li>
    </ul>
    <p>If you choose to, you can transfer the publisher to a new player using the "Reassign a Publisher" option.</p>

    <form @submit.prevent="disconnectPlayer">
      <div class="mb-3">
        <label for="publisherToDisconnect" class="form-label">Publisher</label>
        <b-form-select id="publisherToDisconnect" v-model="publisherID" :disabled="submit.isBusy" @update:model-value="clearConfirmation">
          <option v-for="publisher in disconnectablePublishers" :key="publisher.publisherID" :value="publisher.publisherID">{{ publisher.publisherName }} ({{ publisher.playerName }})</option>
        </b-form-select>
      </div>

      <div class="alert alert-warning">
        This action is not easily reversible. You could re-assign the player back to the publisher, but all of the data listed above (bids, drops, trades, and watchlist) will be gone forever. You
        should only do this if you are absolutely sure.
      </div>

      <div v-if="publisherToDisconnect" class="mb-3">
        <label for="disconnectConfirmation" class="form-label">If you are sure you want to do this, please type "Disconnect Player" below.</label>
        <input id="disconnectConfirmation" v-model="disconnectConfirmation" type="text" autocomplete="off" class="form-control" />
      </div>
      <b-button type="submit" variant="danger" class="w-100" :disabled="!canDisconnect">Disconnect Player</b-button>
    </form>
    <div ref="errors">
      <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true" class="mt-3">{{ submit.errorInfo }}</b-alert>
    </div>
  </responsiveModal>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapActions, mapState } from 'pinia';

import { leagueManagerClient, type DisconnectPlayerRequest, type PublisherViewModel } from '@/api/clients';
import { useLeagueStore } from '@/store/leagueStore';
import ResponsiveModal from '@/components/generic/responsiveModal.vue';
import { useRequest } from '@/composables/useRequest';

interface DisconnectPlayerModalData {
  publisherID: string | null;
  disconnectConfirmation: string;
}

export default defineComponent({
  components: {
    ResponsiveModal
  },
  setup() {
    return { submit: useRequest() };
  },
  data(): DisconnectPlayerModalData {
    return {
      publisherID: null,
      disconnectConfirmation: ''
    };
  },
  computed: {
    ...mapState(useLeagueStore, ['disconnectablePublishers']),
    publisherToDisconnect(): PublisherViewModel | null {
      return this.disconnectablePublishers.find((x) => x.publisherID === this.publisherID) ?? null;
    },
    canDisconnect(): boolean {
      return !!this.publisherToDisconnect && this.disconnectConfirmation.trim() === 'Disconnect Player' && !this.submit.isBusy;
    }
  },
  methods: {
    ...mapActions(useLeagueStore, ['notifyAction']),
    async disconnectPlayer(): Promise<void> {
      const publisher = this.publisherToDisconnect;
      if (!publisher || !this.canDisconnect) {
        return;
      }

      const request: DisconnectPlayerRequest = {
        publisherID: publisher.publisherID
      };

      const result = await this.submit.makeRequest(() => leagueManagerClient.disconnectPlayer(request), 'Something went wrong when disconnecting the player.');
      if (!result.ok) {
        // On a phone, the button is at the bottom of the screen and the error would be below it.
        await this.$nextTick();
        (this.$refs.errors as HTMLElement | undefined)?.scrollIntoView({ block: 'nearest' });
        return;
      }

      (this.$refs.modal as InstanceType<typeof ResponsiveModal> | undefined)?.hide();
      await this.notifyAction(`${publisher.playerName} has been disconnected from ${publisher.publisherName}.`);
    },
    clearConfirmation(): void {
      this.disconnectConfirmation = '';
      this.submit.reset();
    },
    clearData(): void {
      this.publisherID = null;
      this.clearConfirmation();
    }
  }
});
</script>
