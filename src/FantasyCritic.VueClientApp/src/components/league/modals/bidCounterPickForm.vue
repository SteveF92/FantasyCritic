<template>
  <responsiveModal id="bid-counter-pick-form" ref="modal" v-slot="{ isFullScreen }" size="lg" title="Make a Counter Pick Bid" no-footer :on-back="chosenGame ? backToGames : null" @show="initialize">
    <p v-show="!chosenGame">
      You can use this form to place a bid on a game. Bids are processed on Saturday Nights. See the FAQ for more info. Games that have already released, or are confirmed not to release this year are
      not available to be counter picked.
    </p>

    <div v-if="!counterPickBiddingAllowed" class="alert alert-warning">No counter pick bids were placed before bids were revealed, so counter pick bidding is closed for this week.</div>

    <div v-if="publisherSlotsAreFilled" class="alert alert-danger">You have already filled all of your counter pick slots!</div>

    <div v-show="!chosenGame">
      <b-alert v-if="load.errorInfo" variant="danger" :model-value="true">{{ load.errorInfo }}</b-alert>
      <loadingSpinner v-if="load.isBusy" />

      <template v-if="availableCounterPicks">
        <template v-if="availableCounterPicks.length > 0">
          <h3>Available Counter Picks</h3>
          <possibleCounterPicksTable ref="gamesTable" :model-value="chosenGame" :possible-games="availableCounterPicks" @update:model-value="chooseGame"></possibleCounterPicksTable>
        </template>
        <b-alert v-else variant="info" :model-value="true">No games are available for counter picks.</b-alert>
      </template>
    </div>

    <section v-if="chosenGame" ref="selectedGame" tabindex="-1" aria-label="Selected Game" class="selected-game">
      <b-button v-if="!isFullScreen" variant="secondary" class="mb-3" @click="backToGames">Go Back</b-button>
      <masterGameSummary v-if="chosenGame.masterGame" :master-game="chosenGame.masterGame"></masterGameSummary>
      <h4 v-else class="text-center">{{ chosenGame.gameName }}</h4>
      <p v-if="chosenGame.publisherName" class="mt-3 text-center">Currently owned by {{ chosenGame.publisherName }}</p>

      <form v-if="chosenGame.masterGame" class="topic-break" @submit.prevent="bidGame">
        <div class="mb-3">
          <label for="counterPickBidAmount" class="form-label">Bid Amount (Remaining: {{ formatCurrency(requiredUserPublisher.budget, 0) }})</label>
          <ValidationField v-slot="{ errors }" :model-value="bidAmount" name="bidAmount" label="Bid Amount" :rules="bidAmountRules" validate-on-mount>
            <input id="counterPickBidAmount" v-model.number="bidAmount" type="number" class="form-control" aria-describedby="counterPickBidAmount-error" />
            <span id="counterPickBidAmount-error" class="text-danger">{{ errors[0] }}</span>
          </ValidationField>
        </div>

        <b-button type="submit" variant="primary" class="w-100" :disabled="!canPlaceBid">Place Counter Pick Bid</b-button>
      </form>
      <b-alert v-else variant="warning" :model-value="true">Unfortunately, you cannot make a counter pick bid for a game that is not linked to a master game.</b-alert>

      <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true" class="mt-3">{{ submit.errorInfo }}</b-alert>
      <b-alert v-if="bidResult" variant="danger" :model-value="true" class="mt-3">
        <p class="fs-5 mb-2">Error!</p>
        <ul class="mb-0">
          <li v-for="error in bidResult.errors" :key="error">{{ error }}</li>
        </ul>
      </b-alert>
    </section>
  </responsiveModal>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapActions, mapState } from 'pinia';

import { leagueClient, type PickupBidRequest, type PickupBidResultViewModel, type PublisherGameViewModel } from '@/api/clients';
import { useLeagueStore } from '@/store/leagueStore';
import { formatCurrency } from '@/utilities/formatters';
import LoadingSpinner from '@/components/generic/loadingSpinner.vue';
import ResponsiveModal from '@/components/generic/responsiveModal.vue';
import PossibleCounterPicksTable from '@/components/league/possibleCounterPicksTable.vue';
import MasterGameSummary from '@/components/shared/masterGameSummary.vue';
import { useRequest } from '@/composables/useRequest';
import { useValidationForm } from '@/validation';

interface BidCounterPickFormData {
  chosenGame: PublisherGameViewModel | null;
  bidAmount: number | '';
  bidResult: PickupBidResultViewModel | null;
  // Null until they've loaded.
  availableCounterPicks: PublisherGameViewModel[] | null;
}

export default defineComponent({
  setup() {
    const { meta: formMeta } = useValidationForm();
    return { formMeta, load: useRequest(), submit: useRequest() };
  },
  components: {
    LoadingSpinner,
    MasterGameSummary,
    PossibleCounterPicksTable,
    ResponsiveModal
  },
  data(): BidCounterPickFormData {
    return {
      chosenGame: null,
      bidAmount: 0,
      bidResult: null,
      availableCounterPicks: null
    };
  },
  computed: {
    ...mapState(useLeagueStore, ['requiredLeagueYear', 'requiredUserPublisher', 'counterPickBiddingAllowed']),
    bidAmountRules(): string {
      return `required|integer|min_value:${this.requiredLeagueYear.settings.minimumBidAmount}|max_value:${this.requiredUserPublisher.budget}`;
    },
    canPlaceBid(): boolean {
      return this.formMeta.valid && !this.publisherSlotsAreFilled && this.counterPickBiddingAllowed && !this.submit.isBusy;
    },
    publisherSlotsAreFilled(): boolean {
      const userGames = this.requiredUserPublisher.games;
      const counterPickSlots = this.requiredLeagueYear.settings.slots.counterPickSlots.length;
      const counterPicks = userGames.filter((x) => x.counterPick);
      return counterPicks.length >= counterPickSlots;
    }
  },
  methods: {
    ...mapActions(useLeagueStore, ['notifyAction']),
    formatCurrency,
    async initialize(): Promise<void> {
      this.chosenGame = null;
      this.availableCounterPicks = null;
      this.clearBid();

      const result = await this.load.makeRequest(() => leagueClient.possibleCounterPicks(this.requiredUserPublisher.publisherID), 'Failed to load counter picks.');
      if (!result.ok) {
        return;
      }
      this.availableCounterPicks = result.value.filter((x) => x.willRelease && !x.released);
    },
    async chooseGame(game: PublisherGameViewModel): Promise<void> {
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
      (this.$refs.gamesTable as InstanceType<typeof PossibleCounterPicksTable> | undefined)?.focusGame(game.publisherGameID);
    },
    getModal(): InstanceType<typeof ResponsiveModal> {
      return this.$refs.modal as InstanceType<typeof ResponsiveModal>;
    },
    async bidGame(): Promise<void> {
      const masterGame = this.chosenGame?.masterGame;
      const bidAmount = this.bidAmount;
      if (!masterGame || bidAmount === '' || !this.canPlaceBid) {
        return;
      }

      const request: PickupBidRequest = {
        publisherID: this.requiredUserPublisher.publisherID,
        masterGameID: masterGame.masterGameID,
        bidAmount,
        counterPick: true,
        allowIneligibleSlot: false //This has no bearing on a counter pick request, but we must include it regardless. This could change if we add special slots for counter picks.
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

      this.getModal().hide();
      await this.notifyAction(`Bid for ${masterGame.gameName} for $${bidAmount} was made.`);
    },
    clearBid(): void {
      this.submit.reset();
      this.bidAmount = this.requiredLeagueYear.settings.minimumBidAmount;
      this.bidResult = null;
    }
  }
});
</script>

<style scoped>
.selected-game:focus {
  outline: none;
}
</style>
