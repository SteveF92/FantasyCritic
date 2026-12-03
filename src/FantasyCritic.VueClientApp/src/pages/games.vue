<template>
  <div class="header-flex">
    <h1>Master Games List</h1>

    <div class="selector-area">
      <label for="master-games-year" class="visually-hidden">Year</label>
      <b-form-select id="master-games-year" v-model="selectedYear" :options="selectableYears" class="year-selector" @update:model-value="changeYear" />
    </div>
  </div>
  <hr />
  <b-alert v-if="loadLeagues.errorInfo" variant="danger" :model-value="true">{{ loadLeagues.errorInfo }}</b-alert>
  <b-alert v-if="load.errorInfo" variant="danger" :model-value="true">{{ load.errorInfo }}</b-alert>
  <nav aria-label="Master games">
    <ul class="master-games-nav" role="list">
      <li v-for="(item, index) in navItems" :key="item.label">
        <router-link :to="item.to" class="text-primary">{{ item.label }}</router-link
        ><span v-if="index < navItems.length - 1" class="master-games-nav-sep" aria-hidden="true">|</span>
      </li>
    </ul>
  </nav>

  <div class="special-selectors text-well">
    <div v-if="isPlusUser">
      <div class="d-flex flex-wrap align-items-center gap-2">
        <label for="master-games-league" class="form-label mb-0">View Games for League</label>
        <b-form-select id="master-games-league" v-model="selectedLeague" class="league-selector" @update:model-value="fetchGamesForYear">
          <template #first>
            <option :value="null">-- none --</option>
          </template>
          <option v-for="league in myLeaguesForYear" :key="league.leagueID" :value="league">
            {{ league.leagueName }}
          </option>
        </b-form-select>
      </div>
      <b-button v-show="selectedLeague && (eligibilityFilter || takenStatusFilter)" variant="info" class="clear-league-filter-button" @click="clearLeagueFilter">Clear League Filter</b-button>
      <b-form-group v-show="selectedLeague" class="mb-3">
        <b-form-radio v-model="eligibilityFilter" value="eligibleOnly">Show only eligible games</b-form-radio>
        <b-form-radio v-model="eligibilityFilter" value="eligibleInOpenSlotOnly">Show only games eligible in open slot</b-form-radio>
        <b-form-radio v-model="eligibilityFilter" value="ineligibleOnly">Show only ineligible games</b-form-radio>
      </b-form-group>
      <b-form-group v-show="selectedLeague" class="mb-3">
        <b-form-radio v-model="takenStatusFilter" value="taken">Show only games currently taken</b-form-radio>
        <b-form-radio v-model="takenStatusFilter" value="notTaken">Show only games not currently taken</b-form-radio>
      </b-form-group>
    </div>
    <b-form-checkbox v-model="unreleasedOnlyFilter">Show only unreleased games</b-form-checkbox>
  </div>

  <masterGamesTable v-if="!load.isBusy && !load.errorInfo" :master-games="gamesToShow" :show-year-stats="selectedYearIsOpenForPlayOrFinished"></masterGamesTable>
  <loadingSpinner v-else-if="load.isBusy" />
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapState } from 'pinia';
import { type RouteLocationRaw } from 'vue-router';

import { gameClient, leagueClient, type LeagueWithStatusViewModel, type MasterGameYearViewModel, type PossibleMasterGameYearViewModel } from '@/api/clients';
import { useAuthStore } from '@/store/authStore';
import { useInterLeagueStore } from '@/store/interLeagueStore';
import MasterGamesTable from '@/components/games/masterGamesTable.vue';
import LoadingSpinner from '@/components/generic/loadingSpinner.vue';
import { useRequest } from '@/composables/useRequest';

definePage({
  name: 'games',
  meta: {
    title: 'Games',
    isPublic: true
  }
});

interface NavButton {
  to: RouteLocationRaw;
  label: string;
}

interface GamesData {
  selectedYear: number;
  eligibilityFilter: string | null;
  takenStatusFilter: string | null;
  unreleasedOnlyFilter: boolean;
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
    MasterGamesTable,
    LoadingSpinner
  },
  data(): GamesData {
    return {
      selectedYear: useInterLeagueStore().supportedYears.filter((x) => x.openForPlay)[0].year,
      eligibilityFilter: null,
      takenStatusFilter: null,
      unreleasedOnlyFilter: false,
      flatMasterGameYears: null,
      possibleMasterGameYears: null,
      myLeaguesForYear: [],
      selectedLeague: null
    };
  },
  computed: {
    ...mapState(useAuthStore, ['isPlusUser', 'isAuth']),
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
    gamesToShow(): MasterGameYearViewModel[] {
      if (this.flatMasterGameYears) {
        if (!this.unreleasedOnlyFilter) {
          return this.flatMasterGameYears;
        }

        return this.flatMasterGameYears.filter((x) => !x.isReleased);
      }

      if (this.possibleMasterGameYears) {
        let filteredGames = this.possibleMasterGameYears;
        if (this.eligibilityFilter === 'eligibleOnly') {
          filteredGames = filteredGames.filter((x) => x.isEligible);
        } else if (this.eligibilityFilter === 'eligibleInOpenSlotOnly') {
          filteredGames = filteredGames.filter((x) => x.isEligibleInOpenSlot);
        } else if (this.eligibilityFilter === 'ineligibleOnly') {
          filteredGames = filteredGames.filter((x) => !x.isEligible);
        }

        if (this.takenStatusFilter === 'taken') {
          filteredGames = filteredGames.filter((x) => x.taken);
        } else if (this.takenStatusFilter === 'notTaken') {
          filteredGames = filteredGames.filter((x) => !x.taken);
        }

        if (this.unreleasedOnlyFilter) {
          filteredGames = filteredGames.filter((x) => !x.isReleased);
        }

        const flattenedGames = filteredGames.map((v) => v.masterGame);
        return flattenedGames;
      }

      return [];
    },
    selectedYearIsOpenForPlayOrFinished(): boolean {
      const selectedYear = this.supportedYears.filter((x) => x.year === this.selectedYear)[0];
      return selectedYear.openForPlay || selectedYear.finished;
    }
  },
  async created() {
    await Promise.all([this.fetchGamesForYear(), this.fetchMyLeaguesForYear()]);
  },
  methods: {
    async fetchGamesForYear(): Promise<void> {
      this.flatMasterGameYears = null;
      this.possibleMasterGameYears = null;

      const year = this.selectedYear;
      const league = this.selectedLeague;
      if (!league) {
        const result = await this.load.makeRequest(() => gameClient.masterGameYearAll(year), 'Something went wrong when loading the games.');
        if (result.ok) {
          this.flatMasterGameYears = result.value;
        }
        return;
      }

      const result = await this.load.makeRequest(() => gameClient.masterGameYearInLeagueContext(year, league.leagueID), 'Something went wrong when loading the games.');
      if (result.ok) {
        this.possibleMasterGameYears = result.value;
      }
    },
    async fetchMyLeaguesForYear(): Promise<void> {
      this.myLeaguesForYear = [];
      if (!this.isAuth) {
        return;
      }

      const result = await this.loadLeagues.makeRequest(() => leagueClient.myLeagues(this.selectedYear), 'Something went wrong when loading your leagues.');
      if (result.ok) {
        this.myLeaguesForYear = result.value.filter((x) => !x.testLeague && !x.userIsFollowingLeague && x.userIsActiveInMostRecentYearForLeague && x.leagueIsActiveInActiveYear);
      }
    },
    async changeYear() {
      this.selectedLeague = null;
      this.eligibilityFilter = null;
      this.takenStatusFilter = null;
      await Promise.all([this.fetchGamesForYear(), this.fetchMyLeaguesForYear()]);
    },
    clearLeagueFilter() {
      this.eligibilityFilter = null;
      this.takenStatusFilter = null;
      this.unreleasedOnlyFilter = false;
    }
  }
});
</script>

<style scoped>
.header-flex {
  display: flex;
  justify-content: space-between;
  flex-wrap: wrap;
}

.selector-area {
  display: flex;
  align-items: flex-start;
}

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

.league-selector {
  width: 250px;
}

.special-selectors {
  margin: 10px;
  flex-wrap: wrap;
}

.special-selectors div {
  margin-right: 10px;
}

.clear-league-filter-button {
  margin-top: 10px;
  margin-bottom: 10px;
}
</style>
