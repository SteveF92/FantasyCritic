<template>
  <div class="col-md-10 offset-md-1 col-sm-12">
    <div v-if="groupQuarter">
      <div class="publisher-header bg-secondary">
        <h1 class="publisher-name">{{ groupQuarter.groupName }}</h1>
        <h4>
          Year/Quarter:
          <router-link :to="{ name: 'criticsRoyale', params: { year: groupQuarter.year, quarter: groupQuarter.quarter } }">{{ groupQuarter.year }}-Q{{ groupQuarter.quarter }}</router-link>
        </h4>
      </div>

      <div class="nav-area">
        <router-link :to="{ name: 'royaleGroup', params: { groupid: groupid } }">Group Overview</router-link>
      </div>

      <div v-if="allQuarters && selectedYear" class="quarter-selection">
        <b-dropdown :text="selectedYear.toString()">
          <b-dropdown-item v-for="y in years" :key="y" :active="selectedYear === y" @click="selectYear(y)">
            {{ y }}
          </b-dropdown-item>
        </b-dropdown>
        <b-dropdown :text="`Q${quarter}`">
          <b-dropdown-item
            v-for="q in quartersInSelectedYear"
            :key="q.year + '-' + q.quarter"
            :active="q.year === year && q.quarter === quarter"
            :to="{ name: 'royaleGroupQuarter', params: { groupid, year: q.year, quarter: q.quarter } }">
            {{ q.year }}-Q{{ q.quarter }}
          </b-dropdown-item>
        </b-dropdown>
      </div>

      <h2>Standings</h2>
      <b-table v-if="groupQuarter.members.length > 0" striped bordered small responsive :items="groupQuarter.members" :fields="standingsFields">
        <template #cell(ranking)="data">
          <template v-if="data.item.ranking">{{ data.item.ranking }}</template>
          <template v-else>--</template>
        </template>
        <template #cell(displayName)="data">
          <router-link :to="{ name: 'royaleHistory', params: { userid: data.item.userID } }">{{ data.item.displayName }}</router-link>
        </template>
        <template #cell(publisherName)="data">
          <template v-if="data.item.hasPublisher">
            <router-link :to="{ name: 'royalePublisher', params: { publisherid: data.item.publisherID } }">
              {{ data.item.publisherName }}
            </router-link>
          </template>
          <template v-else>
            <span class="text-muted">No publisher yet</span>
          </template>
        </template>
        <template #cell(totalFantasyPoints)="data">
          <template v-if="data.item.hasPublisher">{{ data.item.totalFantasyPoints }}</template>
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
      <div v-else>
        <p>No members in this group.</p>
      </div>

      <template v-if="showGroupPointsChart">
        <div class="royale-chart-container">
          <RoyalePublisherGraph :royale-publishers="chartSeries" />
        </div>
      </template>
    </div>
    <div v-else-if="notFound">
      <div class="alert alert-warning">Group or quarter not found.</div>
    </div>
    <div v-else class="spinner">
      <font-awesome-icon icon="circle-notch" size="5x" spin :style="{ color: '#D6993A' }" />
    </div>
  </div>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import type { RouteLocationNormalized } from 'vue-router';
import type { TableField } from 'bootstrap-vue-next';

import { royaleClient, royaleGroupClient, type RoyaleGroupMemberRankedViewModel, type RoyaleGroupQuarterViewModel, type RoyaleYearQuarterViewModel } from '@/api/clients';
import { orderBy } from '@/globalFunctions';
import type { RoyalePublisherGraphSeries } from '@/types/vueTypes';
import { formatCurrency } from '@/utilities/formatters';
import RoyalePublisherGraph from '@/components/royalePublisherGraph.vue';

definePage({
  name: 'royaleGroupQuarter',
  meta: {
    title: 'Royale Group Quarter',
    isPublic: true
  },
  path: '/royaleGroup/:groupid/:year/:quarter',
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
  notFound: boolean;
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

    return { standingsFields };
  },
  components: { RoyalePublisherGraph },
  props: {
    groupid: { type: String, required: true },
    year: { type: Number, required: true },
    quarter: { type: Number, required: true }
  },
  data(): RoyaleGroupQuarterData {
    return {
      groupQuarter: null,
      allQuarters: null,
      selectedYear: null,
      notFound: false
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
    async fetchData(): Promise<void> {
      this.notFound = false;
      this.groupQuarter = null;
      try {
        const [groupQuarter, allQuarters] = await Promise.all([royaleGroupClient.getRoyaleGroupQuarter(this.groupid, this.year, this.quarter), royaleClient.royaleQuarters()]);
        this.groupQuarter = groupQuarter;
        this.allQuarters = allQuarters;
        this.selectedYear = this.year;
      } catch {
        this.notFound = true;
      }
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
  border: 2px;
  border-color: #d6993a;
  border-style: solid;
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

.quarter-selection {
  float: right;
  margin-bottom: 10px;
}

.spinner {
  display: flex;
  justify-content: space-around;
}

.group-chart-heading {
  margin-top: 1.5rem;
}

.royale-chart-container {
  height: 625px;
  background: #252525;
  border: 1px solid rgba(214, 153, 58, 0.35);
  border-radius: 8px;
}

/* Given to b-table through the fields, so BTable renders it. */
:deep(.ranking-column) {
  width: 50px;
  text-align: right;
}
</style>
