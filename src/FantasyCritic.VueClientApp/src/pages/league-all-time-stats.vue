<template>
  <div class="col-md-10 offset-md-1 col-sm-12">
    <b-alert v-if="errorInfo" variant="danger" :model-value="true">{{ errorInfo }}</b-alert>

    <div v-if="forbidden">
      <div class="alert alert-danger" role="alert">You do not have permission to view this league.</div>
    </div>

    <div v-if="league && !league.publicLeague && !(league.userIsInLeague || league.outstandingInvite)" class="alert alert-warning" role="info">You are viewing a private league.</div>

    <div v-if="leagueAllTimeStats && league">
      <h1>{{ league.leagueName }} All Time Stats</h1>
      <div v-if="canDownloadFullLeagueArchive" class="my-2">
        <b-button variant="info" @click="downloadFullLeagueArchive">
          <font-awesome-icon icon="download" />
          Download full league data (ZIP)
        </b-button>
      </div>
      <hr />
      <div v-if="league.years.length > 2">
        <h2>Player Stats</h2>
        <b-table v-model:sort-by="playerSortBy" :items="leagueAllTimeStats.playerAllTimeStats" :fields="playerStatFields" bordered small responsive striped>
          <template #cell(playerName)="data">
            <div>{{ data.item.playerName }}</div>
            <div class="won-years">
              <span v-for="year in data.item.yearsWon" :key="year" class="badge bg-success">
                <font-awesome-icon icon="crown" class="year-winner-crown" />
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

        <div class="hall-of-fame">
          <div class="hall-of-fame-lists">
            <hallOfFameSection v-for="hallOfFameList in leagueAllTimeStats.hallOfFameGameLists" :key="hallOfFameList.name" :hallOfFameList="hallOfFameList"></hallOfFameSection>
          </div>
        </div>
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
      </div>
      <div v-else>
        <b-alert variant="warning" :model-value="true">This page is not available until you have completed at least two years of playing!</b-alert>
      </div>
    </div>
  </div>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import type { BTableSortBy, TableField } from 'bootstrap-vue-next';

import { leagueClient, type AllTimeStatsPublisherViewModel, type LeagueAllTimeStatsResponse, type LeaguePlayerAllTimeStatsResponse, type LeagueViewModel } from '@/api/clients';
import { numericComparer, ordinal_suffix_of } from '@/globalFunctions';
import { getApiErrorMessage } from '@/utilities/apiError';
import { formatScore } from '@/utilities/formatters';
import HallOfFameSection from '@/components/hallOfFameSection.vue';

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
  errorInfo: string;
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

    return { playerStatFieldsInternal, publisherFields };
  },
  components: { HallOfFameSection },
  props: {
    leagueid: { type: String, required: true }
  },
  data(): LeagueAllTimeStatsData {
    return {
      errorInfo: '',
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
    $route(to, from) {
      if (to.path !== from.path) {
        this.initializePage();
      }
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
      this.errorInfo = '';
      try {
        this.leagueAllTimeStats = await leagueClient.getLeagueAllTimeStats(this.leagueid);
      } catch (error) {
        this.errorInfo = getApiErrorMessage(error, 'Failed to load league all time stats.');
      }
    }
  }
});
</script>

<style scoped>
.won-years span {
  margin-right: 2px;
}

.year-winner-crown {
  color: #d6993a;
}

.hall-of-fame-lists {
  display: flex;
  flex-direction: column;
  gap: 50px;
  margin-bottom: 50px;
}
</style>
