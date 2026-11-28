<template>
  <div class="col-md-10 offset-md-1 col-sm-12">
    <div v-if="historyData">
      <div class="publisher-header bg-secondary">
        <h1>Royale History</h1>
        <h4>Player: {{ historyData.playerName }}</h4>
      </div>

      <div v-if="historyData.quartersWon && historyData.quartersWon.length > 0" class="won-quarters">
        <span v-for="quarter in historyData.quartersWon" :key="`${quarter.year}-${quarter.quarter}`" class="badge badge-success">
          <font-awesome-icon icon="crown" class="quarter-winner-crown" />
          {{ quarter.year }}-Q{{ quarter.quarter }} Winner
        </span>
      </div>

      <div v-if="historyData.publishers.length > 0" class="history-table-area">
        <b-table striped bordered responsive small :items="historyData.publishers" :fields="historyFields">
          <template #cell(yearQuarter)="data">
            <router-link :to="{ name: 'criticsRoyale', params: { year: data.item.year, quarter: data.item.quarter } }">{{ data.item.year }}-Q{{ data.item.quarter }}</router-link>
          </template>
          <template #cell(publisherName)="data">
            <span v-if="data.item.publisherIcon" class="publisher-icon-small">{{ data.item.publisherIcon }}</span>
            <router-link :to="{ name: 'royalePublisher', params: { publisherid: data.item.publisherID } }">
              {{ data.item.publisherName }}
            </router-link>
          </template>
          <template #cell(ranking)="data">
            <template v-if="data.item.ranking">{{ data.item.ranking }}</template>
            <template v-else>--</template>
          </template>
          <template #cell(totalFantasyPoints)="data">
            {{ formatScore(data.item.totalFantasyPoints, 2) }}
          </template>
        </b-table>
      </div>
      <div v-else class="alert alert-info history-table-area">This player has no Royale history yet.</div>
    </div>
    <b-alert v-else-if="errorInfo" variant="danger" :model-value="true">{{ errorInfo }}</b-alert>
    <div v-else class="spinner">
      <font-awesome-icon icon="circle-notch" size="5x" spin :style="{ color: '#D6993A' }" />
    </div>
  </div>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import type { TableField } from 'bootstrap-vue-next';

import { royaleClient, type RoyalePublisherHistoryViewModel, type UserRoyaleHistoryViewModel } from '@/api/clients';
import { numericComparer } from '@/globalFunctions';
import { getApiErrorMessage } from '@/utilities/apiError';
import { formatScore } from '@/utilities/formatters';

definePage({
  name: 'royaleHistory',
  path: '/royale-history/:userid',
  meta: {
    title: 'Royale History',
    isPublic: true
  },
  props: true
});

interface RoyaleHistoryData {
  errorInfo: string;
  historyData: UserRoyaleHistoryViewModel | null;
}

export default defineComponent({
  setup() {
    const historyFields: TableField<RoyalePublisherHistoryViewModel>[] = [
      { key: 'yearQuarter', label: 'Quarter', thClass: ['bg-primary', 'quarter-column'], tdClass: 'quarter-column' },
      { key: 'publisherName', label: 'Publisher', thClass: 'bg-primary' },
      { key: 'totalFantasyPoints', label: 'Total Points', thClass: 'bg-primary', sortable: true, sortCompare: numericComparer },
      { key: 'ranking', label: 'Ranking', thClass: ['bg-primary', 'ranking-column'], tdClass: 'ranking-column' }
    ];

    return { historyFields };
  },
  props: {
    userid: { type: String, required: true }
  },
  data(): RoyaleHistoryData {
    return {
      errorInfo: '',
      historyData: null
    };
  },
  watch: {
    async $route() {
      await this.fetchHistory();
    }
  },
  async created() {
    await this.fetchHistory();
  },
  methods: {
    formatScore,
    async fetchHistory(): Promise<void> {
      this.errorInfo = '';
      this.historyData = null;
      try {
        this.historyData = await royaleClient.userRoyaleHistory(this.userid);
      } catch (error) {
        this.errorInfo = getApiErrorMessage(error, 'Failed to load Royale history.');
      }
    }
  }
});
</script>

<style scoped>
.publisher-header {
  margin-top: 10px;
  border: 2px;
  border-color: #d6993a;
  border-style: solid;
  padding-left: 5px;
}

.won-quarters {
  margin-top: 10px;
  margin-bottom: 10px;
}

.won-quarters span {
  margin: 5px;
}

.quarter-winner-crown {
  color: #d6993a;
}

.history-table-area {
  margin-top: 15px;
}

.publisher-icon-small {
  margin-right: 5px;
}

.spinner {
  display: flex;
  justify-content: space-around;
  margin-top: 50px;
}

/* Given to b-table through the fields, so BTable renders them. */
:deep(.ranking-column) {
  width: 80px;
  text-align: right;
}

:deep(.quarter-column) {
  width: 120px;
}
</style>
