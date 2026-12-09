<template>
  <b-alert v-if="load.errorInfo" variant="danger" :model-value="true">{{ load.errorInfo }}</b-alert>
  <div v-else-if="forbidden" class="alert alert-danger">You do not have permission to view this league.</div>
  <template v-else-if="leagueAllTimeStats && league">
    <div v-if="!league.publicLeague && !(league.userIsInLeague || league.outstandingInvite)" class="alert alert-warning">You are viewing a private league.</div>

    <header class="page-header">
      <div>
        <h1>{{ league.leagueName }} All Time Stats</h1>
        <router-link :to="{ name: 'league', params: { leagueid: league.leagueID, year: league.activeYear } }"><span aria-hidden="true">←</span> Back to League</router-link>
      </div>
    </header>
    <template v-if="league.years.length > 2">
      <section>
        <h2>Player Stats</h2>
        <b-table v-model:sort-by="playerSortBy" :items="leagueAllTimeStats.playerAllTimeStats" :fields="playerStatFields" bordered small responsive striped>
          <template #cell(playerName)="data">
            <div>{{ data.item.playerName }}</div>
            <div class="won-years">
              <span v-for="year in data.item.yearsWon" :key="year" class="badge bg-success">
                <font-awesome-icon icon="crown" class="text-primary" />
                {{ year }}
              </span>
            </div>
          </template>
          <template #cell(totalFantasyPoints)="data">
            {{ formatScore(data.item.totalFantasyPoints, 2) }}
          </template>
          <template #cell(averageFinishRanking)="data">
            {{ formatScore(data.item.averageFinishRanking, 2) }}
          </template>
          <template #cell(averageFantasyPoints)="data">
            {{ formatScore(data.item.averageFantasyPoints, 2) }}
          </template>
          <template #cell(averageCriticScore)="data">
            {{ formatScore(data.item.averageCriticScore, 2) }}
          </template>
        </b-table>
      </section>

      <div class="hall-of-fame-lists">
        <hallOfFameSection v-for="hallOfFameList in leagueAllTimeStats.hallOfFameGameLists" :key="hallOfFameList.name" :hallOfFameList="hallOfFameList"></hallOfFameSection>
      </div>
      <section>
        <h2>Individual Year Stats</h2>
        <b-table v-model:sort-by="individualSortBy" :items="leagueAllTimeStats.publishers" :fields="publisherFields" bordered small responsive striped>
          <template #cell(publisherName)="data">
            <router-link :to="{ name: 'publisher', params: { publisherid: data.item.publisherID } }">
              {{ data.item.publisherName }}
            </router-link>
          </template>
          <template #cell(year)="data">
            <router-link :to="{ name: 'league', params: { leagueid: league.leagueID, year: data.item.year } }">
              {{ data.item.year }}
            </router-link>
          </template>
          <template #cell(ranking)="data">
            <span class="standings-position">{{ ordinal_suffix_of(data.item.ranking) }}</span>
          </template>
          <template #cell(totalFantasyPoints)="data">
            {{ formatScore(data.item.totalFantasyPoints, 2) }}
          </template>
          <template #cell(averageCriticScore)="data">
            {{ formatScore(data.item.averageCriticScore, 2) }}
          </template>
        </b-table>
      </section>
    </template>
    <div v-else class="alert alert-warning">This page is not available until you have completed at least two years of playing!</div>

    <b-button v-if="canDownloadFullLeagueArchive" variant="info" @click="downloadFullLeagueArchive">
      <font-awesome-icon icon="download" />
      Download full league data (ZIP)
    </b-button>
  </template>
  <loadingSpinner v-else />
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import type { BTableSortBy, TableField } from 'bootstrap-vue-next';

import { ApiException, leagueClient, type AllTimeStatsPublisherViewModel, type LeagueAllTimeStatsResponse, type LeaguePlayerAllTimeStatsResponse, type LeagueViewModel } from '@/api/clients';
import { numericComparer, ordinal_suffix_of } from '@/globalFunctions';
import { formatScore } from '@/utilities/formatters';
import LoadingSpinner from '@/components/generic/loadingSpinner.vue';
import HallOfFameSection from '@/components/leagueAllTimeStats/hallOfFameSection.vue';
import { useRequest } from '@/composables/useRequest';

definePage({
  name: 'leagueAllTimeStats',
  path: '/league-all-time-stats/:leagueid',
  meta: {
    title: 'League All-Time Stats',
    isPublic: true
  },
  props: true
});

interface LeagueAllTimeStatsData {
  forbidden: boolean;
  leagueAllTimeStats: LeagueAllTimeStatsResponse | null;
  playerSortBy: BTableSortBy[];
  individualSortBy: BTableSortBy[];
}

export default defineComponent({
  setup() {
    const playerStatFieldsInternal: TableField<LeaguePlayerAllTimeStatsResponse>[] = [
      { key: 'playerName', label: 'User', thClass: 'bg-primary', sortable: true },
      { key: 'yearsPlayedIn', label: 'Years Played In', thClass: 'bg-primary', sortable: true },
      { key: 'yearsWon.length', accessor: (player) => player.yearsWon.length, label: 'Years Won', thClass: 'bg-primary', sortable: true, sortCompare: numericComparer },
      { key: 'totalFantasyPoints', label: 'Points', thClass: 'bg-primary', sortable: true, sortCompare: numericComparer },
      { key: 'gamesReleased', label: 'Games Released', thClass: 'bg-primary', sortable: true },
      { key: 'averageFinishRanking', label: 'Average Rank', thClass: 'bg-primary', sortable: true, sortCompare: numericComparer },
      { key: 'averageFantasyPoints', label: 'Average Fantasy Points', thClass: 'bg-primary', sortable: true, sortCompare: numericComparer },
      { key: 'averageCriticScore', label: 'Average Critic Score', thClass: 'bg-primary', sortable: true, sortCompare: numericComparer },
      { key: 'timesCounterPicked', label: 'Times Counter Picked', thClass: 'bg-primary', sortable: true }
    ];

    const publisherFields: TableField<AllTimeStatsPublisherViewModel>[] = [
      { key: 'playerName', label: 'User', thClass: 'bg-primary', sortable: true },
      { key: 'year', label: 'Year', thClass: 'bg-primary', sortable: true },
      { key: 'publisherName', label: 'Publisher', thClass: 'bg-primary' },
      { key: 'ranking', label: 'Rank', thClass: 'bg-primary', sortable: true },
      { key: 'totalFantasyPoints', label: 'Points', thClass: 'bg-primary', sortable: true, sortCompare: numericComparer },
      { key: 'gamesReleased', label: 'Games Released', thClass: 'bg-primary', sortable: true },
      { key: 'averageCriticScore', label: 'Average Critic Score', thClass: 'bg-primary', sortable: true, sortCompare: numericComparer }
    ];

    return { playerStatFieldsInternal, publisherFields, load: useRequest() };
  },
  components: { HallOfFameSection, LoadingSpinner },
  props: {
    leagueid: { type: String, required: true }
  },
  data(): LeagueAllTimeStatsData {
    return {
      forbidden: false,
      leagueAllTimeStats: null,
      playerSortBy: [{ key: 'totalFantasyPoints', order: 'desc' }],
      individualSortBy: [{ key: 'totalFantasyPoints', order: 'desc' }]
    };
  },
  computed: {
    league(): LeagueViewModel | undefined {
      return this.leagueAllTimeStats?.league;
    },
    canDownloadFullLeagueArchive(): boolean {
      const league = this.leagueAllTimeStats?.league;
      return !!league && (league.userIsInLeague || league.isManager);
    },
    playerStatFields(): TableField<LeaguePlayerAllTimeStatsResponse>[] {
      if (!this.leagueAllTimeStats) {
        throw new Error('League all time stats are not loaded.');
      }

      const yearsPlayedIn = this.leagueAllTimeStats.playerAllTimeStats.map((x) => x.yearsPlayedIn);
      const allSameYearsPlayed = yearsPlayedIn.every((x) => x === yearsPlayedIn[0]);
      if (!allSameYearsPlayed) {
        return this.playerStatFieldsInternal;
      }

      return this.playerStatFieldsInternal.slice(0, 1).concat(this.playerStatFieldsInternal.slice(2));
    }
  },
  watch: {
    leagueid() {
      this.initializePage();
    }
  },
  async created() {
    await this.initializePage();
  },
  methods: {
    formatScore,
    ordinal_suffix_of,
    downloadFullLeagueArchive(): void {
      window.location.href = `/api/league/DownloadConsolidatedLeagueData/${this.leagueid}`;
    },
    async initializePage(): Promise<void> {
      this.forbidden = false;
      this.leagueAllTimeStats = null;
      const result = await this.load.makeRequest(() => this.fetchAllTimeStats(), 'Failed to load league all time stats.');
      if (!result.ok) {
        return;
      }

      if (!result.value) {
        this.forbidden = true;
        return;
      }

      this.leagueAllTimeStats = result.value;
    },
    async fetchAllTimeStats(): Promise<LeagueAllTimeStatsResponse | null> {
      try {
        return await leagueClient.getLeagueAllTimeStats(this.leagueid);
      } catch (error) {
        if (ApiException.isApiException(error) && (error.status === 401 || error.status === 403)) {
          return null;
        }

        throw error;
      }
    }
  }
});
</script>

<style scoped>
.won-years span {
  margin-right: 2px;
}

.hall-of-fame-lists {
  display: flex;
  flex-direction: column;
  gap: 50px;
  margin-bottom: 50px;
}
</style>
