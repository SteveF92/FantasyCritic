<template>
  <responsiveModal :id="modalId" ref="modal" v-slot="{ isFullScreen }" size="lg" title="Make a Bid" no-footer :on-back="chosenGame ? backToGames : null" @show="initialize">
    <div v-if="specialAuction" class="alert alert-info">You are bidding on a game in a Special Auction.</div>
    <div v-else v-show="!chosenGame" class="alert alert-info">You can use this form to place a bid on a game. Bids are processed on Saturday Nights. See the FAQ for more info.</div>

    <div v-if="publisherSlotsAreFilled" class="alert alert-warning">
      Warning! You have already filled all of your game slots. To place a bid you must have a conditional drop on this bid or a pending drop request. You have two options:
      <ul>
        <li>Use the conditional drop option on this form to drop a game only if this bid succeeds.</li>
        <li>Use the normal "drop a game" option to drop a game no matter what. The drop will process before any bids so it will work as long as it is a valid drop.</li>
      </ul>
    </div>

    <div v-if="!specialAuction" v-show="!chosenGame">
      <gameSearchBox v-model="searchGameName" :busy="search.isBusy" @search="searchGame" />

      <div class="button-row mb-3">
        <b-button v-if="!requiredLeagueYear.settings.hasSpecialSlots" variant="secondary" @click="getTopGames">Show Top Available Games</b-button>
        <b-button variant="secondary" @click="getQueuedGames">Show My Watchlist</b-button>
        <b-button v-if="requiredLeagueYear.publicBiddingGames" variant="secondary" @click="getThisWeeksPublicBids">Show This Week's Bids</b-button>
      </div>

      <template v-if="requiredLeagueYear.settings.hasSpecialSlots">
        <p :id="`${formID}-slots`" class="form-label fw-bold">Top Available by Slot</p>
        <div class="search-tags" role="group" :aria-labelledby="`${formID}-slots`">
          <searchSlotTypeBadge :game-slot="requiredLeagueYear.slotInfo.overallSlot" name="ALL" :selected="searchMode === 'topAvailable' && !selectedSlotKey" @click="getTopGames"></searchSlotTypeBadge>
          <searchSlotTypeBadge
            :game-slot="requiredLeagueYear.slotInfo.regularSlot"
            name="REG"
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
          <possibleMasterGamesTable ref="gamesTable" :model-value="chosenGame" :possible-games="possibleMasterGames" bid-mode @update:model-value="chooseGame"></possibleMasterGamesTable>
        </template>
        <b-alert v-else variant="info" :model-value="true">No games were found.</b-alert>
      </template>
    </div>

    <section v-if="bidMasterGame" ref="selectedGame" tabindex="-1" aria-label="Selected Game" class="selected-game">
      <b-button v-if="chosenGame && !isFullScreen" variant="secondary" class="mb-3" @click="backToGames">Go Back</b-button>
      <masterGameSummary :master-game="bidMasterGame"></masterGameSummary>

      <form class="topic-break" @submit.prevent="bidGame">
        <b-alert v-if="showEarlyAccessWarning" variant="warning" :model-value="true">
          Warning! This game is not planned for full release this year, but your league does allow games that are in early access and get an OpenCritic score to count for points. The system will let
          you bid for it (provided there are no other reasons it could be banned), but do so at your own risk, as early access games don't often get reviewed.
        </b-alert>

        <div class="mb-3">
          <label :for="`${formID}-amount`" class="form-label">Bid Amount (Remaining: {{ formatCurrency(requiredUserPublisher.budget, 0) }})</label>
          <ValidationField v-slot="{ errors }" :model-value="bidAmount" name="bidAmount" label="Bid Amount" :rules="bidAmountRules">
            <input :id="`${formID}-amount`" v-model.number="bidAmount" type="number" class="form-control" :aria-describedby="`${formID}-amount-error`" />
            <span :id="`${formID}-amount-error`" class="text-danger">{{ errors[0] }}</span>
          </ValidationField>
        </div>

        <div class="mb-3">
          <label :for="`${formID}-drop`" class="form-label">
            Conditional Drop (Optional)
            <font-awesome-icon v-b-popover.hover.focus="'You can use this to drop a game only if your bid succeeds.'" icon="info-circle" />
          </label>
          <b-form-select :id="`${formID}-drop`" v-model="conditionalDropID">
            <option :value="null">None</option>
            <option v-for="publisherGame in droppableGames" :key="publisherGame.publisherGameID" :value="publisherGame.publisherGameID">
              {{ publisherGame.gameName }}
            </option>
          </b-form-select>
        </div>

        <div v-if="requiredLeagueYear.settings.hasSpecialSlots" class="form-check mb-3">
          <input :id="`${formID}-ineligible`" v-model="allowIneligibleSlot" class="form-check-input" type="checkbox" />
          <label :for="`${formID}-ineligible`" class="form-check-label">
            Allow bid to succeed even if there are no slots this game is eligible in.
            <font-awesome-icon v-b-popover.hover.focus="allowIneligibleText" icon="info-circle" />
          </label>
        </div>

        <b-button type="submit" variant="primary" class="w-100" :disabled="!canPlaceBid">Place Bid</b-button>
      </form>

      <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true" class="mt-3">{{ submit.errorInfo }}</b-alert>
      <b-alert v-if="bidResult" :variant="bidResult.showAsWarning ? 'warning' : 'danger'" :model-value="true" class="mt-3">
        <p class="fs-5 mb-2">{{ bidResult.showAsWarning ? 'Warning!' : 'Error!' }}</p>
        <ul class="mb-0">
          <li v-for="error in bidResult.errors" :key="error">{{ error }}</li>
        </ul>
        <p v-if="bidResult.noEligibleSpaceError" class="mt-2 mb-0">
          If you do not move, drop, or trade a game, this game will end up in an ineligible slot. Check the box above if you are sure you want to make this bid.
        </p>
      </b-alert>
    </section>
  </responsiveModal>
</template>

<script lang="ts">
import { defineComponent, useId, type PropType } from 'vue';
import { mapActions, mapState } from 'pinia';

import {
  leagueClient,
  type MasterGameYearViewModel,
  type PickupBidRequest,
  type PickupBidResultViewModel,
  type PossibleMasterGameYearViewModel,
  type PublisherGameViewModel,
  type PublisherSingleSlotRequirementsViewModel,
  type SpecialAuctionViewModel
} from '@/api/clients';
import { useLeagueStore } from '@/store/leagueStore';
import type { PopoverContent } from '@/types/vueTypes';
import { formatCurrency } from '@/utilities/formatters';
import LoadingSpinner from '@/components/generic/loadingSpinner.vue';
import ResponsiveModal from '@/components/generic/responsiveModal.vue';
import SearchSlotTypeBadge from '@/components/league/gameTables/searchSlotTypeBadge.vue';
import PossibleMasterGamesTable from '@/components/league/possibleMasterGamesTable.vue';
import GameSearchBox from '@/components/shared/gameSearchBox.vue';
import MasterGameSummary from '@/components/shared/masterGameSummary.vue';
import { useRequest } from '@/composables/useRequest';
import { useValidationForm } from '@/validation';

type SearchMode = 'search' | 'topAvailable' | 'watchlist' | 'publicBids' | null;

interface BidGameFormData {
  searchGameName: string;
  chosenGame: MasterGameYearViewModel | null;
  bidAmount: number | '';
  bidResult: PickupBidResultViewModel | null;
  conditionalDropID: string | null;
  possibleMasterGames: PossibleMasterGameYearViewModel[];
  searchMode: SearchMode;
  selectedSlotKey: string | null;
  allowIneligibleSlot: boolean;
}

export default defineComponent({
  setup() {
    const allowIneligibleText: PopoverContent = {
      title: 'What does this mean?',
      body:
        'If you do not check this box, if you win the bidding for this game but do not have a slot open that this game is eligible in, then the bid will fail. ' +
        'If you check this box, then the bid would succeed, but the game will land in an ineligible slot.'
    };

    const { meta: formMeta } = useValidationForm();
    // Each special auction has this form too, so its ids can't be fixed.
    return { allowIneligibleText, formMeta, formID: `bid-game-${useId()}`, search: useRequest(), submit: useRequest() };
  },
  components: {
    PossibleMasterGamesTable,
    MasterGameSummary,
    SearchSlotTypeBadge,
    LoadingSpinner,
    GameSearchBox,
    ResponsiveModal
  },
  props: {
    specialAuction: { type: Object as PropType<SpecialAuctionViewModel | null>, required: false, default: null },
    modalId: { type: String, required: true }
  },
  data(): BidGameFormData {
    return {
      searchGameName: '',
      chosenGame: null,
      bidAmount: 0,
      bidResult: null,
      conditionalDropID: null,
      possibleMasterGames: [],
      searchMode: null,
      selectedSlotKey: null,
      allowIneligibleSlot: false
    };
  },
  computed: {
    ...mapState(useLeagueStore, ['requiredLeagueYear', 'requiredUserPublisher', 'currentDrops']),
    bidMasterGame(): MasterGameYearViewModel | null {
      return this.specialAuction?.masterGameYear ?? this.chosenGame;
    },
    bidAmountRules(): string {
      return `required|integer|min_value:${this.requiredLeagueYear.settings.minimumBidAmount}|max_value:${this.requiredUserPublisher.budget}`;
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
        default:
          return '';
      }
    },
    showEarlyAccessWarning(): boolean {
      return (
        !!this.bidMasterGame && !this.bidMasterGame.willRelease && this.bidMasterGame.tags.some((x) => x.includes('EarlyAccess')) && this.requiredLeagueYear.settings.releaseSystem === 'OnlyNeedsScore'
      );
    },
    hasBidSlotAcquisitionPath(): boolean {
      if (!this.publisherSlotsAreFilled) {
        return true;
      }
      if (this.conditionalDropID) {
        return true;
      }
      return this.currentDrops.length > 0;
    },
    canPlaceBid(): boolean {
      return this.formMeta.valid && this.hasBidSlotAcquisitionPath && !this.submit.isBusy;
    },
    publisherSlotsAreFilled(): boolean {
      const userGames = this.requiredUserPublisher.games;
      const standardGameSlots = this.requiredLeagueYear.settings.standardGames;
      const userStandardGames = userGames.filter((x) => !x.counterPick);
      return userStandardGames.length >= standardGameSlots;
    },
    droppableGames(): PublisherGameViewModel[] {
      return this.requiredUserPublisher.games.filter((x) => !x.counterPick);
    }
  },
  methods: {
    ...mapActions(useLeagueStore, ['notifyAction']),
    formatCurrency,
    async initialize(): Promise<void> {
      this.search.reset();
      this.searchGameName = '';
      this.chosenGame = null;
      this.clearBid();
      if (this.specialAuction) {
        return;
      }
      await this.getTopGames();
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
    },
    async chooseGame(game: MasterGameYearViewModel): Promise<void> {
      await this.getModal().slideForward(() => {
        this.clearBid();
        this.chosenGame = game;
      });
      (this.$refs.selectedGame as HTMLElement | undefined)?.focus();
    },
    async backToGames(): Promise<void> {
      const game = this.chosenGame;
      if (!game) {
        return;
      }

      await this.getModal().slideBack(() => {
        this.chosenGame = null;
      });
      (this.$refs.gamesTable as InstanceType<typeof PossibleMasterGamesTable> | undefined)?.focusGame(game.masterGameID);
    },
    getModal(): InstanceType<typeof ResponsiveModal> {
      return this.$refs.modal as InstanceType<typeof ResponsiveModal>;
    },
    async bidGame(): Promise<void> {
      const game = this.bidMasterGame;
      const bidAmount = this.bidAmount;
      if (!game || bidAmount === '' || !this.canPlaceBid) {
        return;
      }

      const request: PickupBidRequest = {
        publisherID: this.requiredUserPublisher.publisherID,
        masterGameID: game.masterGameID,
        bidAmount,
        counterPick: false,
        allowIneligibleSlot: this.allowIneligibleSlot,
        conditionalDropPublisherGameID: this.conditionalDropID ?? undefined
      };

      this.bidResult = null;
      const result = await this.submit.makeRequest(() => leagueClient.makePickupBid(request), 'Failed to place bid.');
      if (!result.ok) {
        return;
      }

      if (!result.value.success) {
        this.bidResult = result.value;
        return;
      }

      //Don't close the modal, the user may want to bid on more games.
      if (this.specialAuction) {
        this.clearBid();
      } else {
        await this.backToGames();
      }
      await this.notifyAction(`Bid for ${game.gameName} for $${bidAmount} was made.`);
    },
    clearBid(): void {
      this.submit.reset();
      this.bidAmount = this.requiredLeagueYear.settings.minimumBidAmount;
      this.bidResult = null;
      this.conditionalDropID = null;
      this.allowIneligibleSlot = false;
    }
  }
});
</script>

<style scoped>
.selected-game:focus {
  outline: none;
}
</style>
