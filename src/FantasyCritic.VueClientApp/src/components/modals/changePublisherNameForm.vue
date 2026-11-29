<template>
  <b-modal id="change-publisher-name-form" ref="changePublisherNameRef" title="Change Publisher Name" @hidden="clearData" @show="clearData">
    <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true">{{ submit.errorInfo }}</b-alert>
    <div class="form-horizontal">
      <div class="form-group">
        <label for="newPublisherName" class="control-label">Publisher Name</label>
        <input id="newPublisherName" v-model="newPublisherName" name="newPublisherName" type="text" class="form-control input" />
      </div>
    </div>
    <template #footer>
      <input type="submit" class="btn btn-primary" value="Change Name" :disabled="!newPublisherName.trim() || submit.isBusy" @click="changePublisherName" />
    </template>
  </b-modal>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapActions, mapState } from 'pinia';
import type { BModal } from 'bootstrap-vue-next';

import { leagueClient, type ChangePublisherNameRequest } from '@/api/clients';
import { useLeagueStore } from '@/store/leagueStore';
import { useRequest } from '@/composables/useRequest';

interface ChangePublisherNameFormData {
  newPublisherName: string;
}

export default defineComponent({
  setup() {
    return { submit: useRequest() };
  },
  computed: {
    ...mapState(useLeagueStore, ['requiredUserPublisher'])
  },
  data(): ChangePublisherNameFormData {
    return {
      newPublisherName: ''
    };
  },
  methods: {
    ...mapActions(useLeagueStore, ['notifyAction']),
    async changePublisherName(): Promise<void> {
      const oldPublisherName = this.requiredUserPublisher.publisherName;
      const request: ChangePublisherNameRequest = {
        publisherID: this.requiredUserPublisher.publisherID,
        publisherName: this.newPublisherName.trim()
      };

      const result = await this.submit.makeRequest(() => leagueClient.changePublisherName(request), 'Something went wrong when changing your publisher name.');
      if (!result.ok) {
        return;
      }

      (this.$refs.changePublisherNameRef as InstanceType<typeof BModal> | undefined)?.hide();
      await this.notifyAction('Publisher name changed from ' + oldPublisherName + ' to ' + request.publisherName);
    },
    clearData(): void {
      this.newPublisherName = this.requiredUserPublisher.publisherName;
      this.submit.reset();
    }
  }
});
</script>
