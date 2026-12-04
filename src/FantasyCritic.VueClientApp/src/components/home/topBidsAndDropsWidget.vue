<template>
  <b-card>
    <b-card-title tag="h2">
      <router-link v-if="processDate" :to="{ name: 'topBidsAndDrops', params: { processDate: processDate } }">Trending (Week ending {{ processDate }})</router-link>
      <router-link v-else :to="{ name: 'topBidsAndDrops' }">Trending</router-link>
    </b-card-title>
    <loadingSpinner v-if="!topBidsAndDrops" />
    <div v-else-if="topBidsAndDrops.length === 0">No Bids and Drops Found.</div>
    <b-tabs v-else pills class="top-bids-and-drops-tabs">
      <b-tab title="Top Bids" title-item-class="tab-header">
        <b-table :items="topBids" :fields="standardBidFields" v-model:sort-by="standardSortBy" bordered striped responsive class="top-bids-drops-widget-table">
          <template #cell(masterGameYear)="data">
            <masterGamePopover :master-game="data.item.masterGameYear"></masterGamePopover>
          </template>
          <template #cell(totalStandardBidAmount)="data">
            {{ formatCurrency(data.item.totalStandardBidAmount, 0) }}
          </template>
        </b-table>
      </b-tab>
      <b-tab title="Top Counter Picks" title-item-class="tab-header">
        <b-table :items="topCounterPicks" :fields="counterPickFields" v-model:sort-by="counterPickSortBy" bordered striped responsive class="top-bids-drops-widget-table">
          <template #cell(masterGameYear)="data">
            <masterGamePopover :master-game="data.item.masterGameYear"></masterGamePopover>
          </template>
          <template #cell(totalCounterPickBidAmount)="data">
            {{ formatCurrency(data.item.totalCounterPickBidAmount, 0) }}
          </template>
        </b-table>
      </b-tab>
      <b-tab title="Top Drops" title-item-class="tab-header">
        <b-table :items="topDrops" :fields="dropFields" v-model:sort-by="dropSortBy" bordered striped responsive class="top-bids-drops-widget-table">
          <template #cell(masterGameYear)="data">
            <masterGamePopover :master-game="data.item.masterGameYear"></masterGamePopover>
          </template>
        </b-table>
      </b-tab>
    </b-tabs>
  </b-card>
</template>

<script lang="ts">
import { defineComponent, type PropType } from 'vue';
import type { BTableSortBy, TableField } from 'bootstrap-vue-next';

import type { TopBidsAndDropsGameViewModel } from '@/api/clients';
import { orderByDescending } from '@/globalFunctions';
import { formatCurrency } from '@/utilities/formatters';
import LoadingSpinner from '@/components/generic/loadingSpinner.vue';
import MasterGamePopover from '@/components/shared/masterGamePopover.vue';

interface TopBidsAndDropsWidgetData {
  standardSortBy: BTableSortBy[];
  counterPickSortBy: BTableSortBy[];
  dropSortBy: BTableSortBy[];
}

export default defineComponent({
  setup() {
    const standardBidFields: TableField<TopBidsAndDropsGameViewModel>[] = [
      { key: 'masterGameYear', label: 'Game', sortable: true, thClass: 'bg-primary' },
      { key: 'totalStandardBidCount', label: 'Bids', sortable: true, thClass: 'bg-primary' },
      { key: 'totalStandardBidAmount', label: 'Total $', sortable: true, thClass: 'bg-primary' }
    ];
    const counterPickFields: TableField<TopBidsAndDropsGameViewModel>[] = [
      { key: 'masterGameYear', label: 'Game', sortable: true, thClass: 'bg-primary' },
      { key: 'totalCounterPickBidCount', label: 'Bids', sortable: true, thClass: 'bg-primary' },
      { key: 'totalCounterPickBidAmount', label: 'Total $', sortable: true, thClass: 'bg-primary' }
    ];
    const dropFields: TableField<TopBidsAndDropsGameViewModel>[] = [
      { key: 'masterGameYear', label: 'Game', sortable: true, thClass: 'bg-primary' },
      { key: 'successfulDrops', label: 'Drops', sortable: true, thClass: 'bg-primary' }
    ];

    return { standardBidFields, counterPickFields, dropFields };
  },
  components: {
    MasterGamePopover,
    LoadingSpinner
  },
  props: {
    topBidsAndDrops: { type: Array as PropType<TopBidsAndDropsGameViewModel[] | null>, default: null },
    processDate: { type: String as PropType<string | null>, default: null }
  },
  data(): TopBidsAndDropsWidgetData {
    return {
      standardSortBy: [{ key: 'totalStandardBidCount', order: 'desc' }],
      counterPickSortBy: [{ key: 'totalCounterPickBidCount', order: 'desc' }],
      dropSortBy: [{ key: 'successfulDrops', order: 'desc' }]
    };
  },
  computed: {
    topBids(): TopBidsAndDropsGameViewModel[] {
      if (!this.topBidsAndDrops) {
        return [];
      }
      const relevant = this.topBidsAndDrops.filter((x) => x.totalStandardBidCount > 0);
      return orderByDescending(relevant, (x) => x.successfulStandardBids).slice(0, 25);
    },
    topCounterPicks(): TopBidsAndDropsGameViewModel[] {
      if (!this.topBidsAndDrops) {
        return [];
      }
      const relevant = this.topBidsAndDrops.filter((x) => x.totalCounterPickBidCount > 0);
      return orderByDescending(relevant, (x) => x.successfulCounterPickBids).slice(0, 25);
    },
    topDrops(): TopBidsAndDropsGameViewModel[] {
      if (!this.topBidsAndDrops) {
        return [];
      }
      const relevant = this.topBidsAndDrops.filter((x) => x.totalDropCount > 0);
      return orderByDescending(relevant, (x) => x.successfulDrops).slice(0, 25);
    }
  },
  methods: {
    formatCurrency
  }
});
</script>

<style scoped>
.card-title {
  font-size: 25px;
}

.top-bids-drops-widget-table {
  max-height: 500px;
}

div :deep(.tab-header) {
  margin-bottom: 5px;
}
</style>
