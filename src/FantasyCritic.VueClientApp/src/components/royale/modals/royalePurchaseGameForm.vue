<template>
  <responsiveModal id="royalePurchaseGameForm" ref="modal" v-slot="{ isFullScreen }" size="lg" title="Purchase Game" no-footer :on-back="purchaseRoyaleGame ? backToGames : null" @show="initialize">
    <b-alert v-if="search.errorInfo" variant="danger" :model-value="true" class="purchase-error">{{ search.errorInfo }}</b-alert>
    <p>
      You can purchase up to 15 games, provided you have the money. You currently have
      <strong>{{ ownedGamesCount }}</strong>
      game(s).
    </p>

    <div v-show="!purchaseRoyaleGame" class="mb-3">
      <label for="royale-release-filter" class="form-label">Games shown</label>
      <div class="d-flex mb-3 royale-games-shown-row">
        <b-form-select id="royale-release-filter" v-model="releaseFilter" :options="releaseFilterOptions" class="flex-fill me-2"></b-form-select>
        <b-button type="button" variant="secondary" @click="listGames">List Games</b-button>
      </div>

      <gameSearchBox v-model="searchGameName" :busy="search.isBusy" @search="searchGame(false)" />

      <h3 v-if="searchedTop">Top games</h3>
      <possibleRoyaleMasterGamesTable
        v-if="possibleMasterGames.length > 0"
        ref="gamesTable"
        :model-value="purchaseRoyaleGame"
        :possible-games="possibleMasterGames"
        @update:model-value="selectGame"></possibleRoyaleMasterGamesTable>

      <div
        v-show="searched && !purchaseRoyaleGame && possibleMasterGames.length === 0"
        class="alert"
        :class="{ 'alert-info': possibleMasterGames.length > 0, 'alert-warning': possibleMasterGames.length === 0 }">
        <div class="row">
          <span class="col-12 col-md-7">No games were found.</span>
        </div>
      </div>
    </div>

    <section v-if="purchaseRoyaleGame" ref="selectedGame" tabindex="-1" aria-label="Selected Game" class="selected-game">
      <b-button v-if="!isFullScreen" variant="secondary" class="mb-3" @click="backToGames">Go Back</b-button>
      <masterGameSummary :master-game="purchaseRoyaleGame.masterGame"></masterGameSummary>
      <b-button v-if="formIsValid" variant="primary" class="w-100 mt-2" :disabled="anyIsBusy" @click="addGame"> Purchase Game for {{ formatCurrency(purchaseRoyaleGame.cost) }} </b-button>
      <b-alert v-else variant="warning" :model-value="true">
        <strong>{{ purchaseRoyaleGame.masterGame.gameName }}</strong>
        can't be bought: {{ purchaseRoyaleGame.status }}
      </b-alert>
    </section>
    <div v-if="purchaseResult && !purchaseResult.success" class="alert purchase-error" :class="{ 'alert-danger': !purchaseResult.overridable, 'alert-warning': purchaseResult.overridable }">
      <h3 v-if="purchaseResult.overridable" class="alert-heading">Warning!</h3>
      <h3 v-if="!purchaseResult.overridable" class="alert-heading">Error!</h3>
      <ul>
        <li v-for="error in purchaseResult.errors" :key="error">{{ error }}</li>
      </ul>
    </div>
    <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true" class="purchase-error">{{ submit.errorInfo }}</b-alert>
  </responsiveModal>
</template>

<script lang="ts">
import { defineComponent, type PropType } from 'vue';

import {
  royaleClient,
  RoyalePossibleMasterGamesReleaseFilter,
  type PlayerClaimResultViewModel,
  type PossibleRoyaleMasterGameViewModel,
  type PurchaseRoyaleGameRequest,
  type RoyalePublisherViewModel
} from '@/api/clients';
import type { RoyaleGamePurchase } from '@/types/vueTypes';
import { formatCurrency } from '@/utilities/formatters';
import ResponsiveModal from '@/components/generic/responsiveModal.vue';
import PossibleRoyaleMasterGamesTable from '@/components/royale/possibleRoyaleMasterGamesTable.vue';
import GameSearchBox from '@/components/shared/gameSearchBox.vue';
import MasterGameSummary from '@/components/shared/masterGameSummary.vue';
import { useRequest } from '@/composables/useRequest';

interface RoyalePurchaseGameFormData {
  searchGameName: string;
  purchaseRoyaleGame: PossibleRoyaleMasterGameViewModel | null;
  purchaseResult: PlayerClaimResultViewModel | null;
  possibleMasterGames: PossibleRoyaleMasterGameViewModel[];
  searched: boolean;
  searchedTop: boolean;
  releaseFilter: RoyalePossibleMasterGamesReleaseFilter;
}

export default defineComponent({
  setup() {
    const releaseFilterOptions: { value: RoyalePossibleMasterGamesReleaseFilter; text: string }[] = [
      { value: RoyalePossibleMasterGamesReleaseFilter.All, text: 'All Possible Releases' },
      { value: RoyalePossibleMasterGamesReleaseFilter.ExpectedToReleaseInQuarter, text: 'Games Expected to Release in Quarter' },
      { value: RoyalePossibleMasterGamesReleaseFilter.ConfirmedReleaseInQuarter, text: 'Games with Confirmed Release in Quarter' }
    ];

    return { releaseFilterOptions, search: useRequest(), submit: useRequest() };
  },
  components: { PossibleRoyaleMasterGamesTable, GameSearchBox, MasterGameSummary, ResponsiveModal },
  props: {
    userRoyalePublisher: { type: Object as PropType<RoyalePublisherViewModel>, required: true }
  },
  emits: {
    gamePurchased: (_purchaseInfo: RoyaleGamePurchase) => true
  },
  data(): RoyalePurchaseGameFormData {
    return {
      searchGameName: '',
      purchaseRoyaleGame: null,
      purchaseResult: null,
      possibleMasterGames: [],
      searched: false,
      searchedTop: false,
      releaseFilter: RoyalePossibleMasterGamesReleaseFilter.All
    };
  },
  computed: {
    anyIsBusy(): boolean {
      return this.search.isBusy || this.submit.isBusy;
    },
    formIsValid(): boolean {
      return this.purchaseRoyaleGame !== null && this.purchaseRoyaleGame.isAvailable;
    },
    ownedGamesCount(): number {
      return this.userRoyalePublisher.publisherGames.length;
    }
  },
  methods: {
    formatCurrency,
    async initialize(): Promise<void> {
      this.search.reset();
      this.submit.reset();
      this.searchGameName = '';
      this.purchaseRoyaleGame = null;
      this.purchaseResult = null;
      this.possibleMasterGames = [];
      this.searched = false;
      await this.searchGame(false);
    },
    async listGames(): Promise<void> {
      this.searchGameName = '';
      await this.searchGame(false);
    },
    async searchGame(keepListVisibleWhileFetching: boolean): Promise<void> {
      this.purchaseResult = null;
      if (!keepListVisibleWhileFetching) {
        this.possibleMasterGames = [];
        this.searched = false;
        this.searchedTop = false;
      }

      const result = await this.search.makeRequest(
        () => royaleClient.possibleMasterGames(this.searchGameName || null, this.userRoyalePublisher.publisherID, this.releaseFilter),
        'Something went wrong when searching for games.'
      );
      if (!result.ok) {
        return;
      }

      const showGames = (): void => {
        this.possibleMasterGames = result.value;
        this.searched = true;
        this.purchaseRoyaleGame = null;
        this.searchedTop = !this.searchGameName;
      };
      if (this.purchaseRoyaleGame) {
        await this.getModal().slideBack(showGames);
      } else {
        showGames();
      }
    },
    async addGame(): Promise<void> {
      const purchaseRoyaleGame = this.purchaseRoyaleGame;
      if (!purchaseRoyaleGame) {
        return;
      }

      const request: PurchaseRoyaleGameRequest = {
        publisherID: this.userRoyalePublisher.publisherID,
        masterGameID: purchaseRoyaleGame.masterGame.masterGameID,
        expectedCost: purchaseRoyaleGame.cost
      };

      this.purchaseResult = null;
      const result = await this.submit.makeRequest(() => royaleClient.purchaseGame(request), 'Something went wrong with your purchase.');
      if (!result.ok) {
        return;
      }

      if (result.value.success) {
        const purchaseInfo: RoyaleGamePurchase = { gameName: purchaseRoyaleGame.masterGame.gameName, purchaseCost: purchaseRoyaleGame.cost };
        this.$emit('gamePurchased', purchaseInfo);
        //Don't close the modal, the user may want to buy more games.
        await this.searchGame(true);
        this.focusGameInTable(purchaseRoyaleGame);
        return;
      }

      this.purchaseResult = result.value;
    },
    async selectGame(game: PossibleRoyaleMasterGameViewModel): Promise<void> {
      await this.getModal().slideForward(() => {
        this.purchaseRoyaleGame = game;
        this.purchaseResult = null;
      });
      (this.$refs.selectedGame as HTMLElement | undefined)?.focus();
    },
    async backToGames(): Promise<void> {
      const selected = this.purchaseRoyaleGame;
      await this.getModal().slideBack(() => {
        this.purchaseRoyaleGame = null;
        this.purchaseResult = null;
      });
      if (selected) {
        this.focusGameInTable(selected);
      }
    },
    getModal(): InstanceType<typeof ResponsiveModal> {
      return this.$refs.modal as InstanceType<typeof ResponsiveModal>;
    },
    async focusGameInTable(game: PossibleRoyaleMasterGameViewModel): Promise<void> {
      await this.$nextTick();
      (this.$refs.gamesTable as InstanceType<typeof PossibleRoyaleMasterGamesTable> | undefined)?.focusGame(game.masterGame.masterGameID);
    }
  }
});
</script>
<style scoped>
.purchase-error {
  margin-top: 10px;
}
.selected-game:focus {
  outline: none;
}
.royale-games-shown-row .btn {
  flex-shrink: 0;
  white-space: nowrap;
}
</style>
