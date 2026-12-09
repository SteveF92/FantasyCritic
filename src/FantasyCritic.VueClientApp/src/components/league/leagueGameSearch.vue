<template>
  <div>
    <gameSearchBox v-model="searchGameName" :busy="search.isBusy" @search="searchGame" />

    <div v-if="hasSourceButtons" class="button-row mb-3">
      <b-button v-if="!requiredLeagueYear.settings.hasSpecialSlots" variant="secondary" @click="getTopGames">Show Top Available Games</b-button>
      <b-button v-if="myWatchlist" variant="secondary" @click="getQueuedGames">Show My Watchlist</b-button>
      <b-button v-if="publicBids && requiredLeagueYear.publicBiddingGames" variant="secondary" @click="getThisWeeksPublicBids">Show This Week's Bids</b-button>
      <b-dropdown v-if="otherWatchlists && otherPublishers.length > 0" text="My Other Watchlists">
        <!-- bootstrap-vue-next gives a b-dropdown-item-button role="menu", as if each were a menu of its own. -->
        <b-dropdown-item-button v-for="publisher in otherPublishers" :key="publisher.publisherID" role="menuitem" @click="getOtherWatchlist(publisher)">
          {{ publisher.leagueName }}
          <small class="d-block fst-italic">{{ publisher.publisherName }}</small>
        </b-dropdown-item-button>
      </b-dropdown>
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
        <possibleMasterGamesTable
          ref="gamesTable"
          :possible-games="possibleMasterGames"
          :bid-mode="bidMode"
          :watched-game-ids="watchedGameIds"
          @update:model-value="$emit('select', $event)"></possibleMasterGamesTable>
      </template>
      <b-alert v-else variant="info" :model-value="true">No games were found.</b-alert>
      <slot name="after-results" :searched-name="searchGameName.trim()" :any-found="possibleMasterGames.length > 0"></slot>
    </template>
  </div>
</template>

<script lang="ts">
import { defineComponent, useId, type PropType } from 'vue';
import { mapState } from 'pinia';

import { leagueClient, type LeaguePublisherViewModel, type MasterGameYearViewModel, type PossibleMasterGameYearViewModel, type PublisherSingleSlotRequirementsViewModel } from '@/api/clients';
import { useLeagueStore } from '@/store/leagueStore';
import LoadingSpinner from '@/components/generic/loadingSpinner.vue';
import SearchSlotTypeBadge from '@/components/league/gameTables/searchSlotTypeBadge.vue';
import PossibleMasterGamesTable from '@/components/league/possibleMasterGamesTable.vue';
import GameSearchBox from '@/components/shared/gameSearchBox.vue';
import { useRequest } from '@/composables/useRequest';

type SearchMode = 'search' | 'topAvailable' | 'watchlist' | 'publicBids' | 'otherWatchlist' | null;

interface LeagueGameSearchData {
  searchGameName: string;
  possibleMasterGames: PossibleMasterGameYearViewModel[];
  searchMode: SearchMode;
  selectedSlotKey: string | null;
  selectedOtherPublisher: LeaguePublisherViewModel | null;
}

// Finds a game for a publisher to bid on, draft or watch: by name, the top available ones, or from the lists its props turn
// on. It loads nothing until start() is called, since a closed modal still renders what's in it.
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
    // Whose game it'll be, if not the user's own publisher. The watchlists are always the user's.
    publisherId: { type: String as PropType<string | null>, default: null },
    myWatchlist: { type: Boolean, default: false },
    publicBids: { type: Boolean, default: false },
    // The user's watchlists in their other leagues.
    otherWatchlists: { type: Boolean, default: false },
    // Warns about games that release too soon to bid on.
    bidMode: { type: Boolean, default: false },
    // Marks these as on the watchlist already.
    watchedGameIds: { type: Array as PropType<string[]>, default: () => [] }
  },
  emits: {
    // Other games are being fetched.
    search: () => true,
    select: (_game: MasterGameYearViewModel) => true
  },
  data(): LeagueGameSearchData {
    return {
      searchGameName: '',
      possibleMasterGames: [],
      searchMode: null,
      selectedSlotKey: null,
      selectedOtherPublisher: null
    };
  },
  computed: {
    ...mapState(useLeagueStore, ['requiredLeagueYear', 'requiredUserPublisher']),
    otherPublishers(): LeaguePublisherViewModel[] {
      return this.requiredLeagueYear.allPublishersForUser.filter((x) => x.publisherID !== this.requiredUserPublisher.publisherID);
    },
    publisherIDToSearchFor(): string {
      return this.publisherId ?? this.requiredUserPublisher.publisherID;
    },
    hasSourceButtons(): boolean {
      return (
        !this.requiredLeagueYear.settings.hasSpecialSlots ||
        this.myWatchlist ||
        (this.publicBids && !!this.requiredLeagueYear.publicBiddingGames) ||
        (this.otherWatchlists && this.otherPublishers.length > 0)
      );
    },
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
        case 'otherWatchlist':
          return this.selectedOtherPublisher ? `Watchlist for ${this.selectedOtherPublisher.publisherName} in ${this.selectedOtherPublisher.leagueName}` : '';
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
      await this.fetchGames('topAvailable', null, () => leagueClient.topAvailableGames(this.requiredLeagueYear.year, this.requiredLeagueYear.league.leagueID, this.publisherIDToSearchFor, null));
    },
    async getQueuedGames(): Promise<void> {
      await this.fetchGames('watchlist', null, () => leagueClient.currentQueuedGameYears(this.requiredUserPublisher.publisherID, null));
    },
    async getOtherWatchlist(otherPublisher: LeaguePublisherViewModel): Promise<void> {
      this.selectedOtherPublisher = otherPublisher;
      await this.fetchGames('otherWatchlist', null, () => leagueClient.currentQueuedGameYears(this.requiredUserPublisher.publisherID, otherPublisher.publisherID));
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
        leagueClient.topAvailableGames(this.requiredLeagueYear.year, this.requiredLeagueYear.league.leagueID, this.publisherIDToSearchFor, base64Slot)
      );
    },
    async fetchGames(searchMode: SearchMode, slotKeyToSelect: string | null, searchAction: () => Promise<PossibleMasterGameYearViewModel[]>): Promise<void> {
      this.$emit('search');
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
