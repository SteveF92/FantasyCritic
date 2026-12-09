<template>
  <div v-if="forbidden" class="alert alert-danger">You do not have permission to view this league.</div>
  <div v-else-if="hasError" class="alert alert-danger">
    Something went wrong with this league. Contact us on Discord or via email for support. Please include the league ID in your message (Linking the URL will do).
  </div>
  <template v-else-if="league && leagueYear && leagueActions && leagueActionSets && historicalTrades">
    <div v-if="!league.publicLeague && !(league.userIsInLeague || league.outstandingInvite)" class="alert alert-warning">You are viewing a private league.</div>

    <header class="page-header">
      <div>
        <h1>{{ league.leagueName }} History ({{ year }})</h1>
        <router-link :to="{ name: 'league', params: { leagueid: leagueid, year: year } }"><span aria-hidden="true">←</span> Back to League</router-link>
      </div>
    </header>
    <section v-if="leagueYear.managerMessages.length > 0">
      <h2>Manager's Messages</h2>
      <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true">{{ submit.errorInfo }}</b-alert>
      <div v-for="message in leagueYear.managerMessages" :key="message.messageID" class="alert alert-info">
        <b-button v-if="league.isManager" class="delete-button" variant="warning" :disabled="submit.isBusy" @click="deleteMessage(message)">
          Delete
          <span class="visually-hidden">{{ formatDateTime(message.timestamp) }}</span>
        </b-button>
        <h3 class="message-time">{{ formatDateTime(message.timestamp) }}</h3>
        <div class="preserve-whitespace">{{ message.messageText }}</div>
      </div>
      <hr />
    </section>

    <section v-if="leagueActionSets.length > 0">
      <div class="d-flex flex-wrap align-items-center justify-content-between gap-2 mb-3">
        <h2 class="mb-0">Detailed Bid/Drop Results</h2>
        <b-button v-if="canDownloadYearExports" variant="info" size="sm" @click="exportHistoryToCsv">
          <font-awesome-icon icon="download" />
          Download History (CSV)
        </b-button>
      </div>
      <div v-for="leagueActionSet in leagueActionSets" :key="leagueActionSet.processSetID" class="history-table">
        <collapseCard>
          <template #header>
            {{ formatDateLong(leagueActionSet.processTime) }}
            <template v-if="leagueActionSet.isSpecialAuction">(Special Auction)</template>
          </template>
          <template #body>
            <leagueActionSet :league-action-set="leagueActionSet" mode="leagueHistory"></leagueActionSet>
          </template>
        </collapseCard>
      </div>
    </section>

    <section v-if="historicalTrades.length > 0">
      <h2>Trades</h2>
      <tradeSummary v-for="trade in historicalTrades" :key="trade.tradeID" :trade="trade"></tradeSummary>
    </section>

    <section>
      <h2>Full Actions History</h2>
      <div class="history-table">
        <b-table v-model:sort-by="sortBy" :items="leagueActions" :fields="actionFields" bordered striped responsive>
          <template #cell(timestamp)="data">
            {{ formatDateTime(data.item.timestamp) }}
          </template>
          <template #cell(description)="data">
            <span class="preserve-whitespace">
              {{ data.item.description }}
            </span>
          </template>
          <template #cell(managerAction)="data">
            {{ formatYesNo(data.item.managerAction) }}
          </template>
        </b-table>
      </div>
    </section>

    <b-button v-if="canDownloadYearExports" variant="info" @click="downloadYearAllDataJson">
      <font-awesome-icon icon="download" />
      Download All Data (JSON)
    </b-button>
  </template>
  <loadingSpinner v-else />
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapState } from 'pinia';
import type { RouteLocationNormalized } from 'vue-router';
import type { BTableSortBy, TableField } from 'bootstrap-vue-next';

import { leagueManagerClient, type DeleteManagerMessageRequest, type LeagueActionViewModel, type ManagerMessageViewModel } from '@/api/clients';
import { useLeagueStore } from '@/store/leagueStore';
import { formatDateLong, formatDateTime, formatYesNo } from '@/utilities/formatters';
import CollapseCard from '@/components/generic/collapseCard.vue';
import LoadingSpinner from '@/components/generic/loadingSpinner.vue';
import LeagueActionSet from '@/components/league/leagueActionSet.vue';
import TradeSummary from '@/components/league/tradeSummary.vue';
import { useRequest } from '@/composables/useRequest';
import { parseNumberParam } from '@/router';

definePage({
  name: 'leagueHistory',
  path: '/league-history/:leagueid/:year',
  meta: {
    title: 'League History',
    isPublic: true
  },
  props: (route: RouteLocationNormalized<'leagueHistory'>) => {
    const parsedYear = parseNumberParam(route.params.year);

    return {
      leagueid: route.params.leagueid,
      year: parsedYear
    };
  }
});

interface LeagueHistoryData {
  sortBy: BTableSortBy[];
}

export default defineComponent({
  setup() {
    const actionFields: TableField<LeagueActionViewModel>[] = [
      { key: 'publisherName', label: 'Name', sortable: true, thClass: 'bg-primary' },
      { key: 'timestamp', label: 'Timestamp', sortable: true, thClass: 'bg-primary' },
      { key: 'actionType', label: 'Action Type', sortable: true, thClass: 'bg-primary' },
      { key: 'description', label: 'Description', thClass: 'bg-primary' },
      { key: 'managerAction', label: 'Manager Action?', thClass: 'bg-primary' }
    ];

    return { actionFields, submit: useRequest() };
  },
  components: {
    LeagueActionSet,
    CollapseCard,
    LoadingSpinner,
    TradeSummary
  },
  props: {
    leagueid: { type: String, required: true },
    year: { type: Number, required: true }
  },
  data(): LeagueHistoryData {
    return {
      sortBy: [{ key: 'timestamp', order: 'desc' }]
    };
  },
  watch: {
    $route(to, from) {
      if (to.path !== from.path) {
        this.initializePage();
      }
    }
  },
  created() {
    this.initializePage();
  },
  computed: {
    ...mapState(useLeagueStore, ['forbidden', 'hasError', 'leagueYear', 'requiredLeagueYear', 'leagueActions', 'leagueActionSets', 'historicalTrades', 'league']),
    canDownloadYearExports() {
      return this.league && this.leagueYear && ((this.league.userIsInLeague && this.leagueYear.userIsActive) || this.league.isManager);
    }
  },
  methods: {
    formatDateLong,
    formatDateTime,
    formatYesNo,
    initializePage() {
      const leaguePageParams = { leagueID: this.leagueid, year: this.year };
      const leagueStore = useLeagueStore();
      leagueStore.initializeHistoryPage(leaguePageParams);
    },
    async deleteMessage(message: ManagerMessageViewModel): Promise<void> {
      const request: DeleteManagerMessageRequest = {
        leagueID: this.requiredLeagueYear.leagueID,
        year: this.requiredLeagueYear.year,
        messageID: message.messageID
      };

      const result = await this.submit.makeRequest(() => leagueManagerClient.deleteManagerMessage(request), 'Something went wrong when deleting the message.');
      if (!result.ok) {
        return;
      }

      await useLeagueStore().refreshLeagueYear();
    },
    exportHistoryToCsv(): void {
      window.location.href = `/api/league/ExportLeagueActionSetsToCSV?leagueID=${this.leagueid}&year=${this.year}`;
    },
    downloadYearAllDataJson(): void {
      window.location.href = `/api/league/DownloadConsolidatedLeagueYearData?leagueID=${this.leagueid}&year=${this.year}`;
    }
  }
});
</script>

<style scoped>
.history-table {
  margin-left: 15px;
  margin-right: 15px;
}
.delete-button {
  float: right;
}

.message-time {
  font-size: 1.25rem;
}
</style>
