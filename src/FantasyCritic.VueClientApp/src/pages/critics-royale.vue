<template>
  <nav v-if="royaleYearQuarterOptions && selectedYear" class="button-row quarter-selection" aria-label="Quarter">
    <b-dropdown class="btn-group" :text="selectedYear.toString()">
      <b-dropdown-item v-for="year in years" :key="year" :active="selectedYear === year" @click="selectYear(year)">
        {{ year }}
      </b-dropdown-item>
    </b-dropdown>
    <b-dropdown class="btn-group" :text="`Q${quarter}`">
      <b-dropdown-item
        v-for="royaleYearQuarterOption in quartersInSelectedYear"
        :key="royaleYearQuarterOption.year + '-' + royaleYearQuarterOption.quarter"
        :active="royaleYearQuarterOption.year === year && royaleYearQuarterOption.quarter === quarter"
        :to="{ name: 'criticsRoyale', params: { year: royaleYearQuarterOption.year, quarter: royaleYearQuarterOption.quarter } }">
        {{ royaleYearQuarterOption.year }}-Q{{ royaleYearQuarterOption.quarter }}
      </b-dropdown-item>
    </b-dropdown>
  </nav>
  <h1 class="critic-royale-header-area bg-secondary">
    <img class="critic-royale-header" src="@/assets/critic-royale-logo.svg" alt="Critics Royale" />
  </h1>
  <h1 class="critic-royale-header-area-simple">Critics Royale</h1>

  <template v-if="!userPublisherBusy && !userRoyalePublisherID && royaleYearQuarter && royaleYearQuarter.openForPlay && !royaleYearQuarter.finished">
    <div v-if="isAuth" class="alert alert-info">
      Create your publisher to start playing!
      <b-button v-b-modal="'createRoyalePublisher'" class="login-button" variant="primary">Create Publisher</b-button>
      <createRoyalePublisherForm :royale-year-quarter="royaleYearQuarter"></createRoyalePublisherForm>
    </div>
    <div v-if="!isAuth" class="alert alert-success">
      Sign up or log in to start playing now!
      <span class="button-row d-inline-flex ms-2">
        <b-button variant="info" href="/Account/Login">
          <span>Log In</span>
          <font-awesome-icon icon="sign-in-alt" />
        </b-button>
        <b-button variant="primary" href="/Account/Register">
          <span>Sign Up</span>
          <font-awesome-icon icon="user-plus" />
        </b-button>
      </span>
    </div>
  </template>

  <RoyalePodium v-if="podium && podium.entries.length > 0" :podium="podium" />

  <div class="row royale-leaderboard-row">
    <section class="col-xl-8 col-lg-12">
      <div class="leaderboard-header">
        <h2>Leaderboards {{ year }}-Q{{ quarter }}</h2>
        <b-button v-if="royaleStandings && userRoyalePublisherID" variant="info" :to="{ name: 'royalePublisher', params: { publisherid: userRoyalePublisherID } }">View My Publisher</b-button>
      </div>
      <div v-if="royaleStandings">
        <b-table id="royale-standings-table" striped bordered responsive small :items="royaleStandings" :fields="standingsFields" :per-page="perPage" :current-page="currentPage">
          <template #cell(ranking)="data">
            <template v-if="data.item.ranking">
              {{ data.item.ranking }}
            </template>
            <template v-else>--</template>
          </template>
          <template #cell(publisherName)="data">
            <router-link :to="{ name: 'royalePublisher', params: { publisherid: data.item.publisherID } }">
              {{ data.item.publisherName }}
            </router-link>
          </template>
          <template #cell(playerName)="data">
            <router-link :to="{ name: 'royaleHistory', params: { userid: data.item.userID } }">{{ data.item.playerName }}</router-link>
            <font-awesome-icon v-if="data.item.previousQuarterWinner" v-b-popover.hover.focus="'Reigning Champion'" icon="crown" class="previous-quarter-winner" />
            <font-awesome-icon v-if="data.item.oneTimeWinner && !data.item.previousQuarterWinner" v-b-popover.hover.focus="'Previous Champion'" icon="crown" class="onetime-winner" />
          </template>
          <template #cell(budget)="data">
            <span>{{ formatCurrency(data.item.budget, 2) }}</span>
          </template>
        </b-table>
        <b-pagination v-model="currentPage" :total-rows="rows" :per-page="perPage" aria-controls="royale-standings-table"></b-pagination>
      </div>
      <b-alert v-else-if="load.errorInfo" variant="danger" :model-value="true">{{ load.errorInfo }}</b-alert>
      <loadingSpinner v-else />
    </section>

    <div class="col-xl-4 col-lg-12">
      <RoyaleGroupsWidget
        v-if="year && quarter"
        :my-groups="myGroups"
        :rules-based-groups="rulesBasedGroups"
        :year="year"
        :quarter="quarter"
        :group-search-query="groupSearchQuery"
        :group-search-results="groupSearchResults"
        @search-query-change="onGroupSearchQueryChange"
        @search-request="searchGroups" />
    </div>

    <section v-if="showTopRankedChart" class="col-lg-12 top-publishers-section">
      <h2>Top 10 Publisher Statistics</h2>
      <div class="royale-chart-container framed-box">
        <RoyalePublisherGraph :royale-publishers="topPublishers" />
      </div>
    </section>
  </div>

  <b-modal id="createRoyaleGroupModal" ref="createRoyaleGroupModalRef" title="Create Royale Group" :ok-disabled="!canCreateGroup" @show="resetCreateGroup" @ok="onCreateGroupOk">
    <b-alert v-if="createGroupRequest.errorInfo" variant="danger" :model-value="true">{{ createGroupRequest.errorInfo }}</b-alert>
    <form class="mb-3" @submit.prevent="createGroup">
      <label class="form-label" for="newGroupName">Group Name</label>
      <b-form-input id="newGroupName" v-model="newGroupName" placeholder="Enter a group name"></b-form-input>
    </form>
  </b-modal>

  <CriticsRoyaleInfo class="critics-royale-info" :year="year" :quarter="quarter" />
</template>

<script lang="ts">
import { defineComponent, type PropType } from 'vue';
import { mapState } from 'pinia';
import type { RouteLocationNormalized } from 'vue-router';
import type { BModal, BvTriggerableEvent, TableField } from 'bootstrap-vue-next';

import {
  royaleClient,
  royaleGroupClient,
  type CreateManualRoyaleGroupRequest,
  type RoyaleGroupViewModel,
  type RoyalePodiumViewModel,
  type RoyalePublisherViewModel,
  type RoyaleStandingsViewModel,
  type RoyaleYearQuarterViewModel
} from '@/api/clients';
import { orderBy } from '@/globalFunctions';
import { useAuthStore } from '@/store/authStore';
import { formatCurrency } from '@/utilities/formatters';
import LoadingSpinner from '@/components/generic/loadingSpinner.vue';
import CriticsRoyaleInfo from '@/components/royale/criticsRoyaleInfo.vue';
import CreateRoyalePublisherForm from '@/components/royale/modals/createRoyalePublisherForm.vue';
import RoyaleGroupsWidget from '@/components/royale/royaleGroupsWidget.vue';
import RoyalePodium from '@/components/royale/royalePodium.vue';
import RoyalePublisherGraph from '@/components/royale/royalePublisherGraph.vue';
import { useRequest } from '@/composables/useRequest';
import { parseNumberParam } from '@/router';

definePage({
  name: 'criticsRoyale',
  path: '/critics-royale/:year?/:quarter?',
  meta: {
    title: 'Critics Royale',
    isPublic: true
  },
  props: (route: RouteLocationNormalized<'criticsRoyale'>) => {
    if (!route.params.year || !route.params.quarter) {
      return;
    }

    const parsedYear = parseNumberParam(route.params.year);
    const parsedQuarter = parseNumberParam(route.params.quarter);

    return {
      year: parsedYear,
      quarter: parsedQuarter
    };
  }
});

interface CriticsRoyaleData {
  currentPage: number;
  selectedYear: number | null;
  userRoyalePublisherID: string | null;
  royaleYearQuarter: RoyaleYearQuarterViewModel | null;
  royaleYearQuarterOptions: RoyaleYearQuarterViewModel[] | null;
  royaleStandings: RoyaleStandingsViewModel[] | null;
  topPublishers: RoyalePublisherViewModel[];
  podium: RoyalePodiumViewModel | null;
  userPublisherBusy: boolean;
  groupSearchQuery: string;
  groupSearchResults: RoyaleGroupViewModel[] | null;
  myGroups: RoyaleGroupViewModel[] | null;
  rulesBasedGroups: RoyaleGroupViewModel[] | null;
  newGroupName: string;
}

export default defineComponent({
  setup() {
    const perPage: number = 10;
    const standingsFields: TableField<RoyaleStandingsViewModel>[] = [
      { key: 'ranking', label: 'Rank', thClass: ['bg-primary', 'ranking-column'], tdClass: 'ranking-column' },
      { key: 'publisherName', label: 'Publisher', thClass: 'bg-primary' },
      { key: 'playerName', label: 'Player Name', thClass: 'bg-primary' },
      { key: 'totalFantasyPoints', label: 'Total Points', thClass: 'bg-primary' },
      { key: 'budget', label: 'Budget', thClass: 'bg-primary' },
      { key: 'gamesPurchased', label: 'Games Purchased', thClass: 'bg-primary' },
      { key: 'gamesReleased', label: 'Games Released', thClass: 'bg-primary' }
    ];

    return { perPage, standingsFields, load: useRequest(), createGroupRequest: useRequest() };
  },
  components: {
    CreateRoyalePublisherForm,
    RoyaleGroupsWidget,
    RoyalePodium,
    RoyalePublisherGraph,
    CriticsRoyaleInfo,
    LoadingSpinner
  },
  props: {
    year: { type: Number as PropType<number | null>, default: null },
    quarter: { type: Number as PropType<number | null>, default: null }
  },
  data(): CriticsRoyaleData {
    return {
      currentPage: 1,
      selectedYear: null,
      userRoyalePublisherID: null,
      royaleYearQuarter: null,
      royaleYearQuarterOptions: null,
      royaleStandings: null,
      topPublishers: [],
      podium: null,
      userPublisherBusy: true,
      groupSearchQuery: '',
      groupSearchResults: null,
      myGroups: null,
      rulesBasedGroups: null,
      newGroupName: ''
    };
  },
  computed: {
    ...mapState(useAuthStore, ['isAuth']),
    rows(): number {
      if (!this.royaleStandings) {
        return 0;
      }
      return this.royaleStandings.length;
    },
    years(): number[] {
      if (!this.royaleYearQuarterOptions) {
        return [];
      }
      const yearsList = this.royaleYearQuarterOptions.map((x) => x.year);

      const uniqueYearsList = [...new Set(yearsList)];
      const sortedYears = orderBy(uniqueYearsList, (x) => x);
      return sortedYears;
    },
    quartersInSelectedYear(): RoyaleYearQuarterViewModel[] {
      if (!this.royaleYearQuarterOptions) {
        return [];
      }
      const matchingQuarters = this.royaleYearQuarterOptions
        .filter((entry) => entry.year === this.selectedYear) // Filter objects with the specified 'year'
        .sort((a, b) => a.quarter - b.quarter); // Sort the quarters numerically

      return matchingQuarters;
    },
    showTopRankedChart(): boolean {
      return this.topPublishers.length > 0;
    },
    canCreateGroup(): boolean {
      return this.newGroupName.trim().length > 0 && !this.createGroupRequest.isBusy;
    }
  },
  watch: {
    async $route() {
      await this.initializePage();
    }
  },
  async created() {
    await this.initializePage();
  },
  methods: {
    formatCurrency,
    async initializePage(): Promise<void> {
      this.currentPage = 1;
      this.royaleStandings = null;
      this.topPublishers = [];
      this.podium = null;
      this.userRoyalePublisherID = null;
      this.userPublisherBusy = true;

      if (!this.year || !this.quarter) {
        const quartersResult = await this.load.makeRequest(() => royaleClient.royaleQuarters(), 'Something went wrong when fetching royale quarters.');
        if (!quartersResult.ok) {
          return;
        }

        this.royaleYearQuarterOptions = quartersResult.value;
        const mostRecentQuarter = quartersResult.value[quartersResult.value.length - 1];
        const parameters = {
          year: mostRecentQuarter.year.toString(),
          quarter: mostRecentQuarter.quarter.toString()
        };
        this.$router.replace({ params: parameters });
        return;
      }

      const year = this.year;
      const quarter = this.quarter;
      this.selectedYear = year;
      const result = await this.load.makeRequest(() => royaleClient.royaleData(year, quarter), 'Something went wrong when fetching royale data.');
      if (!result.ok) {
        return;
      }

      const response = result.value;
      this.royaleYearQuarterOptions = response.royaleYearQuarters;
      this.royaleYearQuarter = response.royaleYearQuarter;
      this.royaleStandings = response.royaleStandings;
      this.userRoyalePublisherID = response.userRoyalePublisherID ?? null;
      this.topPublishers = response.topPublishers;
      this.podium = response.podium ?? null;
      this.userPublisherBusy = false;
      await Promise.all([this.fetchMyGroups(), this.fetchRulesBasedGroups()]);
    },
    selectYear(year: number): void {
      this.selectedYear = year;
    },
    async fetchMyGroups(): Promise<void> {
      if (!this.isAuth) return;
      try {
        this.myGroups = await royaleGroupClient.getGroupsForUser();
      } catch {
        this.myGroups = [];
      }
    },
    async fetchRulesBasedGroups(): Promise<void> {
      try {
        this.rulesBasedGroups = await royaleGroupClient.getRulesBasedGroups();
      } catch {
        this.rulesBasedGroups = [];
      }
    },
    async searchGroups(): Promise<void> {
      const query = (this.groupSearchQuery || '').trim();
      if (query.length < 2) {
        this.groupSearchResults = null;
        return;
      }
      try {
        this.groupSearchResults = await royaleGroupClient.searchRoyaleGroups(query);
      } catch {
        this.groupSearchResults = [];
      }
    },
    resetCreateGroup(): void {
      this.newGroupName = '';
      this.createGroupRequest.reset();
    },
    async onCreateGroupOk(bvModalEvent: BvTriggerableEvent): Promise<void> {
      bvModalEvent.preventDefault();
      await this.createGroup();
    },
    async createGroup(): Promise<void> {
      if (!this.canCreateGroup) {
        return;
      }

      const request: CreateManualRoyaleGroupRequest = { groupName: this.newGroupName.trim() };
      const result = await this.createGroupRequest.makeRequest(() => royaleGroupClient.createManualRoyaleGroup(request), 'Failed to create group.');
      if (!result.ok) {
        return;
      }

      (this.$refs.createRoyaleGroupModalRef as InstanceType<typeof BModal> | undefined)?.hide();
      this.$router.push({ name: 'royaleGroup', params: { groupid: result.value.groupID } });
    },
    onGroupSearchQueryChange(value: string): void {
      this.groupSearchQuery = value;
    }
  }
});
</script>
<style scoped>
.leaderboard-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  flex-wrap: wrap;
  margin-bottom: 5px;
}

.critic-royale-header-area {
  margin-top: 10px;
  margin-bottom: 10px;
  display: flex;
  justify-content: center;
  margin-right: 25%;
  margin-left: 25%;
  border-radius: 5px;
}

.critic-royale-header {
  height: 220px;
}

@media only screen and (max-width: 1000px) {
  .critic-royale-header-area {
    display: none;
  }
}

@media only screen and (min-width: 1001px) {
  .critic-royale-header-area-simple {
    display: none;
  }
}

.royale-leaderboard-row {
  margin-top: 5px;
}

.login-button {
  margin-left: 15px;
}

.quarter-selection {
  float: right;
}

.previous-quarter-winner {
  margin-left: 4px;
  color: var(--bs-primary);
}

.onetime-winner {
  margin-left: 4px;
  color: white;
}

.royale-chart-container {
  height: 625px;
  background: #252525;
  margin-top: 10px;
}

.top-publishers-section {
  margin-top: 20px;
}

.critics-royale-info {
  margin-top: 20px;
}

/* Given to b-table through the fields, so BTable renders it. */
:deep(.ranking-column) {
  width: 50px;
  text-align: right;
}
</style>
