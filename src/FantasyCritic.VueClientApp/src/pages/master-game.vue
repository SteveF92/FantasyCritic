<template>
  <b-alert v-if="loadGame.errorInfo" variant="danger" :model-value="true">{{ loadGame.errorInfo }}</b-alert>
  <b-alert v-if="loadChangeLog.errorInfo" variant="danger" :model-value="true">{{ loadChangeLog.errorInfo }}</b-alert>
  <b-alert v-if="loadYears.errorInfo" variant="danger" :model-value="true">{{ loadYears.errorInfo }}</b-alert>
  <b-alert v-if="loadLeagues.errorInfo" variant="danger" :model-value="true">{{ loadLeagues.errorInfo }}</b-alert>
  <template v-if="masterGame">
    <!-- The game itself: its cover beside its name and details from md, above them on a phone -->
    <section class="text-well game-hero">
      <div class="game-hero-image">
        <div v-if="ggLink && ggCoverArtLink" class="gg-image-area">
          <img v-if="ggCoverArtLink" :src="ggCoverArtLink" alt="Cover Image" class="game-image" />
          <a :href="ggLink" target="_blank">
            <strong>
              Image Provided by GG|
              <font-awesome-icon icon="external-link-alt" />
            </strong>
          </a>
        </div>
        <div v-else class="no-game-image-area">
          <font-awesome-layers v-if="!masterGame.ggCoverArtFileName" class="fa-10x no-game-image">
            <font-awesome-icon :icon="['far', 'square']" />
            <font-awesome-layers-text transform="shrink-14" value="No image found" />
          </font-awesome-layers>
        </div>
      </div>

      <div class="game-hero-details">
        <header class="page-header">
          <div>
            <h1>{{ masterGame.gameName }}</h1>
            <div>
              <router-link class="text-primary" :to="{ name: 'masterGameChangeRequest', query: { mastergameid: masterGame.masterGameID } }"><strong>Suggest a correction</strong></router-link>
            </div>
            <div v-if="isFactChecker">
              <router-link class="text-primary" :to="{ name: 'masterGameEditor', params: { mastergameid: masterGame.masterGameID } }"><strong>Edit Master Game</strong></router-link>
            </div>
          </div>
        </header>

        <h2>Details</h2>
        <masterGameDetails :master-game="masterGame"></masterGameDetails>
      </div>
    </section>

    <!-- From lg the year stats, with their chart, take the wider column and the shorter sections stack beside them. A column
         with nothing to show isn't drawn, and the other takes the width. Below lg every section stacks in this order. -->
    <div v-if="hasStats || hasSideSections" class="game-sections" :class="{ 'game-sections-split': hasStats && hasSideSections }">
      <div v-if="hasStats" class="game-sections-main">
        <MasterGameYearStats :master-game-id="mastergameid" :master-game-years="masterGameYears"></MasterGameYearStats>
      </div>

      <div v-if="hasSideSections" class="game-sections-side">
        <section v-if="sortedYears.length > 0" class="text-well">
          <h2>Your Leagues with this Game</h2>

          <section v-for="year in sortedYears" :key="year">
            <h3>{{ year }}</h3>
            <ul>
              <li v-for="league in leaguesWithGameByYear[year]" :key="league.leagueID">
                <router-link :to="{ name: 'league', params: { leagueid: league.leagueID, year: league.year } }">{{ league.leagueName }}</router-link>
                <span v-if="league.isCounterPick" class="counter-pick-label">(Counter Picked)</span>
              </li>
            </ul>
          </section>
        </section>

        <section v-if="changeLog && changeLog.length > 0" class="text-well">
          <h2>Change Log</h2>
          <b-table :items="changeLog" :fields="changeLogFields" bordered striped responsive small>
            <template #cell(timestamp)="data">
              {{ formatDateLong(data.item.timestamp) }}
            </template>
            <template #cell(changedByUser)="data">
              {{ data.item.changedByUser.displayName }}
            </template>
          </b-table>
        </section>
      </div>
    </div>
    <section v-if="masterGame.subGames && masterGame.subGames.length > 0" class="text-well sub-games">
      <h2>Sub Games (Episodes)</h2>
      <section v-for="subGame in masterGame.subGames" :key="subGame.masterGameID">
        <h3>{{ subGame.gameName }}</h3>
        <p>
          <span class="detail-label">Release Date:</span>
          <span v-if="subGame.releaseDate">{{ formatDateLong(subGame.releaseDate) }}</span>
          <span v-else>{{ subGame.estimatedReleaseDate }} (Estimated)</span>
        </p>
        <p v-if="subGame.openCriticID">
          <a :href="openCriticLink(subGame)" target="_blank">
            OpenCritic Link
            <font-awesome-icon icon="external-link-alt" size="xs" />
          </a>
        </p>
      </section>
    </section>
  </template>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapState } from 'pinia';
import { type TableField } from 'bootstrap-vue-next';

import { gameClient, LeagueYearWithMasterGameViewModel, MasterGameChangeLogEntryViewModel, MasterGameViewModel, MasterGameYearViewModel } from '@/api/clients';
import { useAuthStore } from '@/store/authStore';
import { formatDateLong } from '@/utilities/formatters';
import { getGGCoverArtLinkForGame, getGGLinkForGame } from '@/utilities/ggLinks';
import { openCriticLink } from '@/utilities/openCriticLinks';
import MasterGameDetails from '@/components/games/masterGameDetails.vue';
import MasterGameYearStats from '@/components/games/masterGameYearStats.vue';
import { useRequest } from '@/composables/useRequest';

definePage({
  name: 'mastergame',
  path: '/master-game/:mastergameid',
  alias: '/mastergame/:mastergameid',
  meta: {
    title: 'Master Game',
    isPublic: true
  },
  props: true
});

interface MasterGameData {
  masterGame: MasterGameViewModel | null;
  masterGameYears: MasterGameYearViewModel[];
  leaguesWithGameByYear: Record<number, LeagueYearWithMasterGameViewModel[]>;
  changeLog: MasterGameChangeLogEntryViewModel[];
}

export default defineComponent({
  setup() {
    const baseChangeLogFields: TableField<MasterGameChangeLogEntryViewModel>[] = [
      { key: 'timestamp', label: 'Date of Change', thClass: 'bg-primary' },
      { key: 'description', label: 'Description', thClass: 'bg-primary' }
    ];
    const factCheckerChangeLogFields: TableField<MasterGameChangeLogEntryViewModel>[] = [{ key: 'changedByUser', label: 'Changed by', thClass: 'bg-primary' }];

    return { baseChangeLogFields, factCheckerChangeLogFields, loadGame: useRequest(), loadChangeLog: useRequest(), loadYears: useRequest(), loadLeagues: useRequest() };
  },
  components: {
    MasterGameDetails,
    MasterGameYearStats
  },
  props: {
    mastergameid: { type: String, required: true }
  },
  data(): MasterGameData {
    return {
      masterGame: null,
      masterGameYears: [],
      leaguesWithGameByYear: {},
      changeLog: []
    };
  },
  computed: {
    ...mapState(useAuthStore, ['isFactChecker']),
    ggCoverArtLink(): string | null {
      if (!this.masterGame) {
        return null;
      }
      return getGGCoverArtLinkForGame(this.masterGame, 307);
    },
    ggLink(): string | null {
      if (!this.masterGame) {
        return null;
      }
      return getGGLinkForGame(this.masterGame);
    },
    changeLogFields(): TableField<MasterGameChangeLogEntryViewModel>[] {
      if (this.isFactChecker) {
        return this.baseChangeLogFields.concat(this.factCheckerChangeLogFields);
      }

      return this.baseChangeLogFields;
    },
    // The stats show for any year the game has stats for; the leagues and the change log only when they have something
    hasStats(): boolean {
      return this.masterGameYears.length > 0;
    },
    hasSideSections(): boolean {
      return this.sortedYears.length > 0 || this.changeLog.length > 0;
    },
    sortedYears(): number[] {
      return Object.keys(this.leaguesWithGameByYear)
        .map((x) => Number(x))
        .sort((a, b) => b - a);
    }
  },
  watch: {
    async mastergameid() {
      await this.loadAll();
    }
  },
  async created() {
    await this.loadAll();
  },
  methods: {
    formatDateLong,
    openCriticLink,
    async loadAll() {
      //Cleared first, so another game's details, stats and leagues never show under this one's name.
      this.masterGame = null;
      this.masterGameYears = [];
      this.leaguesWithGameByYear = {};
      this.changeLog = [];
      await this.fetchMasterGame();
      const tasks = [this.fetchMasterGameChangeLog(), this.fetchMasterGameYears(), this.fetchLeaguesWithMasterGame()];
      await Promise.all(tasks);
    },
    async fetchMasterGame() {
      const result = await this.loadGame.makeRequest(() => gameClient.masterGame(this.mastergameid), 'Something went wrong when fetching this game.');
      if (result.ok) {
        this.masterGame = result.value;
      }
    },
    async fetchMasterGameChangeLog() {
      const result = await this.loadChangeLog.makeRequest(() => gameClient.masterGameChangeLog(this.mastergameid), "Something went wrong when fetching this game's change log.");
      if (result.ok) {
        this.changeLog = result.value;
      }
    },
    async fetchMasterGameYears() {
      const result = await this.loadYears.makeRequest(() => gameClient.masterGameYears(this.mastergameid), "Something went wrong when fetching this game's yearly stats.");
      if (result.ok) {
        this.masterGameYears = result.value;
      }
    },
    async fetchLeaguesWithMasterGame() {
      const result = await this.loadLeagues.makeRequest(() => gameClient.leagueYearsWithMasterGame(this.mastergameid), 'Something went wrong when fetching the leagues with this game.');
      if (!result.ok) {
        return;
      }

      const sortedLeagues = [...result.value].sort((a, b) => a.leagueName.toLowerCase().localeCompare(b.leagueName.toLowerCase()));
      const leaguesByYear: Record<number, LeagueYearWithMasterGameViewModel[]> = {};
      for (const league of sortedLeagues) {
        (leaguesByYear[league.year] ??= []).push(league);
      }
      this.leaguesWithGameByYear = leaguesByYear;
    }
  }
});
</script>

<style scoped>
.detail-label {
  font-weight: bold;
  margin-right: 4px;
}

.game-hero {
  display: flex;
  flex-direction: column;
  align-items: center;
  gap: 1.5rem;
  margin-top: 10px;
}

.game-hero-image {
  flex: 0 0 auto;
  width: min(100%, 15rem);
}

.game-hero-details {
  flex: 1 1 auto;
  align-self: stretch;
  min-width: 0;
}

.game-image {
  width: 100%;
  height: auto;
  border-radius: 5%;
}

.gg-image-area,
.no-game-image-area {
  display: flex;
  flex-direction: column;
  align-items: center;
  gap: 0.25rem;
}

.game-sections,
.sub-games {
  margin-top: 20px;
}

.game-sections,
.game-sections-main,
.game-sections-side {
  display: flex;
  flex-direction: column;
  gap: 20px;
}

/* The stats component brings its own top margin for where it stood alone; the column's gap does that here */
.game-sections-main > :deep(.master-game-year-stats) {
  margin-top: 0;
}

.counter-pick-label {
  margin-left: 3px;
}

@media (min-width: 768px) {
  .game-hero {
    flex-direction: row;
    align-items: flex-start;
  }

  .game-hero-image {
    width: 14rem;
  }
}

@media (min-width: 992px) {
  .game-sections-split {
    display: grid;
    grid-template-columns: minmax(0, 2fr) minmax(0, 1fr);
    align-items: start;
  }
}

/* The cover's own width, as GG sends it */
@media (min-width: 1200px) {
  .game-hero-image {
    width: 307px;
  }
}
</style>
