<template>
  <b-modal id="createRoyalePublisher" ref="createRoyalePublisherRef" title="Create Publisher" @show="clearData">
    <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true">{{ submit.errorInfo }}</b-alert>
    <div class="form-horizontal">
      <div class="form-group">
        <label for="publisherName" class="control-label">Publisher Name</label>
        <input id="publisherName" v-model="publisherName" name="publisherName" type="text" class="form-control input" />
      </div>
    </div>
    <template #footer>
      <input type="submit" class="btn btn-primary" value="Create Publisher" :disabled="!publisherName.trim() || submit.isBusy" @click="createRoyalePublisher" />
    </template>
  </b-modal>
</template>
<script lang="ts">
import { defineComponent, type PropType } from 'vue';

import { royaleClient, type CreateRoyalePublisherRequest, type RoyaleYearQuarterViewModel } from '@/api/clients';
import { useRequest } from '@/composables/useRequest';

interface CreateRoyalePublisherFormData {
  publisherName: string;
}

export default defineComponent({
  setup() {
    return { submit: useRequest() };
  },
  props: {
    royaleYearQuarter: { type: Object as PropType<RoyaleYearQuarterViewModel>, required: true }
  },
  data(): CreateRoyalePublisherFormData {
    return {
      publisherName: ''
    };
  },
  methods: {
    async createRoyalePublisher(): Promise<void> {
      const request: CreateRoyalePublisherRequest = {
        year: this.royaleYearQuarter.year,
        quarter: this.royaleYearQuarter.quarter,
        publisherName: this.publisherName.trim()
      };
      const result = await this.submit.makeRequest(() => royaleClient.createRoyalePublisher(request), 'Failed to create publisher.');
      if (!result.ok) {
        return;
      }

      this.$router.push({ name: 'royalePublisher', params: { publisherid: result.value } });
    },
    clearData(): void {
      this.publisherName = '';
      this.submit.reset();
    }
  }
});
</script>
