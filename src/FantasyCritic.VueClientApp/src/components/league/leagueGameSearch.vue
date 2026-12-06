<template>
  <div>
    <gameSearchBox v-model="searchGameName" :busy="search.isBusy" @search="searchGame" />

    <div class="button-row mb-3">
      <b-button v-if="!requiredLeagueYear.settings.hasSpecialSlots" variant="secondary" @click="getTopGames">Show Top Available Games</b-button>
      <b-button v-if="myWatchlist" variant="secondary" @click="getQueuedGames">Show My Watchlist</b-button>
      <b-button v-if="publicBids && requiredLeagueYear.publicBiddingGames" variant="secondary" @click="getThisWeeksPublicBids">Show This Week's Bids</b-button>
    </div>

    <template v-if="requiredLeagueYear.settings.hasSpecialSlots">
      <p :id="slotsLabelID" class="form-label fw-bold">Top Available by Slot</p>
      <div class="search-tags" role="group" :aria-labelledby="slotsLabelID">
        <searchSlotTypeBadge :game-slot="requiredLeagueYear.slotInfo.overallSlot" all-slots :selected="searchMode === 'topAvailable' && !selectedSlotKey" @click="getTopGames"></searchSlotTypeBadge>
        <searchSlotTypeBadge
          :game-slot="requiredLeagueYear.slotInfo.regularSlot"
          :selected="selectedSlotKey === 'regular'"
          @click="getGamesForSlot(requiredLeagueYear.slotInfo.regularSlot, 'regular')"></searchSlotTypeBadge>
        <searchSlotTypeBadge
          v-for="(specialSlot, index) in requiredLeagueYear.slotInfo.specialSlots"
          :key="index"
          :game-slot="specialSlot"
          :selected="selectedSlotKey === `special-${index}`"
          @click="getGamesForSlot(specialSlot, `special-${index}`)"></searchSlotTypeBadge>
      </div>
    </template>

    <b-alert v-if="search.errorInfo" variant="danger" :model-value="true">{{ search.errorInfo }}</b-alert>
    <loadingSpinner v-show="search.isBusy" class="mt-3" />

    <template v-if="searchMode">
      <template v-if="possibleMasterGames.length > 0">
        <h3>{{ searchHeading }}</h3>
        <possibleMasterGamesTable ref="gamesTable" :possible-games="possibleMasterGames" :bid-mode="bidMode" @update:model-value="$emit('select', $event)"></possibleMasterGamesTable>
      </template>
      <b-alert v-else variant="info" :model-value="true">No games were found.</b-alert>
    </template>
  </div>
</template>

<script lang="ts">
import { defineComponent, useId } from 'vue';
import { mapState } from 'pinia';

import { leagueClient, type MasterGameYearViewModel, type PossibleMasterGameYearViewModel, type PublisherSingleSlotRequirementsViewModel } from '@/api/clients';
import { useLeagueStore } from '@/store/leagueStore';
import LoadingSpinner from '@/components/generic/loadingSpinner.vue';
import SearchSlotTypeBadge from '@/components/league/gameTables/searchSlotTypeBadge.vue';
import PossibleMasterGamesTable from '@/components/league/possibleMasterGamesTable.vue';
import GameSearchBox from '@/components/shared/gameSearchBox.vue';
import { useRequest } from '@/composables/useRequest';

type SearchMode = 'search' | 'topAvailable' | 'watchlist' | 'publicBids' | null;

interface LeagueGameSearchData {
  searchGameName: string;
  possibleMasterGames: PossibleMasterGameYearViewModel[];
  searchMode: SearchMode;
  selectedSlotKey: string | null;
}

// Finds a game for the user's publisher to bid on, draft or watch: by name, the top available ones, or from the lists its
// props turn on. It loads nothing until start() is called, since a closed modal still renders what's in it.
export default defineComponent({
  setup() {
    return { slotsLabelID: `league-game-search-${useId()}-slots`, search: useRequest() };
  },
  components: {
    GameSearchBox,
    LoadingSpinner,
    PossibleMasterGamesTable,
    SearchSlotTypeBadge
  },
  props: {
    myWatchlist: { type: Boolean, default: false },
    publicBids: { type: Boolean, default: false },
    // Warns about games that release too soon to bid on.
    bidMode: { type: Boolean, default: false }
  },
  emits: {
    select: (_game: MasterGameYearViewModel) => true
  },
  data(): LeagueGameSearchData {
    return {
      searchGameName: '',
      possibleMasterGames: [],
      searchMode: null,
      selectedSlotKey: null
    };
  },
  computed: {
    ...mapState(useLeagueStore, ['requiredLeagueYear', 'requiredUserPublisher']),
    searchHeading(): string {
      switch (this.searchMode) {
        case 'search':
          return 'Search Results';
        case 'topAvailable':
          return 'Top Available Games';
        case 'watchlist':
          return 'Watchlist';
        case 'publicBids':
          return "This Week's Public Bids";
        default:
          return '';
      }
    }
  },
  methods: {
    async start(): Promise<void> {
      this.searchGameName = '';
      await this.getTopGames();
    },
    focusGame(masterGameID: string): void {
      (this.$refs.gamesTable as InstanceType<typeof PossibleMasterGamesTable> | undefined)?.focusGame(masterGameID);
    },
    async searchGame(): Promise<void> {
      await this.fetchGames('search', null, () => leagueClient.possibleMasterGames(this.searchGameName, this.requiredLeagueYear.year, this.requiredLeagueYear.league.leagueID));
    },
    async getTopGames(): Promise<void> {
      await this.fetchGames('topAvailable', null, () =>
        leagueClient.topAvailableGames(this.requiredLeagueYear.year, this.requiredLeagueYear.league.leagueID, this.requiredUserPublisher.publisherID, null)
      );
    },
    async getQueuedGames(): Promise<void> {
      await this.fetchGames('watchlist', null, () => leagueClient.currentQueuedGameYears(this.requiredUserPublisher.publisherID, null));
    },
    async getThisWeeksPublicBids(): Promise<void> {
      await this.fetchGames('publicBids', null, () =>
        leagueClient.thisWeeksPublicBiddingGames(this.requiredLeagueYear.year, this.requiredLeagueYear.league.leagueID, this.requiredUserPublisher.publisherID)
      );
    },
    async getGamesForSlot(slotInfo: PublisherSingleSlotRequirementsViewModel, slotKey: string): Promise<void> {
      const slotJSON = JSON.stringify(slotInfo);
      const base64Slot = btoa(slotJSON);
      await this.fetchGames('topAvailable', slotKey, () =>
        leagueClient.topAvailableGames(this.requiredLeagueYear.year, this.requiredLeagueYear.league.leagueID, this.requiredUserPublisher.publisherID, base64Slot)
      );
    },
    async fetchGames(searchMode: SearchMode, slotKeyToSelect: string | null, searchAction: () => Promise<PossibleMasterGameYearViewModel[]>): Promise<void> {
      this.possibleMasterGames = [];
      this.searchMode = null;
      this.selectedSlotKey = slotKeyToSelect;

      const result = await this.search.makeRequest(searchAction, 'Failed to search for games.');
      if (!result.ok) {
        return;
      }

      this.possibleMasterGames = result.value;
      this.searchMode = searchMode;
    }
  }
});
</script>
