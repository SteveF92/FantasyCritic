<template>
  <responsiveModal id="create-publisher-for-user-form" ref="modal" title="Create Publisher For User" no-footer @show="clearData">
    <div class="alert alert-warning">It is better that the players in your league create their own publishers, but if they cannot, you can create one for them here. They can rename it later.</div>
    <form @submit.prevent="createPublisher">
      <div class="mb-3">
        <label for="create-publisher-for-user-player" class="form-label">Player</label>
        <b-form-select id="create-publisher-for-user-player" v-model="userID">
          <option v-for="player in playersWithoutPublishers" :key="player.userID" :value="player.userID">
            {{ player.displayName }}
          </option>
        </b-form-select>
      </div>
      <div class="mb-3">
        <label for="create-publisher-for-user-name" class="form-label">Publisher Name</label>
        <input id="create-publisher-for-user-name" v-model="publisherName" type="text" maxlength="100" class="form-control" />
      </div>
      <b-button type="submit" variant="primary" class="w-100" :disabled="!canCreatePublisher">Create Publisher</b-button>
    </form>
    <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true" class="mt-3">{{ submit.errorInfo }}</b-alert>
  </responsiveModal>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapActions, mapState } from 'pinia';

import { leagueManagerClient, type CreatePublisherForUserRequest } from '@/api/clients';
import { useLeagueStore } from '@/store/leagueStore';
import ResponsiveModal from '@/components/generic/responsiveModal.vue';
import { useRequest } from '@/composables/useRequest';

interface CreatePublisherForUserFormData {
  userID: string | null;
  publisherName: string;
}

export default defineComponent({
  components: {
    ResponsiveModal
  },
  setup() {
    return { submit: useRequest() };
  },
  data(): CreatePublisherForUserFormData {
    return {
      userID: null,
      publisherName: ''
    };
  },
  computed: {
    ...mapState(useLeagueStore, ['requiredLeagueYear', 'playersWithoutPublishers']),
    canCreatePublisher(): boolean {
      return !!this.userID && this.publisherName.trim().length > 0 && !this.submit.isBusy;
    }
  },
  methods: {
    ...mapActions(useLeagueStore, ['notifyAction']),
    async createPublisher(): Promise<void> {
      if (!this.userID || !this.canCreatePublisher) {
        return;
      }

      const request: CreatePublisherForUserRequest = {
        leagueID: this.requiredLeagueYear.league.leagueID,
        year: this.requiredLeagueYear.year,
        userID: this.userID,
        publisherName: this.publisherName.trim()
      };

      const result = await this.submit.makeRequest(() => leagueManagerClient.createPublisherForUser(request), 'Something went wrong when creating the publisher.');
      if (!result.ok) {
        return;
      }

      (this.$refs.modal as InstanceType<typeof ResponsiveModal> | undefined)?.hide();
      await this.notifyAction('Publisher ' + request.publisherName + ' has been created.');
    },
    clearData(): void {
      this.userID = null;
      this.publisherName = '';
      this.submit.reset();
    }
  }
});
</script>
