<template>
  <responsiveModal id="special-auctions-modal" ref="modal" v-slot="{ isFullScreen }" size="lg" title="Manage Special Auctions" no-footer :on-back="onBack" @show="initialize">
    <div v-show="!chosenGame">
      <div class="alert alert-info">
        Special auctions allow your league to process the bids for a given game before the normal bid processing time. The main reason to do this is in case of 'shadow drops', which is when a game is
        announced and then released very shortly after.
      </div>

      <b-alert v-if="cancel.errorInfo" variant="danger" :model-value="true">{{ cancel.errorInfo }}</b-alert>
      <template v-if="requiredLeagueYear.activeSpecialAuctions.length > 0">
        <h3>Active Special Auctions</h3>
        <div class="table-responsive">
          <table class="table table-bordered table-striped card-table">
            <thead>
              <tr class="bg-primary">
                <th scope="col">Game</th>
                <th scope="col">Creation Time</th>
                <th scope="col">End Time</th>
                <th scope="col">Action</th>
              </tr>
            </thead>
            <tbody>
              <tr v-for="auction in requiredLeagueYear.activeSpecialAuctions" :key="auction.masterGameYear.masterGameID">
                <td class="card-table-title">
                  <masterGamePopover :master-game="auction.masterGameYear"></masterGamePopover>
                </td>
                <td data-label="Creation Time">{{ formatDateTime(auction.creationTime) }}</td>
                <td data-label="End Time">{{ formatDateTime(auction.scheduledEndTime) }}</td>
                <td>
                  <b-badge v-if="auction.isLocked" variant="danger">Ended</b-badge>
                  <div v-else class="button-row">
                    <b-button variant="danger" size="sm" class="position-relative" :disabled="cancel.isBusy" @click="confirmCancelAuction(auction)">
                      Cancel
                      <span class="visually-hidden">{{ auction.masterGameYear.gameName }}</span>
                    </b-button>
                  </div>
                </td>
              </tr>
            </tbody>
          </table>
        </div>
      </template>

      <h3>Create Special Auction</h3>
      <gameSearchBox v-model="searchGameName" :busy="search.isBusy" @search="searchGame" />
      <b-alert v-if="search.errorInfo" variant="danger" :model-value="true">{{ search.errorInfo }}</b-alert>
      <loadingSpinner v-if="search.isBusy" />
      <template v-if="possibleMasterGames">
        <possibleMasterGamesTable v-if="possibleMasterGames.length > 0" ref="gamesTable" :possible-games="possibleMasterGames" @update:model-value="chooseGame"></possibleMasterGamesTable>
        <b-alert v-else variant="info" :model-value="true">No games were found.</b-alert>
      </template>
    </div>

    <section v-if="chosenGame" ref="selectedGame" tabindex="-1" aria-label="Selected Game" class="selected-game">
      <b-button v-if="!isFullScreen" variant="secondary" class="mb-3" @click="backToAuctions">Go Back</b-button>
      <masterGameSummary :master-game="chosenGame"></masterGameSummary>

      <form class="topic-break" @submit.prevent="createAuction">
        <div v-if="chosenGame.releasingToday" class="alert alert-warning">
          <p>
            This game is releasing today. It may already be released. You can make a special auction, but it's up to you to decide if there is already too much information out about this game. You
            should consider:
          </p>
          <ul>
            <li>Is it playable right now?</li>
            <li>Are there already reviews?</li>
          </ul>
          <p>It is ultimately up to you though.</p>
        </div>

        <div class="mb-3">
          <label for="special-auction-end-time" class="form-label">Auction End Time (In your local time zone)</label>
          <input id="special-auction-end-time" v-model="scheduledEndTime" type="datetime-local" class="form-control" />
        </div>
        <b-button type="submit" variant="primary" class="w-100" :disabled="!canCreateAuction">Create Special Auction</b-button>
      </form>

      <b-alert v-if="create.errorInfo" variant="danger" :model-value="true" class="mt-3 preserve-whitespace">{{ create.errorInfo }}</b-alert>
    </section>

    <b-modal id="confirm-cancel-auction-modal" v-model="confirmingCancel" aria-labelledby="confirm-cancel-auction-question" @ok="cancelAuction">
      <!-- prettier-ignore -->
      <p id="confirm-cancel-auction-question">
        Are you sure you want to cancel the special auction for
        <strong>{{ auctionToCancel?.masterGameYear.gameName }}</strong>?
      </p>
    </b-modal>
  </responsiveModal>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapActions, mapState } from 'pinia';

import {
  leagueClient,
  leagueManagerClient,
  type CancelSpecialAuctionRequest,
  type CreateSpecialAuctionRequest,
  type MasterGameYearViewModel,
  type PossibleMasterGameYearViewModel,
  type SpecialAuctionViewModel
} from '@/api/clients';
import { useLeagueStore } from '@/store/leagueStore';
import { formatDateTime } from '@/utilities/formatters';
import LoadingSpinner from '@/components/generic/loadingSpinner.vue';
import ResponsiveModal from '@/components/generic/responsiveModal.vue';
import PossibleMasterGamesTable from '@/components/league/possibleMasterGamesTable.vue';
import GameSearchBox from '@/components/shared/gameSearchBox.vue';
import MasterGamePopover from '@/components/shared/masterGamePopover.vue';
import MasterGameSummary from '@/components/shared/masterGameSummary.vue';
import type { ModalBackHandler } from '@/composables/useModalBack';
import { useRequest } from '@/composables/useRequest';

interface SpecialAuctionsModalData {
  searchGameName: string;
  // Null until there's been a search.
  possibleMasterGames: PossibleMasterGameYearViewModel[] | null;
  chosenGame: MasterGameYearViewModel | null;
  // The datetime-local input's value, in the browser's zone. Empty when not set.
  scheduledEndTime: string;
  auctionToCancel: SpecialAuctionViewModel | null;
  confirmingCancel: boolean;
}

export default defineComponent({
  setup() {
    return { search: useRequest(), create: useRequest(), cancel: useRequest() };
  },
  components: {
    GameSearchBox,
    LoadingSpinner,
    MasterGamePopover,
    MasterGameSummary,
    PossibleMasterGamesTable,
    ResponsiveModal
  },
  data(): SpecialAuctionsModalData {
    return {
      searchGameName: '',
      possibleMasterGames: null,
      chosenGame: null,
      scheduledEndTime: '',
      auctionToCancel: null,
      confirmingCancel: false
    };
  },
  computed: {
    ...mapState(useLeagueStore, ['requiredLeagueYear']),
    canCreateAuction(): boolean {
      return !!this.scheduledEndTime && !this.create.isBusy;
    },
    // What Back does on a phone, besides closing the modal.
    onBack(): ModalBackHandler | null {
      if (this.confirmingCancel) {
        return this.closeCancelConfirmation;
      }
      return this.chosenGame ? this.backToAuctions : null;
    }
  },
  methods: {
    ...mapActions(useLeagueStore, ['notifyAction']),
    formatDateTime,
    initialize(): void {
      this.searchGameName = '';
      this.possibleMasterGames = null;
      this.chosenGame = null;
      this.auctionToCancel = null;
      this.search.reset();
      this.create.reset();
      this.cancel.reset();
    },
    async searchGame(): Promise<void> {
      this.possibleMasterGames = null;

      const result = await this.search.makeRequest(
        () => leagueClient.possibleMasterGames(this.searchGameName, this.requiredLeagueYear.year, this.requiredLeagueYear.leagueID),
        'Something went wrong when searching.'
      );
      if (!result.ok) {
        return;
      }

      this.possibleMasterGames = result.value;
    },
    async chooseGame(game: MasterGameYearViewModel): Promise<void> {
      await this.getModal().slideForward(() => {
        this.create.reset();
        this.scheduledEndTime = '';
        this.chosenGame = game;
      });
      (this.$refs.selectedGame as HTMLElement | undefined)?.focus();
    },
    async backToAuctions(): Promise<void> {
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
    async createAuction(): Promise<void> {
      const game = this.chosenGame;
      if (!game || !this.canCreateAuction) {
        return;
      }

      const request: CreateSpecialAuctionRequest = {
        leagueID: this.requiredLeagueYear.leagueID,
        year: this.requiredLeagueYear.year,
        masterGameID: game.masterGameID,
        scheduledEndTime: new Date(this.scheduledEndTime).toISOString()
      };

      const result = await this.create.makeRequest(() => leagueManagerClient.createSpecialAuction(request), 'Something went wrong when creating the special auction.');
      if (!result.ok) {
        // On a phone, the button is near the bottom of the screen and what went wrong would be below it.
        await this.$nextTick();
        (this.$refs.selectedGame as HTMLElement | undefined)?.scrollIntoView({ block: 'end' });
        return;
      }

      this.getModal().hide();
      await this.notifyAction(`Special auction created for: ${game.gameName}`);
    },
    confirmCancelAuction(auction: SpecialAuctionViewModel): void {
      this.auctionToCancel = auction;
      this.confirmingCancel = true;
    },
    closeCancelConfirmation(): void {
      this.confirmingCancel = false;
    },
    async cancelAuction(): Promise<void> {
      const auction = this.auctionToCancel;
      if (!auction) {
        return;
      }

      const request: CancelSpecialAuctionRequest = {
        leagueID: this.requiredLeagueYear.leagueID,
        year: this.requiredLeagueYear.year,
        masterGameID: auction.masterGameYear.masterGameID
      };

      const result = await this.cancel.makeRequest(() => leagueManagerClient.cancelSpecialAuction(request), 'Something went wrong when cancelling the special auction.');
      if (result.ok) {
        await this.notifyAction(`Cancelled special auction for: ${auction.masterGameYear.gameName}`);
      }
    }
  }
});
</script>

<style scoped>
.selected-game:focus {
  outline: none;
}
</style>
