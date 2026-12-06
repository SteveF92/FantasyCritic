<template>
  <responsiveModal id="change-publisher-name-form" ref="modal" title="Change Publisher Name" no-footer @show="clearData">
    <form @submit.prevent="changePublisherName">
      <div class="mb-3">
        <label for="change-publisher-name" class="form-label">Publisher Name</label>
        <input id="change-publisher-name" v-model="newPublisherName" type="text" maxlength="100" class="form-control" />
      </div>
      <b-button type="submit" variant="primary" class="w-100" :disabled="!canChangeName">Change Name</b-button>
    </form>
    <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true" class="mt-3">{{ submit.errorInfo }}</b-alert>
  </responsiveModal>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapActions, mapState } from 'pinia';

import { leagueClient, type ChangePublisherNameRequest } from '@/api/clients';
import { useLeagueStore } from '@/store/leagueStore';
import ResponsiveModal from '@/components/generic/responsiveModal.vue';
import { useRequest } from '@/composables/useRequest';

interface ChangePublisherNameFormData {
  newPublisherName: string;
}

export default defineComponent({
  components: {
    ResponsiveModal
  },
  setup() {
    return { submit: useRequest() };
  },
  computed: {
    ...mapState(useLeagueStore, ['requiredUserPublisher']),
    canChangeName(): boolean {
      // A change is announced in the league's Discord channel, so it has to be one.
      const newName = this.newPublisherName.trim();
      return newName.length > 0 && newName !== this.requiredUserPublisher.publisherName && !this.submit.isBusy;
    }
  },
  data(): ChangePublisherNameFormData {
    return {
      newPublisherName: ''
    };
  },
  methods: {
    ...mapActions(useLeagueStore, ['notifyAction']),
    async changePublisherName(): Promise<void> {
      if (!this.canChangeName) {
        return;
      }

      const oldPublisherName = this.requiredUserPublisher.publisherName;
      const request: ChangePublisherNameRequest = {
        publisherID: this.requiredUserPublisher.publisherID,
        publisherName: this.newPublisherName.trim()
      };

      const result = await this.submit.makeRequest(() => leagueClient.changePublisherName(request), 'Something went wrong when changing your publisher name.');
      if (!result.ok) {
        return;
      }

      (this.$refs.modal as InstanceType<typeof ResponsiveModal> | undefined)?.hide();
      await this.notifyAction('Publisher name changed from ' + oldPublisherName + ' to ' + request.publisherName);
    },
    clearData(): void {
      this.newPublisherName = this.requiredUserPublisher.publisherName;
      this.submit.reset();
    }
  }
});
</script>
