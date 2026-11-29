<template>
  <b-modal id="create-publisher" ref="createPublisherRef" title="Create Publisher" @hidden="clearData">
    <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true">{{ submit.errorInfo }}</b-alert>
    <div class="form-horizontal">
      <div class="form-group">
        <label for="publisherName" class="control-label">Publisher Name</label>
        <input id="publisherName" v-model="publisherName" name="publisherName" type="text" class="form-control input" />
      </div>
    </div>
    <template #footer>
      <input type="submit" class="btn btn-primary" value="Create Publisher" :disabled="!publisherName.trim() || submit.isBusy" @click="createPublisher" />
    </template>
  </b-modal>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapActions, mapState } from 'pinia';
import { BModal } from 'bootstrap-vue-next';

import { leagueClient, type CreatePublisherRequest } from '@/api/clients';
import { useLeagueStore } from '@/store/leagueStore';
import { useRequest } from '@/composables/useRequest';

interface CreatePublisherFormData {
  publisherName: string;
}

export default defineComponent({
  setup() {
    return { submit: useRequest() };
  },
  computed: {
    ...mapState(useLeagueStore, ['requiredLeagueYear'])
  },
  data(): CreatePublisherFormData {
    return {
      publisherName: ''
    };
  },
  methods: {
    ...mapActions(useLeagueStore, ['notifyAction']),
    async createPublisher(): Promise<void> {
      const request: CreatePublisherRequest = {
        leagueID: this.requiredLeagueYear.leagueID,
        year: this.requiredLeagueYear.year,
        publisherName: this.publisherName.trim()
      };

      const result = await this.submit.makeRequest(() => leagueClient.createPublisher(request), 'Something went wrong when creating your publisher.');
      if (!result.ok) {
        return;
      }

      (this.$refs.createPublisherRef as InstanceType<typeof BModal> | undefined)?.hide();
      await this.notifyAction(request.publisherName + ' created.');
      this.clearData();
    },
    clearData(): void {
      this.publisherName = '';
      this.submit.reset();
    }
  }
});
</script>
