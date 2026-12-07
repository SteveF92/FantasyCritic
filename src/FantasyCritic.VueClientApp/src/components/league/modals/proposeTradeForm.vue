<template>
  <responsiveModal id="propose-trade-form" ref="modal" v-slot="{ isFullScreen }" size="lg" title="Propose Trade" no-footer :on-back="addingTo ? backToTrade : null" @show="clearData">
    <form v-show="!addingTo" @submit.prevent="proposeTrade">
      <div class="mb-3">
        <label for="trade-counter-party" class="form-label">Publisher to trade with</label>
        <b-form-select id="trade-counter-party" v-model="counterPartyID" :disabled="submit.isBusy" @update:model-value="clearReceived">
          <option v-for="publisher in otherPublishers" :key="publisher.publisherID" :value="publisher.publisherID">
            {{ publisher.publisherName }}
          </option>
        </b-form-select>
      </div>

      <template v-if="counterParty">
        <div class="trade-sides">
          <tradeSide
            ref="offer"
            v-model="offeredBudget"
            heading="Offer"
            :games="offeredGames"
            :can-add-game="getAvailableGames('offer').length > 0"
            :current-budget="requiredUserPublisher.budget"
            :disabled="submit.isBusy"
            @add="startAddingTo('offer')"
            @remove="removeGame('offer', $event)"></tradeSide>
          <tradeSide
            ref="receive"
            v-model="receivedBudget"
            heading="Receive"
            :games="receivedGames"
            :can-add-game="getAvailableGames('receive').length > 0"
            :current-budget="counterParty.budget"
            :disabled="submit.isBusy"
            @add="startAddingTo('receive')"
            @remove="removeGame('receive', $event)"></tradeSide>
        </div>

        <div class="my-3">
          <label for="trade-message" class="form-label">Message (All players will see this message.)</label>
          <textarea id="trade-message" v-model="message" class="form-control" rows="3"></textarea>
        </div>

        <b-button type="submit" variant="primary" class="w-100" :disabled="!formMeta.valid || submit.isBusy">Propose Trade</b-button>
      </template>

      <b-alert v-if="showTradeError && tradeError" variant="warning" :model-value="true" class="mt-3">{{ tradeError }}</b-alert>
      <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true" class="mt-3">{{ submit.errorInfo }}</b-alert>
    </form>

    <section v-if="addingTo" ref="addGame" tabindex="-1" aria-labelledby="trade-add-game-heading" class="add-game">
      <b-button v-if="!isFullScreen" variant="secondary" class="mb-3" @click="backToTrade">Go Back</b-button>
      <h3 id="trade-add-game-heading">{{ addingTo === 'offer' ? 'Offer' : 'Receive' }}</h3>
      <ul role="list" class="available-games">
        <li v-for="game in getAvailableGames(addingTo)" :key="game.publisherGameID">
          <button type="button" class="game-button" @click="addGame(game)">
            <tradeGameCover v-if="game.masterGame" :master-game="game.masterGame" :counter-pick="game.counterPick"></tradeGameCover>
          </button>
        </li>
      </ul>
    </section>
  </responsiveModal>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapActions, mapState } from 'pinia';

import { leagueClient, type ProposeTradeRequest, type PublisherGameViewModel, type PublisherViewModel } from '@/api/clients';
import { useLeagueStore } from '@/store/leagueStore';
import ResponsiveModal from '@/components/generic/responsiveModal.vue';
import TradeGameCover from '@/components/league/tradeGameCover.vue';
import TradeSide from '@/components/league/tradeSide.vue';
import { useRequest } from '@/composables/useRequest';
import { useValidationForm } from '@/validation';

type Side = 'offer' | 'receive';

interface ProposeTradeFormData {
  counterPartyID: string | null;
  offeredGames: PublisherGameViewModel[];
  receivedGames: PublisherGameViewModel[];
  offeredBudget: number | '';
  receivedBudget: number | '';
  message: string;
  addingTo: Side | null;
  showTradeError: boolean;
}

export default defineComponent({
  setup() {
    const { meta: formMeta } = useValidationForm();
    return { formMeta, submit: useRequest() };
  },
  components: {
    ResponsiveModal,
    TradeGameCover,
    TradeSide
  },
  data(): ProposeTradeFormData {
    return {
      counterPartyID: null,
      offeredGames: [],
      receivedGames: [],
      offeredBudget: 0,
      receivedBudget: 0,
      message: '',
      addingTo: null,
      showTradeError: false
    };
  },
  computed: {
    ...mapState(useLeagueStore, ['requiredLeagueYear', 'requiredUserPublisher']),
    otherPublishers(): PublisherViewModel[] {
      return this.requiredLeagueYear.publishers.filter((x) => x.publisherID !== this.requiredUserPublisher.publisherID && !!x.userID);
    },
    counterParty(): PublisherViewModel | undefined {
      return this.otherPublishers.find((x) => x.publisherID === this.counterPartyID);
    },
    tradeError(): string {
      if (this.offeredGames.length === 0 && this.receivedGames.length === 0) {
        return 'A trade must involve at least one game.';
      }

      if (this.offeredGames.length === 0 && !this.offeredBudget) {
        return 'You must offer something.';
      }

      if (this.receivedGames.length === 0 && !this.receivedBudget) {
        return 'You must receive something.';
      }

      if (this.offeredBudget && this.receivedBudget) {
        return 'You cannot have budget on both sides of the trade.';
      }

      if (!this.message.trim()) {
        return 'You must include a message.';
      }

      return '';
    }
  },
  methods: {
    ...mapActions(useLeagueStore, ['notifyAction']),
    // Not the unlinked ones: the server refuses a trade with one.
    getAvailableGames(side: Side): PublisherGameViewModel[] {
      const publisher = side === 'offer' ? this.requiredUserPublisher : this.counterParty;
      const gamesInTrade = this.getGamesInTrade(side);
      return publisher?.games.filter((x) => x.masterGame && !gamesInTrade.some((y) => y.publisherGameID === x.publisherGameID)) ?? [];
    },
    getGamesInTrade(side: Side): PublisherGameViewModel[] {
      return side === 'offer' ? this.offeredGames : this.receivedGames;
    },
    async startAddingTo(side: Side): Promise<void> {
      await this.getModal().slideForward(() => {
        this.addingTo = side;
      });
      (this.$refs.addGame as HTMLElement | undefined)?.focus();
    },
    async addGame(game: PublisherGameViewModel): Promise<void> {
      if (!this.addingTo) {
        return;
      }

      this.getGamesInTrade(this.addingTo).push(game);
      this.submit.reset();
      await this.backToTrade();
    },
    async backToTrade(): Promise<void> {
      const side = this.addingTo;
      if (!side) {
        return;
      }

      await this.getModal().slideBack(() => {
        this.addingTo = null;
      });
      (this.$refs[side] as InstanceType<typeof TradeSide> | undefined)?.focusAddButton();
    },
    removeGame(side: Side, game: PublisherGameViewModel): void {
      const games = this.getGamesInTrade(side);
      games.splice(games.indexOf(game), 1);
      this.submit.reset();
    },
    getModal(): InstanceType<typeof ResponsiveModal> {
      return this.$refs.modal as InstanceType<typeof ResponsiveModal>;
    },
    async proposeTrade(): Promise<void> {
      this.showTradeError = true;
      if (!this.counterParty || this.tradeError || !this.formMeta.valid || this.submit.isBusy) {
        return;
      }

      const request: ProposeTradeRequest = {
        proposerPublisherID: this.requiredUserPublisher.publisherID,
        counterPartyPublisherID: this.counterParty.publisherID,
        proposerPublisherGameIDs: this.offeredGames.map((x) => x.publisherGameID),
        counterPartyPublisherGameIDs: this.receivedGames.map((x) => x.publisherGameID),
        proposerBudgetSendAmount: this.offeredBudget || 0,
        counterPartyBudgetSendAmount: this.receivedBudget || 0,
        message: this.message.trim()
      };

      const result = await this.submit.makeRequest(() => leagueClient.proposeTrade(request), 'Something went wrong with your trade proposal.');
      if (result.ok) {
        this.getModal().hide();
        await this.notifyAction('You proposed a trade.');
      }
    },
    clearData(): void {
      this.counterPartyID = null;
      this.offeredGames = [];
      this.offeredBudget = 0;
      this.message = '';
      this.addingTo = null;
      this.clearReceived();
    },
    clearReceived(): void {
      this.receivedGames = [];
      this.receivedBudget = 0;
      this.showTradeError = false;
      this.submit.reset();
    }
  }
});
</script>

<style scoped>
.trade-sides {
  display: grid;
  grid-template-columns: 1fr 1fr;
  gap: 1rem;
}

.available-games {
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(6.25rem, 1fr));
  gap: 0.75rem 0.5rem;
  margin: 0;
  padding: 0;
  list-style: none;
}

.game-button {
  width: 100%;
  padding: 0;
  border: 0;
  background: none;
}

.game-button:hover {
  opacity: 0.8;
}

.add-game:focus {
  outline: none;
}
</style>
