<template>
  <b-modal id="createRoyalePublisher" ref="createRoyalePublisherRef" title="Create Publisher" @show="clearData">
    <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true">{{ submit.errorInfo }}</b-alert>
    <form id="createRoyalePublisherFields" class="mb-3" @submit.prevent="createRoyalePublisher">
      <label for="publisherName" class="form-label">Publisher Name</label>
      <input id="publisherName" v-model="publisherName" type="text" class="form-control" />
    </form>
    <template #footer>
      <b-button type="submit" form="createRoyalePublisherFields" variant="primary" :disabled="!canCreate">Create Publisher</b-button>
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
  computed: {
    canCreate(): boolean {
      return this.publisherName.trim().length > 0 && !this.submit.isBusy;
    }
  },
  methods: {
    async createRoyalePublisher(): Promise<void> {
      if (!this.canCreate) {
        return;
      }

      const request: CreateRoyalePublisherRequest = {
        year: this.royaleYearQuarter.year,
        quarter: this.royaleYearQuarter.quarter,
        publisherName: this.publisherName.trim()
      };
      const result = await this.submit.makeRequest(() => royaleClient.createRoyalePublisher(request), 'Something went wrong when creating your royale publisher.');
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
