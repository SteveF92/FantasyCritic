<template>
  <responsiveModal id="remove-publisher-modal" ref="modal" title="Remove a Publisher" no-footer @show="clearData">
    <p>Only a publisher with no player can be removed. To remove a player's publisher, use "Disconnect a Player" first.</p>

    <p>A publisher with no player connected to it is already effectively "frozen", that player cannot participate any longer.</p>

    <form @submit.prevent="removePublisher">
      <div class="mb-3">
        <label for="publisherToRemove" class="form-label">Publisher</label>
        <b-form-select id="publisherToRemove" v-model="publisherID" :disabled="submit.isBusy" @update:model-value="clearConfirmation">
          <option v-for="publisher in removablePublishers" :key="publisher.publisherID" :value="publisher.publisherID">{{ publisher.publisherName }}</option>
        </b-form-select>
      </div>

      <div v-if="playStarted" class="alert alert-warning">
        Removing a publisher affects the competitive balance of your league. If you remove the publisher, all of the games owned by it that haven't released yet become available for bidding. This
        should not be done lightly, as it is not reversible.
      </div>

      <div v-if="publisherToRemove && playStarted" class="mb-3">
        <label for="removeConfirmation" class="form-label">If you are sure you want to do this, please type "I acknowledge the implications for my league." below.</label>
        <input id="removeConfirmation" v-model="removeConfirmation" type="text" autocomplete="off" class="form-control" />
      </div>
      <b-button type="submit" variant="danger" class="w-100" :disabled="!canRemove">Remove Publisher</b-button>
    </form>
    <div ref="errors">
      <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true" class="mt-3">{{ submit.errorInfo }}</b-alert>
    </div>
  </responsiveModal>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapActions, mapState } from 'pinia';

import { leagueManagerClient, type PublisherViewModel, type RemovePublisherRequest } from '@/api/clients';
import { useLeagueStore } from '@/store/leagueStore';
import ResponsiveModal from '@/components/generic/responsiveModal.vue';
import { useRequest } from '@/composables/useRequest';

interface RemovePublisherModalData {
  publisherID: string | null;
  removeConfirmation: string;
}

export default defineComponent({
  components: {
    ResponsiveModal
  },
  setup() {
    return { submit: useRequest() };
  },
  data(): RemovePublisherModalData {
    return {
      publisherID: null,
      removeConfirmation: ''
    };
  },
  computed: {
    ...mapState(useLeagueStore, ['requiredLeagueYear', 'playStarted']),
    removablePublishers(): PublisherViewModel[] {
      return this.requiredLeagueYear.publishers.filter((x) => !x.userID);
    },
    publisherToRemove(): PublisherViewModel | null {
      return this.removablePublishers.find((x) => x.publisherID === this.publisherID) ?? null;
    },
    canRemove(): boolean {
      const confirmedOrDoesntHaveTo = this.removeConfirmation.trim() === 'I acknowledge the implications for my league.' || !this.playStarted;
      return !!this.publisherToRemove && confirmedOrDoesntHaveTo && !this.submit.isBusy;
    }
  },
  methods: {
    ...mapActions(useLeagueStore, ['notifyAction']),
    async removePublisher(): Promise<void> {
      const publisher = this.publisherToRemove;
      if (!publisher || !this.canRemove) {
        return;
      }

      const request: RemovePublisherRequest = {
        publisherID: publisher.publisherID
      };

      const result = await this.submit.makeRequest(() => leagueManagerClient.removePublisher(request), 'Something went wrong when removing the publisher.');
      if (!result.ok) {
        // On a phone, the button is at the bottom of the screen and the error would be below it.
        await this.$nextTick();
        (this.$refs.errors as HTMLElement | undefined)?.scrollIntoView({ block: 'nearest' });
        return;
      }

      (this.$refs.modal as InstanceType<typeof ResponsiveModal> | undefined)?.hide();
      await this.notifyAction(`${publisher.publisherName} has been removed from the league.`);
    },
    clearConfirmation(): void {
      this.removeConfirmation = '';
      this.submit.reset();
    },
    clearData(): void {
      this.publisherID = null;
      this.clearConfirmation();
    }
  }
});
</script>
