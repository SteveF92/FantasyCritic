<template>
  <div v-if="publisher">
    <div class="publisher-header framed-box bg-secondary">
      <div class="publisher-summary">
        <div class="publisher-name-and-icon">
          <div v-if="publisher.publisherIcon && iconIsValid" class="publisher-icon">
            {{ publisher.publisherIcon }}
          </div>
          <div class="publisher-name-and-slogan">
            <h1 class="publisher-name">{{ publisher.publisherName }}</h1>
            <p v-if="publisher.publisherSlogan" class="publisher-slogan fs-3 fw-bold">"{{ publisher.publisherSlogan }}"</p>
          </div>
        </div>
        <dl class="label-value-list fs-5">
          <div>
            <dt>Player Name:</dt>
            <dd>
              <router-link :to="{ name: 'royaleHistory', params: { userid: publisher.userID } }">{{ publisher.playerName }}</router-link>
            </dd>
          </div>
          <div>
            <dt>Year/Quarter:</dt>
            <dd>
              <router-link :to="{ name: 'criticsRoyale', params: { year: publisher.yearQuarter.year, quarter: publisher.yearQuarter.quarter } }">
                {{ publisher.yearQuarter.year }}-Q{{ publisher.yearQuarter.quarter }}
              </router-link>
            </dd>
          </div>
          <div>
            <dt>Rank:</dt>
            <dd>{{ publisher.ranking ?? '--' }}</dd>
          </div>
          <div>
            <dt>Total Points:</dt>
            <dd>{{ formatScore(publisher.totalFantasyPoints, 2) }}</dd>
          </div>
          <div>
            <dt>Remaining Budget:</dt>
            <dd>{{ formatCurrency(publisher.budget) }}</dd>
          </div>
        </dl>
        <ul v-if="publisher.quartersWon.length > 0" class="won-quarters" role="list">
          <li v-for="quarter in publisher.quartersWon" :key="`${quarter.year}-${quarter.quarter}`" class="badge text-bg-success">
            <font-awesome-icon icon="crown" class="text-primary" />
            {{ quarter.year }}-Q{{ quarter.quarter }} Winner
          </li>
        </ul>
      </div>

      <div v-if="userIsPublisher && !quarterIsFinished" class="user-actions">
        <b-button v-b-modal="'royalePurchaseGameForm'" variant="primary">Purchase a Game</b-button>
        <b-button v-b-modal="'royaleChangePublisherNameForm'" variant="secondary">Change Publisher Name</b-button>
        <b-button v-if="isPlusUser" v-b-modal="'royaleChangePublisherIconForm'" variant="secondary">Change Publisher Icon</b-button>
        <b-button v-if="isPlusUser" v-b-modal="'royaleChangePublisherSloganForm'" variant="secondary">Change Publisher Slogan</b-button>

        <royalePurchaseGameForm :user-royale-publisher="publisher" @gamePurchased="gamePurchased"></royalePurchaseGameForm>
        <royaleChangePublisherNameForm :user-royale-publisher="publisher" @publisherNameChanged="publisherNameChanged"></royaleChangePublisherNameForm>
        <royaleChangePublisherIconForm :user-royale-publisher="publisher" @publisherIconChanged="publisherIconChanged"></royaleChangePublisherIconForm>
        <royaleChangePublisherSloganForm :user-royale-publisher="publisher" @publisherSloganChanged="publisherSloganChanged"></royaleChangePublisherSloganForm>
      </div>
    </div>

    <b-alert v-if="load.errorInfo" variant="danger" :model-value="true">{{ load.errorInfo }}</b-alert>

    <h2>Games</h2>
    <b-table v-if="publisher.publisherGames.length !== 0" striped bordered small responsive :items="publisher.publisherGames" :fields="allGameFields" :tbody-tr-class="publisherGameRowClass">
      <template #cell(details.masterGame.gameName)="data">
        <template v-if="data.item.details">
          <span class="master-game-popover">
            <masterGamePopover :master-game="data.item.details.masterGame"></masterGamePopover>
          </span>

          <span v-if="data.item.currentlyIneligible" class="game-ineligible">
            Ineligible
            <b-popover title="What does this mean?" teleport-to="body">
              <template #target>
                <font-awesome-icon color="white" size="lg" icon="info-circle" />
              </template>
              <p>This game's status has changed since it was purchased, and it is currently ineligible based on the royale rules. Any points the game receives will NOT count.</p>
              <p>Alternatively, this can happen if the game was purchased the same day as it released, but before the site was updated with the correct release date.</p>
              <p>The game can be dropped for a full refund.</p>
            </b-popover>
          </span>

          <span v-if="data.item.gameHidden" class="game-ineligible">
            Hidden
            <font-awesome-icon v-b-popover.hover.focus="getHiddenText('game')" color="white" size="lg" icon="eye-slash" />
          </span>
        </template>
        <span v-else class="hidden-text">Hidden Until Release</span>
      </template>
      <template #cell(details.masterGame.maximumReleaseDate)="data">
        <template v-if="data.item.details">{{ getReleaseDate(data.item.details.masterGame) }}</template>
        <template v-else>--</template>
      </template>
      <template #cell(details.amountSpent)="data">
        <template v-if="data.item.details">{{ formatCurrency(data.item.details.amountSpent) }}</template>
        <template v-else>--</template>
      </template>
      <template #cell(advertisingMoney)="data">
        <button
          v-if="userIsPublisher && !data.item.details?.locked && !quarterIsFinished"
          v-b-modal="'setAdvertisingMoneyModal'"
          type="button"
          class="link-button position-relative"
          @click="selectGame(data.item)">
          <span class="visually-hidden">Set advertising budget: </span>
          {{ formatCurrency(data.item.advertisingMoney) }}
          <font-awesome-icon icon="pen"></font-awesome-icon>
        </button>
        <template v-else>{{ formatCurrency(data.item.advertisingMoney) }}</template>
      </template>
      <template #cell(details.masterGame.criticScore)="data">
        <template v-if="data.item.details">
          {{ formatScore(data.item.details.masterGame.criticScore, 2) }}
        </template>
      </template>
      <template #cell(fantasyPoints)="data">
        {{ formatScore(data.item.fantasyPoints, 2) }}
      </template>
      <template #cell(timestamp)="data">
        {{ formatDateIso(data.item.timestamp) }}
      </template>
      <template #cell(actions)="data">
        <template v-if="data.item.details?.locked">Locked</template>
        <template v-else>
          <b-button v-b-modal="'sellRoyaleGameModal'" variant="danger" class="w-100" @click="selectGame(data.item)">Sell</b-button>
          <div v-if="getLockCountdown(data.item.details?.lockDateTime)" class="small text-center text-nowrap">{{ getLockCountdown(data.item.details?.lockDateTime) }}</div>
        </template>
      </template>
    </b-table>
    <div v-else class="alert alert-info">
      <template v-if="userIsPublisher">You have not bought any games yet!</template>
      <template v-else>This publisher has not bought any games yet.</template>
    </div>

    <sellRoyaleGameModal :publisher-game="gameToModify" @gameSold="gameSold" @saleFailed="fetchPublisher"></sellRoyaleGameModal>
    <royaleSetAdvertisingBudgetForm :publisher-game="gameToModify" :year="publisher.yearQuarter.year" @budgetSet="fetchPublisher"></royaleSetAdvertisingBudgetForm>
  </div>
  <b-alert v-else-if="load.errorInfo" variant="danger" :model-value="true">{{ load.errorInfo }}</b-alert>
  <loadingSpinner v-else />

  <div v-if="publisher && publisher.statistics.length > 0" class="royale-chart-container framed-box">
    <RoyalePublisherGraph :royale-publishers="[publisher]"></RoyalePublisherGraph>
  </div>

  <section v-if="publisher && publisher.publisherActions.length > 0">
    <h2>Action History</h2>
    <b-table striped bordered small responsive :items="publisher.publisherActions" :fields="actionFields">
      <template #cell(timestamp)="data">
        {{ formatDateTime(data.item.timestamp) }}
      </template>
      <template #cell(masterGame.gameName)="data">
        <template v-if="data.item.masterGame">
          <span class="master-game-popover">
            <masterGamePopover :master-game="data.item.masterGame"></masterGamePopover>
          </span>
          <span v-if="data.item.gameHidden" class="game-ineligible">
            Hidden
            <font-awesome-icon v-b-popover.hover.focus="getHiddenText('action')" color="white" size="lg" icon="eye-slash" />
          </span>
        </template>
        <span v-else class="hidden-text">Hidden Until Release</span>
      </template>
      <template #cell(description)="data">
        <span v-if="data.item.description" class="preserve-whitespace">
          {{ data.item.description }}
        </span>
        <span v-else class="hidden-text">Hidden Until Release</span>
      </template>
    </b-table>
  </section>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapState } from 'pinia';
import type { TableField, TableRowType, TableStrictClassValue } from 'bootstrap-vue-next';
import { DateTime } from 'luxon';

import { royaleClient, type MasterGameYearViewModel, type RoyaleActionViewModel, type RoyalePublisherGameViewModel, type RoyalePublisherViewModel } from '@/api/clients';
import { formatMoney, numericComparer, publisherIconIsValid } from '@/globalFunctions';
import { useAuthStore } from '@/store/authStore';
import type { PopoverContent, RoyaleGamePurchase } from '@/types/vueTypes';
import { formatCurrency, formatDateIso, formatDateTime, formatScore } from '@/utilities/formatters';
import { asOwnRoyalePublisherGame, type OwnRoyalePublisherGame } from '@/utilities/royaleGames';
import { makeToast } from '@/utilities/toast';
import LoadingSpinner from '@/components/generic/loadingSpinner.vue';
import RoyaleChangePublisherIconForm from '@/components/royale/modals/royaleChangePublisherIconForm.vue';
import RoyaleChangePublisherNameForm from '@/components/royale/modals/royaleChangePublisherNameForm.vue';
import RoyaleChangePublisherSloganForm from '@/components/royale/modals/royaleChangePublisherSloganForm.vue';
import RoyalePurchaseGameForm from '@/components/royale/modals/royalePurchaseGameForm.vue';
import RoyaleSetAdvertisingBudgetForm from '@/components/royale/modals/royaleSetAdvertisingBudgetForm.vue';
import SellRoyaleGameModal from '@/components/royale/modals/sellRoyaleGameModal.vue';
import RoyalePublisherGraph from '@/components/royale/royalePublisherGraph.vue';
import MasterGamePopover from '@/components/shared/masterGamePopover.vue';
import { useRequest } from '@/composables/useRequest';

definePage({
  name: 'royalePublisher',
  path: '/royale-publisher/:publisherid',
  meta: {
    title: 'Royale Publisher',
    isPublic: true
  },
  props: true
});

interface RoyalePublisherData {
  publisher: RoyalePublisherViewModel | null;
  gameToModify: OwnRoyalePublisherGame | null;
}

export default defineComponent({
  setup() {
    const gameFields: TableField<RoyalePublisherGameViewModel>[] = [
      { key: 'details.masterGame.gameName', label: 'Game', thClass: 'bg-primary', sortable: true },
      { key: 'details.masterGame.maximumReleaseDate', label: 'Release Date', sortable: true, thClass: 'bg-primary' },
      { key: 'details.amountSpent', label: 'Amount Spent', thClass: 'bg-primary', sortable: true, sortCompare: numericComparer },
      { key: 'advertisingMoney', label: 'Advertising Budget', thClass: 'bg-primary', sortable: true, sortCompare: numericComparer },
      { key: 'details.masterGame.criticScore', label: 'Critic Score', thClass: 'bg-primary', sortable: true, sortCompare: numericComparer },
      { key: 'fantasyPoints', label: 'Fantasy Points', thClass: 'bg-primary', sortable: true, sortCompare: numericComparer },
      { key: 'timestamp', label: 'Purchase Date', thClass: 'bg-primary', sortable: true }
    ];
    const actionFields: TableField<RoyaleActionViewModel>[] = [
      { key: 'timestamp', label: 'Timestamp', sortable: true, thClass: 'bg-primary' },
      { key: 'actionType', label: 'Action Type', sortable: true, thClass: 'bg-primary' },
      { key: 'masterGame.gameName', label: 'Game', thClass: 'bg-primary', sortable: true },
      { key: 'description', label: 'Description', thClass: 'bg-primary' }
    ];
    const actionsField: TableField<RoyalePublisherGameViewModel> = { key: 'actions', thClass: 'bg-primary', label: 'Actions' };

    return { gameFields, actionFields, actionsField, load: useRequest() };
  },
  components: {
    RoyaleChangePublisherNameForm,
    RoyaleChangePublisherIconForm,
    RoyalePurchaseGameForm,
    MasterGamePopover,
    SellRoyaleGameModal,
    RoyaleSetAdvertisingBudgetForm,
    RoyaleChangePublisherSloganForm,
    RoyalePublisherGraph,
    LoadingSpinner
  },
  props: {
    publisherid: { type: String, required: true }
  },
  data(): RoyalePublisherData {
    return {
      publisher: null,
      gameToModify: null
    };
  },
  computed: {
    ...mapState(useAuthStore, ['isPlusUser', 'isAuth']),
    userIsPublisher(): boolean {
      const authStore = useAuthStore();
      return this.isAuth && this.publisher !== null && this.publisher.userID === authStore.userInfo?.userID;
    },
    allGameFields(): TableField<RoyalePublisherGameViewModel>[] {
      let allFields = this.gameFields.slice();
      if (this.userIsPublisher && this.publisher !== null && this.publisher.publisherGames.some((x) => !x.details?.locked) && !this.quarterIsFinished) {
        allFields.push(this.actionsField);
      }
      return allFields;
    },
    iconIsValid(): boolean {
      if (!this.publisher) {
        return false;
      }
      return publisherIconIsValid(this.publisher.publisherIcon ?? '');
    },
    quarterIsFinished(): boolean {
      if (!this.publisher) {
        return false;
      }
      return this.publisher.yearQuarter.finished;
    }
  },
  watch: {
    async publisherid() {
      this.publisher = null;
      this.gameToModify = null;
      await this.fetchPublisher();
    }
  },
  async created() {
    await this.fetchPublisher();
  },
  methods: {
    formatCurrency,
    formatDateIso,
    formatDateTime,
    formatScore,
    async fetchPublisher(): Promise<void> {
      const result = await this.load.makeRequest(() => royaleClient.getRoyalePublisher(this.publisherid), 'Something went wrong when fetching this royale publisher.');
      if (result.ok) {
        this.publisher = result.value;
      }
    },
    async gamePurchased(purchaseInfo: RoyaleGamePurchase): Promise<void> {
      await this.fetchPublisher();
      let message = purchaseInfo.gameName + ' was purchased for ' + formatMoney(purchaseInfo.purchaseCost, 2);
      makeToast(message);
    },
    async publisherNameChanged(): Promise<void> {
      await this.fetchPublisher();
      let message = 'Publisher name changed.';
      makeToast(message);
    },
    async publisherIconChanged(): Promise<void> {
      await this.fetchPublisher();
      let message = 'Publisher icon changed.';
      makeToast(message);
    },
    async publisherSloganChanged(): Promise<void> {
      await this.fetchPublisher();
      let message = 'Publisher slogan changed.';
      makeToast(message);
    },
    selectGame(publisherGame: RoyalePublisherGameViewModel): void {
      this.gameToModify = asOwnRoyalePublisherGame(publisherGame);
    },
    async gameSold(soldMessage: string): Promise<void> {
      await this.fetchPublisher();
      makeToast(soldMessage);
    },
    getReleaseDate(game: MasterGameYearViewModel): string {
      if (game.releaseDate) {
        return DateTime.fromISO(game.releaseDate).toFormat('yyyy-MM-dd');
      }
      return game.estimatedReleaseDate + ' (Estimated)';
    },
    publisherGameRowClass(item: RoyalePublisherGameViewModel | null, type: TableRowType): TableStrictClassValue {
      if (!item || type !== 'row') {
        return '';
      }
      if (item.currentlyIneligible) {
        return 'table-warning';
      }

      return '';
    },
    getLockCountdown(lockDateTime: string | undefined): string | null {
      if (!lockDateTime) {
        return null;
      }
      const now = DateTime.now();
      const lock = DateTime.fromISO(lockDateTime);
      const totalHours = lock.diff(now, 'hours').hours;
      if (totalHours <= 0) {
        return null;
      }
      const diff = lock.diff(now, ['days', 'hours']);
      const days = Math.floor(diff.days);
      const hours = Math.floor(diff.hours);
      if (days < 5) {
        if (days === 0) {
          return `Locks in ${hours}h`;
        }
        return `Locks in ${days}d ${hours}h`;
      }
      return `Locks in ${days} days`;
    },
    getHiddenText(gameOrAction: string): PopoverContent {
      return {
        title: 'What does this mean?',
        body: `This ${gameOrAction} is hidden from other players. See the Royale home page for more details.`
      };
    }
  }
});
</script>

<style scoped>
.publisher-header {
  margin: 10px 0 1rem;
  padding: 5px 10px;
  display: flex;
  flex-wrap: wrap;
  column-gap: 1rem;
}

.publisher-summary {
  flex: 1 1 0;
  min-width: 0;
}

.publisher-name-and-icon {
  display: flex;
  align-items: center;
  column-gap: 1rem;
  margin-bottom: 0.5rem;
}

.publisher-icon {
  font-size: 100px;
  line-height: 1;
}

.publisher-name-and-slogan {
  min-width: 0;
}

.publisher-name-and-slogan h1,
.publisher-name-and-slogan p {
  margin-bottom: 0;
}

.publisher-name {
  overflow-wrap: break-word;
}

.user-actions {
  flex: 0 0 300px;
  align-self: center;
  display: flex;
  flex-direction: column;
  gap: 8px;
  margin: 5px 0 10px;
}

@media (max-width: 991.98px) {
  .user-actions {
    flex-basis: 100%;
  }
}

.won-quarters {
  margin: -0.5rem 0 1rem;
  padding: 0;
  list-style: none;
}

.won-quarters li {
  margin-right: 5px;
}

.game-ineligible {
  float: right;
  color: white;
  font-style: italic;
  padding-left: 5px;
}

.master-game-popover {
  float: left;
}

.hidden-text {
  font-style: italic;
}

.royale-chart-container {
  height: 380px;
  background: #252525;
}
</style>
