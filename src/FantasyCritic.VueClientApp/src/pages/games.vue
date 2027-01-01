<template>
  <header class="page-header">
    <h1>Master Games List</h1>

    <div>
      <label for="master-games-year" class="visually-hidden">Year</label>
      <b-form-select id="master-games-year" v-model="selectedYear" :options="selectableYears" class="year-selector" @update:model-value="changeYear" />
    </div>
  </header>
  <b-alert v-if="loadLeagues.errorInfo" variant="danger" :model-value="true">{{ loadLeagues.errorInfo }}</b-alert>
  <b-alert v-if="load.errorInfo" variant="danger" :model-value="true">{{ load.errorInfo }}</b-alert>
  <nav aria-label="Master Games">
    <ul class="master-games-nav" role="list">
      <li v-for="(item, index) in navItems" :key="item.label">
        <router-link :to="item.to" class="text-primary">{{ item.label }}</router-link
        ><span v-if="index < navItems.length - 1" class="master-games-nav-sep" aria-hidden="true">|</span>
      </li>
    </ul>
  </nav>

  <!-- From xl, as the panel expects, the filters are a column beside the table; below it, a panel above it. While a list
       loads, or if it fails to, the panel stays, so the league just chosen is still there to change. -->
  <div class="master-games-layout">
    <masterGameFilterPanel
      :filters="filters"
      :leagues="myLeaguesForYear"
      :selected-league="selectedLeague"
      :league-filters="leagueFilters"
      :matching-games="filteredGames.length"
      :total-games="totalGames"
      :loading="load.isBusy"
      @change-filters="changeFilters"
      @change-league-filters="changeLeagueFilters"
      @change-league="changeLeague"
      @reset-filters="resetFilters" />
    <masterGamesTable :master-games="filteredGames" :total-games="totalGames" :show-year-stats="selectedYearIsOpenForPlayOrFinished" :loading="load.isBusy" />
  </div>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapState } from 'pinia';
import { type LocationQuery, type LocationQueryRaw, type RouteLocationRaw } from 'vue-router';

import { gameClient, leagueClient, type LeagueWithStatusViewModel, type MasterGameYearViewModel, type PossibleMasterGameYearViewModel } from '@/api/clients';
import { useAuthStore } from '@/store/authStore';
import { useInterLeagueStore } from '@/store/interLeagueStore';
import {
  defaultLeagueGameFilters,
  defaultMasterGameFilters,
  filtersFromQuery,
  leagueGameMatchesFilters,
  masterGameFilterQueryKeys,
  masterGameMatchesFilters,
  queryFromFilters,
  sameQuery,
  type LeagueGameFilters,
  type MasterGameFilters
} from '@/utilities/masterGameFilters';
import MasterGameFilterPanel from '@/components/games/masterGameFilterPanel.vue';
import MasterGamesTable from '@/components/games/masterGamesTable.vue';
import { useRequest } from '@/composables/useRequest';

definePage({
  name: 'games',
  meta: {
    title: 'Games',
    isPublic: true,
    keepScrollOnQueryChange: true
  }
});

interface NavButton {
  to: RouteLocationRaw;
  label: string;
}

interface GamesData {
  selectedYear: number;
  // For every list, and kept in the URL
  filters: MasterGameFilters;
  // Only for a league's list, and left out of the URL, as the league is
  leagueFilters: LeagueGameFilters;
  flatMasterGameYears: MasterGameYearViewModel[] | null;
  possibleMasterGameYears: PossibleMasterGameYearViewModel[] | null;
  myLeaguesForYear: LeagueWithStatusViewModel[];
  selectedLeague: LeagueWithStatusViewModel | null;
}

const loggedInNavItems: NavButton[] = [
  { to: { name: 'masterGameRequest' }, label: 'Request Game' },
  { to: { name: 'masterGameChangeRequest' }, label: 'Suggest Correction' }
];

const unconditionalNavItems: NavButton[] = [
  { to: { name: 'gameChanges' }, label: 'Recent Changes' },
  { to: { name: 'mostDesiredReviews' }, label: 'Most Desired Reviews' },
  { to: { name: 'advancedGameStats' }, label: 'Advanced Stats' },
  { to: { name: 'topBidsAndDrops' }, label: 'Top Bids/Drops' }
];

export default defineComponent({
  setup() {
    return { load: useRequest(), loadLeagues: useRequest() };
  },
  components: {
    MasterGameFilterPanel,
    MasterGamesTable
  },
  data(): GamesData {
    return {
      selectedYear: useInterLeagueStore().supportedYears.filter((x) => x.openForPlay)[0].year,
      filters: defaultMasterGameFilters(),
      leagueFilters: defaultLeagueGameFilters(),
      flatMasterGameYears: null,
      possibleMasterGameYears: null,
      myLeaguesForYear: [],
      selectedLeague: null
    };
  },
  computed: {
    ...mapState(useAuthStore, ['isAuth']),
    ...mapState(useInterLeagueStore, ['supportedYears']),
    selectableYears(): number[] {
      return this.supportedYears.map((x) => x.year);
    },
    navItems(): NavButton[] {
      const items: NavButton[] = [];
      if (this.isAuth) {
        items.push(...loggedInNavItems);
      }
      items.push(...unconditionalNavItems);
      return items;
    },
    filterQuery(): LocationQueryRaw {
      return queryFromFilters(this.filters);
    },
    totalGames(): number {
      return (this.possibleMasterGameYears ?? this.flatMasterGameYears ?? []).length;
    },
    filteredGames(): MasterGameYearViewModel[] {
      const games = this.possibleMasterGameYears
        ? this.possibleMasterGameYears.filter((x) => leagueGameMatchesFilters(x, this.leagueFilters)).map((x) => x.masterGame)
        : (this.flatMasterGameYears ?? []);
      return games.filter((x) => masterGameMatchesFilters(x, this.filters));
    },
    selectedYearIsOpenForPlayOrFinished(): boolean {
      const selectedYear = this.supportedYears.filter((x) => x.year === this.selectedYear)[0];
      return selectedYear.openForPlay || selectedYear.finished;
    }
  },
  watch: {
    // Replaced, not pushed, so filtering adds no history: Back still leaves the page, and coming back restores the filters.
    filterQuery(filterQuery: LocationQueryRaw) {
      if (!this.isOwnRoute()) {
        return;
      }

      const otherQuery = Object.fromEntries(Object.entries(this.$route.query).filter(([key]) => !(masterGameFilterQueryKeys as readonly string[]).includes(key)));
      const query = { ...otherQuery, ...filterQuery };
      if (!sameQuery(query, this.$route.query)) {
        this.$router.replace({ query });
      }
    },
    // As when the menu's Games link is followed from a filtered list
    '$route.query'(query: LocationQuery) {
      if (this.isOwnRoute()) {
        this.applyQuery(query);
      }
    }
  },
  async created() {
    this.applyQuery(this.$route.query);
    await Promise.all([this.fetchGamesForYear(), this.fetchMyLeaguesForYear()]);
  },
  methods: {
    // Leaving changes the route before this page goes, and the new page's query isn't ours.
    isOwnRoute(): boolean {
      return this.$route.name === 'games';
    },
    applyQuery(query: LocationQuery) {
      const filters = filtersFromQuery(query, new Set(useInterLeagueStore().allTags.map((x) => x.name)));
      if (!sameQuery(queryFromFilters(filters), this.filterQuery)) {
        this.filters = filters;
      }
    },
    async fetchGamesForYear(): Promise<void> {
      this.flatMasterGameYears = null;
      this.possibleMasterGameYears = null;

      const year = this.selectedYear;
      const league = this.selectedLeague;
      if (!league) {
        const result = await this.load.makeRequest(() => gameClient.masterGameYearAll(year), 'Something went wrong when fetching games.');
        if (result.ok) {
          this.flatMasterGameYears = result.value;
        }
        return;
      }

      const result = await this.load.makeRequest(() => gameClient.masterGameYearInLeagueContext(year, league.leagueID), 'Something went wrong when fetching games.');
      if (result.ok) {
        this.possibleMasterGameYears = result.value;
      }
    },
    async fetchMyLeaguesForYear(): Promise<void> {
      this.myLeaguesForYear = [];
      if (!this.isAuth) {
        return;
      }

      const result = await this.loadLeagues.makeRequest(() => leagueClient.myLeagues(this.selectedYear), 'Something went wrong when fetching your leagues.');
      if (result.ok) {
        this.myLeaguesForYear = result.value.filter((x) => !x.testLeague && !x.userIsFollowingLeague && x.userIsActiveInMostRecentYearForLeague && x.leagueIsActiveInActiveYear);
      }
    },
    async changeYear() {
      this.selectedLeague = null;
      this.clearLeagueFilters();
      await Promise.all([this.fetchGamesForYear(), this.fetchMyLeaguesForYear()]);
    },
    async changeLeague(league: LeagueWithStatusViewModel | null) {
      this.selectedLeague = league;
      await this.fetchGamesForYear();
    },
    changeFilters(changes: Partial<MasterGameFilters>) {
      this.filters = { ...this.filters, ...changes };
    },
    changeLeagueFilters(changes: Partial<LeagueGameFilters>) {
      this.leagueFilters = { ...this.leagueFilters, ...changes };
    },
    clearLeagueFilters() {
      this.leagueFilters = defaultLeagueGameFilters();
    },
    // The league stays: it is which list to show, not a filter on it
    resetFilters() {
      this.filters = defaultMasterGameFilters();
      this.clearLeagueFilters();
    }
  }
});
</script>

<style scoped>
.year-selector {
  width: 100px;
}

.master-games-nav {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: center;
  gap: 0.35rem;
  margin-bottom: 1rem;
  padding-left: 0;
  list-style: none;
  font-size: 1.05rem;
}

.master-games-nav-sep {
  margin-left: 0.35rem;
  color: var(--bs-gray-600);
  user-select: none;
}

@media (min-width: 1200px) {
  .master-games-layout {
    display: grid;
    grid-template-columns: 18rem minmax(0, 1fr);
    gap: 1rem;
    align-items: start;
  }
}
</style>
