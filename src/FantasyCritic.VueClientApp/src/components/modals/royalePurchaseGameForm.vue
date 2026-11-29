<template>
  <b-modal id="royalePurchaseGameForm" size="lg" title="Purchase Game" no-footer @show="initialize">
    <b-alert v-if="search.errorInfo" variant="danger" :model-value="true" class="purchase-error">{{ search.errorInfo }}</b-alert>
    <p class="text-black">
      You can purchase up to 15 games, provided you have the money.
      <br />
      You currently have
      <strong>{{ ownedGamesCount }}</strong>
      game(s).
    </p>

    <form method="post" class="form-horizontal" role="form" @submit.prevent="searchGame(false)">
      <div class="form-group">
        <label for="royale-release-filter" class="control-label">Games shown</label>
        <div class="d-flex mb-3 royale-games-shown-row">
          <b-form-select id="royale-release-filter" v-model="releaseFilter" :options="releaseFilterOptions" class="flex-fill mr-2"></b-form-select>
          <b-button type="button" variant="secondary" @click="listGames">List Games</b-button>
        </div>

        <label for="searchGameName" class="control-label">Game Name</label>
        <div class="input-group game-search-input">
          <input id="searchGameName" v-model="searchGameName" name="searchGameName" type="text" class="form-control input" />
          <span class="input-group-btn">
            <b-button variant="info" :disabled="!searchGameName" @click="searchGame(false)">Search Game</b-button>
          </span>
        </div>

        <h3 v-if="searchedTop" class="text-black">Top games</h3>
        <possibleRoyaleMasterGamesTable
          v-if="possibleMasterGames.length > 0"
          v-model="purchaseRoyaleGame"
          :possible-games="possibleMasterGames"
          @update:model-value="newGameSelected"></possibleRoyaleMasterGamesTable>

        <div
          v-show="searched && !purchaseRoyaleGame && possibleMasterGames.length === 0"
          class="alert"
          :class="{ 'alert-info': possibleMasterGames.length > 0, 'alert-warning': possibleMasterGames.length === 0 }">
          <div class="row">
            <span class="col-12 col-md-7">No games were found.</span>
          </div>
        </div>

        <label v-if="purchaseRoyaleGame" for="purchaseRoyaleGame" class="control-label">Selected Game: {{ purchaseRoyaleGame.masterGame.gameName }}</label>
      </div>
    </form>

    <div class="form-horizontal">
      <div>
        <b-button v-if="purchaseRoyaleGame && formIsValid" variant="primary" class="full-width-button" :disabled="anyIsBusy" @click="addGame">
          Purchase Game for {{ formatCurrency(purchaseRoyaleGame.cost) }}
        </b-button>
        <b-alert v-else-if="purchaseRoyaleGame" variant="warning" :model-value="true">
          <strong>{{ purchaseRoyaleGame.masterGame.gameName }}</strong>
          can't be bought: {{ purchaseRoyaleGame.status }}
        </b-alert>
      </div>
      <div v-if="purchaseResult && !purchaseResult.success" class="alert purchase-error" :class="{ 'alert-danger': !purchaseResult.overridable, 'alert-warning': purchaseResult.overridable }">
        <h3 v-if="purchaseResult.overridable" class="alert-heading">Warning!</h3>
        <h3 v-if="!purchaseResult.overridable" class="alert-heading">Error!</h3>
        <ul>
          <li v-for="error in purchaseResult.errors" :key="error">{{ error }}</li>
        </ul>
      </div>
      <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true" class="purchase-error">{{ submit.errorInfo }}</b-alert>
    </div>
  </b-modal>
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
import PossibleRoyaleMasterGamesTable from '@/components/possibleRoyaleMasterGamesTable.vue';
import { useRequest } from '@/composables/useRequest';

interface RoyalePurchaseGameFormData {
  searchGameName: string | null;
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
  components: { PossibleRoyaleMasterGamesTable },
  props: {
    userRoyalePublisher: { type: Object as PropType<RoyalePublisherViewModel>, required: true }
  },
  emits: {
    gamePurchased: (_purchaseInfo: RoyaleGamePurchase) => true
  },
  data(): RoyalePurchaseGameFormData {
    return {
      searchGameName: null,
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
      this.searchGameName = null;
      this.purchaseRoyaleGame = null;
      this.purchaseResult = null;
      this.possibleMasterGames = [];
      this.searched = false;
      await this.searchGame(false);
    },
    async listGames(): Promise<void> {
      this.searchGameName = null;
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
        'Failed to search for games.'
      );
      if (!result.ok) {
        return;
      }

      this.possibleMasterGames = result.value;
      this.searched = true;
      this.purchaseRoyaleGame = null;
      this.searchedTop = !this.searchGameName;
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
      const result = await this.submit.makeRequest(() => royaleClient.purchaseGame(request), 'Failed to purchase the game.');
      if (!result.ok) {
        return;
      }

      if (result.value.success) {
        const purchaseInfo: RoyaleGamePurchase = { gameName: purchaseRoyaleGame.masterGame.gameName, purchaseCost: purchaseRoyaleGame.cost };
        this.$emit('gamePurchased', purchaseInfo);
        //Don't close the modal, the user may want to buy more games.
        this.purchaseRoyaleGame = null;
        await this.searchGame(true);
        return;
      }

      this.purchaseResult = result.value;
    },
    newGameSelected(): void {
      this.purchaseResult = null;
    }
  }
});
</script>
<style scoped>
.purchase-error {
  margin-top: 10px;
}
.royale-games-shown-row .btn {
  flex-shrink: 0;
  white-space: nowrap;
}
.game-search-input {
  margin-bottom: 15px;
}
.text-black {
  color: black;
}
</style>
