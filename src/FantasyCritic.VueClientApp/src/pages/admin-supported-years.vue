<template>
  <header class="page-header">
    <div>
      <h1>Supported Year Management</h1>
      <router-link :to="{ name: 'adminConsole' }"><span aria-hidden="true">←</span> Back to Admin Console</router-link>
    </div>
  </header>

  <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true">{{ submit.errorInfo }}</b-alert>
  <b-alert v-else-if="submit.isBusy" variant="info" :model-value="true">Request is processing...</b-alert>
  <b-alert v-else-if="jobAttempted" variant="success" :model-value="true">'{{ jobAttempted }}' successfully run.</b-alert>

  <section>
    <b-alert v-if="load.errorInfo" variant="danger" :model-value="true">{{ load.errorInfo }}</b-alert>
    <loadingSpinner v-if="!supportedYears && load.isBusy"></loadingSpinner>
    <b-table v-else-if="supportedYears" :items="supportedYears" :fields="supportedYearFields" primary-key="year" striped bordered responsive>
      <template #cell(startDate)="row">{{ formatDateLong(row.item.startDate) }}</template>
      <template #cell(openForCreation)="row">{{ formatYesNo(row.item.openForCreation) }}</template>
      <template #cell(openForPlay)="row">{{ formatYesNo(row.item.openForPlay) }}</template>
      <template #cell(finished)="row">{{ formatYesNo(row.item.finished) }}</template>
      <template #cell(actions)="row">
        <b-button v-if="!row.item.openForPlay && !row.item.finished" variant="success" size="sm" class="position-relative" :disabled="submit.isBusy" @click="confirmOpenYearForPlay(row.item)">
          Open Play
          <span class="visually-hidden">{{ row.item.year }}</span>
        </b-button>
      </template>
    </b-table>
  </section>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import type { TableField } from 'bootstrap-vue-next';

import { adminClient, type OpenYearForPlayRequest, type SupportedYearViewModel } from '@/api/clients';
import { useConfirm } from '@/utilities/confirm';
import { formatDateLong, formatYesNo } from '@/utilities/formatters';
import LoadingSpinner from '@/components/generic/loadingSpinner.vue';
import { useRequest } from '@/composables/useRequest';

definePage({
  name: 'adminSupportedYears',
  meta: {
    title: 'Supported Year Management',
    adminOnly: true
  }
});

interface AdminSupportedYearsData {
  jobAttempted: string;
  supportedYears: SupportedYearViewModel[] | null;
}

export default defineComponent({
  components: {
    LoadingSpinner
  },
  setup() {
    const supportedYearFields: TableField<SupportedYearViewModel>[] = [
      { key: 'year', label: 'Year', thClass: 'bg-primary' },
      { key: 'startDate', label: 'Start Date', thClass: 'bg-primary' },
      { key: 'openForCreation', label: 'Open For Creation', thClass: 'bg-primary' },
      { key: 'openForPlay', label: 'Open For Play', thClass: 'bg-primary' },
      { key: 'finished', label: 'Finished', thClass: 'bg-primary' },
      { key: 'actions', label: 'Action', thClass: 'bg-primary' }
    ];

    return { confirm: useConfirm(), supportedYearFields, load: useRequest(), submit: useRequest() };
  },
  data(): AdminSupportedYearsData {
    return {
      jobAttempted: '',
      supportedYears: null
    };
  },
  async created() {
    await this.fetchSupportedYears();
  },
  methods: {
    formatDateLong,
    formatYesNo,
    async fetchSupportedYears(): Promise<void> {
      const result = await this.load.makeRequest(() => adminClient.getSupportedYears(), 'Something went wrong when loading the supported years.');
      if (result.ok) {
        this.supportedYears = result.value;
      }
    },
    async confirmOpenYearForPlay(supportedYear: SupportedYearViewModel): Promise<void> {
      const confirmed = await this.confirm(`Are you sure you want to open drafts for ${supportedYear.year}?`, {
        title: 'Confirm',
        okTitle: 'Open Drafting',
        okVariant: 'success',
        cancelTitle: 'Cancel'
      });
      if (!confirmed) {
        return;
      }

      const request: OpenYearForPlayRequest = {
        year: supportedYear.year
      };

      this.jobAttempted = '';
      const result = await this.submit.makeRequest(() => adminClient.openYearForPlay(request), 'Something went wrong when opening the year for play.');
      if (result.ok) {
        this.jobAttempted = `Open Drafts for ${supportedYear.year}`;
        await this.fetchSupportedYears();
      }
    }
  }
});
</script>
