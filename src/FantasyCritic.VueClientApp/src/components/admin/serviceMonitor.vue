<template>
  <div>
    <b-alert v-if="load.errorInfo" variant="danger" :model-value="true">{{ load.errorInfo }}</b-alert>

    <div class="button-row mb-2">
      <b-button variant="info" size="sm" :disabled="load.isBusy" @click="refresh">Refresh</b-button>
      <span v-if="lastRefreshedAt">refreshed {{ lastRefreshedAt.toLocaleString(DateTime.TIME_WITH_SECONDS) }}</span>
    </div>

    <loadingSpinner v-if="!monitor && load.isBusy"></loadingSpinner>
    <b-table v-else-if="monitor" :items="services" :fields="fields" table-class="card-table" striped bordered responsive small>
      <template #cell(state)="row">
        <b-badge :variant="stateVariant(row.item.state)">
          <font-awesome-icon v-if="row.item.state === 'Draining'" icon="circle-notch" spin class="me-1" />
          {{ row.item.state }}
        </b-badge>
      </template>
      <template #cell(details)="row">
        <dl v-if="row.item.details.length" class="service-details small mb-0 text-start">
          <div v-for="detail in row.item.details" :key="detail.label">
            <dt>{{ detail.label }}:</dt>
            <!-- The space between them, which Vue would drop. -->
            {{ ' ' }}
            <dd>{{ detailValue(detail) }}</dd>
          </div>
        </dl>
      </template>
      <template #cell(logLinks)="row">
        <div v-if="row.item.logLinks.length" class="log-links button-row">
          <b-button v-for="link in row.item.logLinks" :key="link.label" :variant="logLinkVariant(link)" size="sm" class="position-relative" :href="link.url" target="_blank" rel="noopener">
            {{ link.label }}
            <span class="visually-hidden">{{ row.item.name }}</span>
          </b-button>
        </div>
      </template>
    </b-table>
  </div>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import type { ColorVariant, TableField } from 'bootstrap-vue-next';
import { DateTime } from 'luxon';

import { adminClient, type LogLinkViewModel, type ServiceHealthDetailViewModel, type ServiceHealthViewModel, type ServiceMonitorViewModel } from '@/api/clients';
import LoadingSpinner from '@/components/generic/loadingSpinner.vue';
import { useRequest } from '@/composables/useRequest';

interface ServiceRow {
  name: string;
  state: string;
  description?: string;
  details: ServiceHealthDetailViewModel[];
  logLinks: LogLinkViewModel[];
}

interface ServiceMonitorData {
  monitor: ServiceMonitorViewModel | null;
  lastRefreshedAt: DateTime | null;
}

//The worker's states come from WorkerState on the server; the web app and the bot only have their health status.
const stateVariants: Record<string, ColorVariant> = {
  Running: 'success',
  Draining: 'warning',
  Off: 'secondary',
  Healthy: 'success',
  Degraded: 'warning',
  Unhealthy: 'danger',
  Unreachable: 'dark'
};

//Links that show only one level's lines have that level's colour. The rest are plain.
const logLevelVariants: Record<string, ColorVariant> = {
  Error: 'danger',
  Warning: 'warning'
};

function toRow(service: ServiceHealthViewModel, state: string): ServiceRow {
  return { name: service.name, state, description: service.description, details: service.details, logLinks: service.logLinks };
}

export default defineComponent({
  components: { LoadingSpinner },
  setup() {
    const fields: TableField<ServiceRow>[] = [
      { key: 'name', label: 'Service', thClass: 'bg-primary', tdClass: 'card-table-title' },
      { key: 'state', label: 'State', thClass: 'bg-primary', tdAttr: { 'data-label': 'State' } },
      { key: 'description', label: 'Description', thClass: 'bg-primary', tdAttr: { 'data-label': 'Description' } },
      { key: 'details', label: 'Details', thClass: 'bg-primary' },
      { key: 'logLinks', label: 'Logs', thClass: 'bg-primary', tdAttr: { 'data-label': 'Logs' } }
    ];

    return { DateTime, fields, load: useRequest() };
  },
  data(): ServiceMonitorData {
    return {
      monitor: null,
      lastRefreshedAt: null
    };
  },
  computed: {
    services(): ServiceRow[] {
      if (!this.monitor) {
        return [];
      }

      return [toRow(this.monitor.web, this.monitor.web.status), toRow(this.monitor.worker, this.monitor.workerState), toRow(this.monitor.discordBot, this.monitor.discordBot.status)];
    }
  },
  async created() {
    await this.refresh();
  },
  methods: {
    //There is no timer. Watching the worker go from Draining to Off is a matter of pressing Refresh.
    async refresh(): Promise<void> {
      const result = await this.load.makeRequest(() => adminClient.getServiceMonitor(), 'Could not refresh service monitor.');
      if (!result.ok) {
        return;
      }

      this.monitor = result.value;
      this.lastRefreshedAt = DateTime.now();
    },
    //Times are shown in the viewer's zone, with how long before the check they were, which is what says whether the worker is keeping up.
    detailValue(detail: ServiceHealthDetailViewModel): string {
      if (!detail.time || !this.monitor) {
        return detail.text ?? '';
      }

      const time = DateTime.fromISO(detail.time);
      const checkedAt = DateTime.fromISO(this.monitor.checkedAt);
      const format = time.hasSame(checkedAt, 'day') ? DateTime.TIME_WITH_SECONDS : DateTime.DATETIME_SHORT_WITH_SECONDS;
      return `${time.toLocaleString(format)} (${time.toRelative({ base: checkedAt })})`;
    },
    stateVariant(state: string): ColorVariant {
      return stateVariants[state] ?? 'secondary';
    },
    logLinkVariant(link: LogLinkViewModel): ColorVariant {
      return (link.level && logLevelVariants[link.level]) || 'info';
    }
  }
});
</script>

<style scoped>
/*Not a label-value-list, whose labels wrap in a column of their own: this one is too narrow for that.*/
.service-details dt,
.service-details dd {
  display: inline;
}

/*The worker has five.*/
.log-links.button-row {
  flex-wrap: wrap;
}

/*On a phone, each service is a card (card-table in _site.scss). One that can't be reached has no details.*/
@media (max-width: 767.98px) {
  div :deep(td:empty) {
    display: none;
  }
}
</style>
