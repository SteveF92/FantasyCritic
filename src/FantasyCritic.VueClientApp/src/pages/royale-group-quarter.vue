<template>
  <div v-if="groupQuarter">
    <div class="publisher-header bg-secondary">
      <h1 class="publisher-name">{{ groupQuarter.groupName }}</h1>
      <dl class="label-value-list fs-5">
        <div>
          <dt>Year/Quarter:</dt>
          <dd>
            <router-link :to="{ name: 'criticsRoyale', params: { year: groupQuarter.year, quarter: groupQuarter.quarter } }">{{ groupQuarter.year }}-Q{{ groupQuarter.quarter }}</router-link>
          </dd>
        </div>
      </dl>
    </div>

    <div class="nav-area">
      <router-link :to="{ name: 'royaleGroup', params: { groupid: groupid } }">Group Overview</router-link>
    </div>

    <div class="standings-header">
      <h2>Standings</h2>
      <nav v-if="allQuarters && selectedYear" class="quarter-selection" aria-label="Quarter">
        <b-dropdown class="btn-group" :text="selectedYear.toString()">
          <b-dropdown-item v-for="y in years" :key="y" :active="selectedYear === y" @click="selectYear(y)">
            {{ y }}
          </b-dropdown-item>
        </b-dropdown>
        <b-dropdown class="btn-group" :text="`Q${quarter}`">
          <b-dropdown-item
            v-for="q in quartersInSelectedYear"
            :key="q.year + '-' + q.quarter"
            :active="q.year === year && q.quarter === quarter"
            :to="{ name: 'royaleGroupQuarter', params: { groupid, year: q.year, quarter: q.quarter } }">
            {{ q.year }}-Q{{ q.quarter }}
          </b-dropdown-item>
        </b-dropdown>
      </nav>
    </div>
    <b-table v-if="groupQuarter.members.length > 0" striped bordered small responsive :items="groupQuarter.members" :fields="standingsFields">
      <template #cell(ranking)="data">
        <template v-if="data.item.ranking">{{ data.item.ranking }}</template>
        <template v-else>--</template>
      </template>
      <template #cell(displayName)="data">
        <router-link :to="{ name: 'royaleHistory', params: { userid: data.item.userID } }">{{ data.item.displayName }}</router-link>
      </template>
      <template #cell(publisherName)="data">
        <template v-if="data.item.publisherID">
          <router-link :to="{ name: 'royalePublisher', params: { publisherid: data.item.publisherID } }">
            {{ data.item.publisherName }}
          </router-link>
        </template>
        <template v-else>
          <span class="text-body-secondary">No publisher yet</span>
        </template>
      </template>
      <template #cell(totalFantasyPoints)="data">
        <template v-if="data.item.hasPublisher">{{ formatScore(data.item.totalFantasyPoints, 2) }}</template>
        <template v-else>--</template>
      </template>
      <template #cell(budget)="data">
        <template v-if="data.item.hasPublisher">{{ formatCurrency(data.item.budget, 2) }}</template>
        <template v-else>--</template>
      </template>
      <template #cell(gamesPurchased)="data">
        <template v-if="data.item.hasPublisher">{{ data.item.gamesPurchased }}</template>
        <template v-else>--</template>
      </template>
      <template #cell(gamesReleased)="data">
        <template v-if="data.item.hasPublisher">{{ data.item.gamesReleased }}</template>
        <template v-else>--</template>
      </template>
    </b-table>
    <p v-else>No members in this group.</p>

    <template v-if="showGroupPointsChart">
      <div class="royale-chart-container">
        <RoyalePublisherGraph :royale-publishers="chartSeries" />
      </div>
    </template>
  </div>
  <b-alert v-else-if="load.errorInfo" variant="danger" :model-value="true">{{ load.errorInfo }}</b-alert>
  <loadingSpinner v-else />
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import type { RouteLocationNormalized } from 'vue-router';
import type { TableField } from 'bootstrap-vue-next';

import { royaleClient, royaleGroupClient, type RoyaleGroupMemberRankedViewModel, type RoyaleGroupQuarterViewModel, type RoyaleYearQuarterViewModel } from '@/api/clients';
import { orderBy } from '@/globalFunctions';
import type { RoyalePublisherGraphSeries } from '@/types/vueTypes';
import { formatCurrency, formatScore } from '@/utilities/formatters';
import LoadingSpinner from '@/components/generic/loadingSpinner.vue';
import RoyalePublisherGraph from '@/components/royale/royalePublisherGraph.vue';
import { useRequest } from '@/composables/useRequest';

definePage({
  name: 'royaleGroupQuarter',
  path: '/royale-group/:groupid/:year/:quarter',
  meta: {
    title: 'Royale Group Quarter',
    isPublic: true
  },
  props: (route: RouteLocationNormalized<'royaleGroupQuarter'>) => {
    const year = Number.parseInt(route.params.year);
    const quarter = Number.parseInt(route.params.quarter);
    if (Number.isInteger(year) && Number.isInteger(quarter)) {
      return { groupid: route.params.groupid, year, quarter };
    }
  }
});

interface RoyaleGroupQuarterData {
  groupQuarter: RoyaleGroupQuarterViewModel | null;
  allQuarters: RoyaleYearQuarterViewModel[] | null;
  selectedYear: number | null;
}

export default defineComponent({
  setup() {
    const standingsFields: TableField<RoyaleGroupMemberRankedViewModel>[] = [
      { key: 'ranking', label: 'Rank', thClass: ['bg-primary', 'ranking-column'], tdClass: 'ranking-column' },
      { key: 'displayName', label: 'Player', thClass: 'bg-primary' },
      { key: 'publisherName', label: 'Publisher', thClass: 'bg-primary' },
      { key: 'totalFantasyPoints', label: 'Total Points', thClass: 'bg-primary' },
      { key: 'budget', label: 'Budget', thClass: 'bg-primary' },
      { key: 'gamesPurchased', label: 'Games Purchased', thClass: 'bg-primary' },
      { key: 'gamesReleased', label: 'Games Released', thClass: 'bg-primary' }
    ];

    return { standingsFields, load: useRequest() };
  },
  components: { RoyalePublisherGraph, LoadingSpinner },
  props: {
    groupid: { type: String, required: true },
    year: { type: Number, required: true },
    quarter: { type: Number, required: true }
  },
  data(): RoyaleGroupQuarterData {
    return {
      groupQuarter: null,
      allQuarters: null,
      selectedYear: null
    };
  },
  computed: {
    years(): number[] {
      if (!this.allQuarters) return [];
      const yearsList = this.allQuarters.map((x) => x.year);
      return orderBy([...new Set(yearsList)], (x) => x);
    },
    quartersInSelectedYear(): RoyaleYearQuarterViewModel[] {
      if (!this.allQuarters) return [];
      return this.allQuarters.filter((q) => q.year === this.selectedYear).sort((a, b) => a.quarter - b.quarter);
    },
    chartSeries(): RoyalePublisherGraphSeries[] {
      if (!this.groupQuarter) {
        return [];
      }
      return this.groupQuarter.members.flatMap((m) => {
        if (!m.hasPublisher || !m.publisherID || !m.publisherName || m.statistics.length === 0) {
          return [];
        }
        return [{ publisherID: m.publisherID, publisherName: m.publisherName, statistics: m.statistics, publisherGames: m.publisherGames }];
      });
    },
    showGroupPointsChart(): boolean {
      return this.chartSeries.length > 0;
    }
  },
  watch: {
    async $route() {
      await this.fetchData();
    }
  },
  async created() {
    await this.fetchData();
  },
  methods: {
    formatCurrency,
    formatScore,
    async fetchData(): Promise<void> {
      this.groupQuarter = null;
      const result = await this.load.makeRequest(
        () => Promise.all([royaleGroupClient.getRoyaleGroupQuarter(this.groupid, this.year, this.quarter), royaleClient.royaleQuarters()]),
        'Something went wrong when fetching this royale group quarter.'
      );
      if (!result.ok) {
        return;
      }

      const [groupQuarter, allQuarters] = result.value;
      this.groupQuarter = groupQuarter;
      this.allQuarters = allQuarters;
      this.selectedYear = this.year;
    },
    selectYear(year: number): void {
      this.selectedYear = year;
    }
  }
});
</script>

<style scoped>
.publisher-header {
  margin-top: 10px;
  border: 2px solid var(--bs-primary);
  padding-left: 5px;
}

.publisher-name {
  display: block;
  max-width: 100%;
  word-wrap: break-word;
}

.nav-area {
  margin-bottom: 10px;
}

.standings-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  flex-wrap: wrap;
  margin-bottom: 5px;
}

.royale-chart-container {
  height: 625px;
  background: #252525;
  border: 1px solid rgba(var(--bs-primary-rgb), 0.35);
  border-radius: 8px;
}

/* Given to b-table through the fields, so BTable renders it. */
:deep(.ranking-column) {
  width: 50px;
  text-align: right;
}
</style>
