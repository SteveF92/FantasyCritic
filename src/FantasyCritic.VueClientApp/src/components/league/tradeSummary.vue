<template>
  <collapseCard :default-visible="defaultVisible">
    <template #header>{{ header }}</template>
    <template #body>
      <div class="trade-sides">
        <div v-for="side in sides" :key="side.publisherID" class="trade-side">
          <h3>{{ side.publisherName }}</h3>
          <dl>
            <dt class="d-inline">Player:</dt>
            <dd class="d-inline ms-1">{{ side.displayName }}</dd>
          </dl>
          <h4>{{ receivesVerbiage }}</h4>
          <ul role="list" class="trade-items">
            <li v-for="game in side.receivedGames" :key="game.masterGameYear.masterGameID" class="trade-game">
              <masterGamePopover :master-game="game.masterGameYear" hide-image>
                <tradeGameCover :master-game="game.masterGameYear" :counter-pick="game.counterPick"></tradeGameCover>
              </masterGamePopover>
            </li>
            <li v-if="side.receivedBudget" class="component-row">${{ side.receivedBudget }} of budget</li>
          </ul>
        </div>
      </div>
      <div class="trade-status-list">
        <h3 class="action-log-heading">Action Log</h3>
        <ul class="action-log">
          <li>
            Trade proposed by '{{ trade.proposerPublisherName }}' on {{ formatDateTimeAt(trade.proposedTimestamp) }}.
            <dl class="trade-message">
              <dt>Message from {{ trade.proposerPublisherName }}:</dt>
              <dd class="component-row">{{ trade.message }}</dd>
            </dl>
          </li>
          <li v-if="trade.acceptedTimestamp">Trade accepted by '{{ trade.counterPartyPublisherName }}' on {{ formatDateTimeAt(trade.acceptedTimestamp) }}.</li>
          <li v-if="trade.status === 'RejectedByCounterParty'">Trade rejected by '{{ trade.counterPartyPublisherName }}' on {{ formatDateTimeAt(trade.completedTimestamp) }}.</li>
          <li v-if="trade.status === 'RejectedByManager'">Trade rejected by league manager on {{ formatDateTimeAt(trade.completedTimestamp) }}.</li>
          <li v-if="trade.status === 'Rescinded'">Trade rescinded by '{{ trade.proposerPublisherName }}' on {{ formatDateTimeAt(trade.completedTimestamp) }}.</li>
          <li v-if="trade.status === 'Executed'">Trade executed by league manager on {{ formatDateTimeAt(trade.completedTimestamp) }}.</li>
          <li v-if="trade.status === 'Expired'">Trade expired automatically on {{ formatDateTimeAt(trade.completedTimestamp) }}.</li>
        </ul>

        <div v-if="tradeIsActive && trade.error" class="alert alert-warning">
          <p>This trade is no longer valid due to the following error:</p>
          <p>
            {{ trade.error }}
          </p>

          <template v-if="requiredLeague.isManager">
            <p>The only option at this point is to reject the trade. Another trade can be proposed if the players wish.</p>
            <b-button variant="success" :disabled="submit.isBusy" @click="managerRejectTrade">Reject Trade</b-button>
          </template>
          <template v-if="isProposer">
            <p>The only option at this point is to rescind the trade. Another trade can be proposed if you wish.</p>
            <b-button variant="success" :disabled="submit.isBusy" @click="rescindTrade">Rescind Trade</b-button>
          </template>
          <template v-if="isCounterParty">
            <p>The only option at this point is to reject the trade. Another trade can be proposed if you wish.</p>
            <b-button variant="success" :disabled="submit.isBusy" @click="rejectTrade">Reject Trade</b-button>
          </template>
        </div>
        <div v-else>
          <div v-if="trade.status === 'Proposed' && !isCounterParty" class="alert alert-info">
            Trade is waiting for approval from '{{ trade.counterPartyPublisherName }}'.
            <div>Trade will expire on {{ formatDateTimeAt(trade.willExpireTimestamp) }}.</div>
            <b-button v-if="isProposer" variant="danger" :disabled="submit.isBusy" @click="rescindTrade">Rescind Trade</b-button>
          </div>
          <div v-if="trade.status === 'Accepted' && isProposer" class="alert alert-info">
            Trade has been accepted by '{{ trade.counterPartyPublisherName }}', but you can still rescind it.
            <div>Trade will expire on {{ formatDateTimeAt(trade.willExpireTimestamp) }}.</div>
            <b-button variant="danger" :disabled="submit.isBusy" @click="rescindTrade">Rescind Trade</b-button>
          </div>
          <div v-if="trade.status === 'Proposed' && isCounterParty" class="alert alert-info">
            This trade is waiting for your approval.
            <div>Trade will expire on {{ formatDateTimeAt(trade.willExpireTimestamp) }}.</div>
            <div class="button-row">
              <b-button variant="success" :disabled="submit.isBusy" @click="acceptTrade">Accept</b-button>
              <b-button variant="danger" :disabled="submit.isBusy" @click="rejectTrade">Reject</b-button>
            </div>
          </div>
          <div v-if="trade.status === 'Accepted' && isCounterParty" class="alert alert-info">
            You accepted this trade, but you are free to change your mind.
            <div>Trade will expire on {{ formatDateTimeAt(trade.willExpireTimestamp) }}.</div>
            <b-button variant="danger" :disabled="submit.isBusy" @click="rejectTrade">Reject Trade</b-button>
          </div>

          <div v-if="trade.status === 'Accepted'">
            <div v-if="requiredLeague.isManager" class="alert alert-info">League members can now vote on this trade.</div>
            <div v-else class="alert alert-info">League members can now vote on this trade, and the league manager can execute or reject it.</div>

            <div v-if="isInLeagueButNotInvolved">
              <p>
                When considering a trade, you should ask "is this trade reasonable?" A reasonable trade is beneficial to both parties. The following situations are cases where trades should not be
                approved:
              </p>
              <ul>
                <li>A player is already losing and has agreed to a bad trade to help the other player beat a third player not involved in the trade.</li>
                <li>A player is taking a bad trade this year with the understanding that they will be 'paid back' next year.</li>
                <li>You suspect that there is some other "shady deal" going on, such as real money being exchanged behind the scenes.</li>
              </ul>
              <p>
                However, you should
                <em>not</em>
                be considering whether or not this trade is good for
                <em>you.</em>
                If it's a fair trade for these two parties, you should vote to approve.
              </p>
            </div>

            <div v-if="canVote" class="alert alert-secondary">
              <h4>Vote</h4>
              <div class="mb-3">
                <input v-model="comment" type="text" class="form-control" aria-label="Comment" placeholder="Enter a comment (Optional)" />
              </div>
              <div class="button-row">
                <b-button variant="success" :disabled="submit.isBusy" @click="vote(true)">Vote Approve</b-button>
                <b-button variant="danger" :disabled="submit.isBusy" @click="vote(false)">Vote Reject</b-button>
              </div>
            </div>

            <div v-if="requiredLeague.isManager && !trade.error" class="alert alert-warning">
              <p>
                As league manager, you ultimately make the choice to execute or reject the trade. If you reject it, the full record of the trade goes to the league history page, but nothing else
                happens. If you execute the trade, the games and budget (if applicable) will change hands immediately, and again, the full record will be visible on the league history page.
              </p>
              <p>You should, however, weigh your league's votes when making your decision.</p>

              <div class="button-row">
                <b-button variant="success" :disabled="submit.isBusy" @click="executeTrade">Execute Trade</b-button>
                <b-button variant="danger" :disabled="submit.isBusy" @click="managerRejectTrade">Reject Trade</b-button>
              </div>
            </div>
          </div>

          <div v-if="trade.status === 'Accepted' && trade.votes.length === 0" class="alert alert-info">There are no votes yet.</div>

          <div v-if="trade.votes.length > 0">
            <h3>Votes</h3>
            <b-table-lite :items="trade.votes" :fields="voteFields" bordered responsive striped>
              <template #cell(approved)="data">
                {{ formatApprovedRejected(data.item.approved) }}
              </template>

              <template #cell(comment)="data">
                {{ data.item.comment }}
                <template v-if="data.item.userID === userInfo?.userID && !trade.completedTimestamp">
                  <b-button variant="danger" size="sm" :disabled="submit.isBusy" @click="deleteVote">Delete Vote</b-button>
                </template>
              </template>
            </b-table-lite>
          </div>
        </div>
      </div>

      <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true">{{ submit.errorInfo }}</b-alert>
    </template>
  </collapseCard>
</template>

<script lang="ts">
import { defineComponent, type PropType } from 'vue';
import { mapActions, mapState } from 'pinia';
import type { TableField } from 'bootstrap-vue-next';

import {
  leagueClient,
  leagueManagerClient,
  type BasicTradeRequest,
  type MasterGameYearWithCounterPickViewModel,
  type TradeViewModel,
  type TradeVoteRequest,
  type TradeVoteViewModel
} from '@/api/clients';
import { except, formatLongDateTime, startCase } from '@/globalFunctions';
import { useAuthStore } from '@/store/authStore';
import { useLeagueStore } from '@/store/leagueStore';
import { formatApprovedRejected, formatDateTimeAt } from '@/utilities/formatters';
import CollapseCard from '@/components/generic/collapseCard.vue';
import TradeGameCover from '@/components/league/tradeGameCover.vue';
import MasterGamePopover from '@/components/shared/masterGamePopover.vue';
import { useRequest } from '@/composables/useRequest';

interface TradeSide {
  publisherID: string;
  publisherName: string;
  displayName: string;
  receivedGames: MasterGameYearWithCounterPickViewModel[];
  receivedBudget: number;
}

export default defineComponent({
  setup() {
    const voteFields: TableField<TradeVoteViewModel>[] = [
      { key: 'displayName', label: 'Display Name', thClass: 'bg-primary' },
      { key: 'approved', label: 'Vote', thClass: 'bg-primary' },
      { key: 'comment', label: 'Comment', thClass: 'bg-primary' }
    ];

    return { voteFields, submit: useRequest() };
  },
  components: {
    MasterGamePopover,
    CollapseCard,
    TradeGameCover
  },
  props: {
    trade: { type: Object as PropType<TradeViewModel>, required: true },
    defaultVisible: { type: Boolean }
  },
  data() {
    return {
      comment: ''
    };
  },
  computed: {
    ...mapState(useAuthStore, ['userInfo']),
    ...mapState(useLeagueStore, ['requiredLeagueYear', 'userPublisher', 'requiredLeague']),
    sides(): TradeSide[] {
      return [
        {
          publisherID: this.trade.proposerPublisherID,
          publisherName: this.trade.proposerPublisherName,
          displayName: this.trade.proposerDisplayName,
          receivedGames: this.trade.counterPartySendGames,
          receivedBudget: this.trade.counterPartyBudgetSendAmount
        },
        {
          publisherID: this.trade.counterPartyPublisherID,
          publisherName: this.trade.counterPartyPublisherName,
          displayName: this.trade.counterPartyDisplayName,
          receivedGames: this.trade.proposerSendGames,
          receivedBudget: this.trade.proposerBudgetSendAmount
        }
      ];
    },
    receivesVerbiage(): string {
      if (this.tradeIsActive) {
        return 'Receives';
      }

      if (this.trade.status === 'Executed') {
        return 'Received';
      }

      return 'Would have Received';
    },
    isProposer(): boolean {
      return this.trade.proposerPublisherID === this.userPublisher?.publisherID;
    },
    isCounterParty(): boolean {
      return this.trade.counterPartyPublisherID === this.userPublisher?.publisherID;
    },
    tradeIsActive(): boolean {
      return this.trade.status === 'Proposed' || this.trade.status === 'Accepted';
    },
    isInLeagueButNotInvolved(): boolean {
      const involvedParties = [this.trade.proposerUserID, this.trade.counterPartyUserID];
      const allUserIDsInLeague = this.requiredLeagueYear.players.filter((x) => !!x.user).map((x) => x.user?.userID);
      const nonInvolvedParties = except(allUserIDsInLeague, involvedParties);
      return nonInvolvedParties.includes(this.userInfo?.userID);
    },
    canVote(): boolean {
      if (!this.userInfo) {
        return false;
      }

      const votedUserIDs = this.trade.votes.map((x) => x.userID);
      const alreadyVoted = votedUserIDs.includes(this.userInfo.userID);
      return this.isInLeagueButNotInvolved && !alreadyVoted;
    },
    header(): string {
      let finalHeader = `Trade between ${this.trade.proposerPublisherName} and ${this.trade.counterPartyPublisherName}`;
      if (this.trade.status === 'Proposed' || this.trade.status === 'Accepted') {
        const proposedDate = this.formatLongDateTime(this.trade.proposedTimestamp);
        finalHeader += ` (Proposed on ${proposedDate})`;
      } else {
        if (!this.trade.completedTimestamp) {
          throw new Error("Trade should have a completedTimestamp, but it doesn't");
        }
        const completedDate = this.formatLongDateTime(this.trade.completedTimestamp);
        finalHeader += ` (${startCase(this.trade.status)} on ${completedDate})`;
      }

      return finalHeader;
    }
  },
  methods: {
    formatLongDateTime,
    ...mapActions(useLeagueStore, ['notifyAction']),
    formatApprovedRejected,
    formatDateTimeAt,
    async acceptTrade(): Promise<void> {
      await this.sendGenericTradeRequest((request) => leagueClient.acceptTrade(request), 'You accepted a trade.');
    },
    async rejectTrade(): Promise<void> {
      await this.sendGenericTradeRequest((request) => leagueClient.rejectTrade(request), 'You rejected a trade.');
    },
    async rescindTrade(): Promise<void> {
      await this.sendGenericTradeRequest((request) => leagueClient.rescindTrade(request), 'You rescinded a trade.');
    },
    async executeTrade(): Promise<void> {
      await this.sendGenericTradeRequest((request) => leagueManagerClient.executeTrade(request), 'Trade has been executed.');
    },
    async managerRejectTrade(): Promise<void> {
      await this.sendGenericTradeRequest((request) => leagueManagerClient.rejectTrade(request), 'Trade has been rejected.');
    },
    async sendGenericTradeRequest(action: (request: BasicTradeRequest) => Promise<void>, message: string): Promise<void> {
      const model = {
        tradeID: this.trade.tradeID,
        leagueID: this.requiredLeagueYear.leagueID,
        year: this.requiredLeagueYear.year
      };

      const result = await this.submit.makeRequest(() => action(model), 'Something went wrong with your request.');
      if (result.ok) {
        this.notifyAction(message);
      }
    },
    async vote(approved: boolean): Promise<void> {
      const model: TradeVoteRequest = {
        tradeID: this.trade.tradeID,
        leagueID: this.requiredLeagueYear.leagueID,
        year: this.requiredLeagueYear.year,
        approved,
        comment: this.comment
      };

      const result = await this.submit.makeRequest(() => leagueClient.voteOnTrade(model), 'Failed to vote on trade.');
      if (result.ok) {
        this.notifyAction('Voted on trade.');
        this.comment = '';
      }
    },
    async deleteVote(): Promise<void> {
      const model: BasicTradeRequest = {
        tradeID: this.trade.tradeID,
        leagueID: this.requiredLeagueYear.leagueID,
        year: this.requiredLeagueYear.year
      };

      const result = await this.submit.makeRequest(() => leagueClient.deleteTradeVote(model), 'Failed to delete vote on trade.');
      if (result.ok) {
        this.notifyAction('Deleted vote on trade.');
      }
    }
  }
});
</script>

<style scoped>
.component-row {
  width: 100%;
  background-color: #555555;
  margin-bottom: 5px;
  padding: 5px;
  border-radius: 10px;
}

/* Each side's parts are in rows the two share, so they line up when a name wraps on one side only. */
.trade-sides {
  display: grid;
  grid-template-columns: 1fr 1fr;
  column-gap: 1rem;
  margin-bottom: 1rem;
}

.trade-side {
  display: grid;
  grid-template-rows: subgrid;
  grid-row: span 4;
  min-width: 0;
  overflow-wrap: anywhere;
  text-align: center;
}

.trade-items {
  display: flex;
  flex-wrap: wrap;
  justify-content: center;
  align-content: flex-start;
  gap: 0.75rem;
  margin: 0;
  padding: 0;
  list-style: none;
}

.trade-game {
  width: 7rem;
}

.trade-game :deep(.link-button) {
  width: 100%;
}

.action-log {
  list-style: disc inside;
  margin-bottom: 0;
  padding-left: 0;
}

.action-log li,
.trade-status-list div {
  margin-bottom: 10px;
}

.trade-message {
  margin-top: 10px;
  margin-bottom: 0;
}

.trade-message dd {
  margin-top: 0.5rem;
}

h3 {
  font-size: calc(1.275rem + 0.3vw);
}

@media (min-width: 1200px) {
  h3 {
    font-size: 1.5rem;
  }
}

h4 {
  font-size: 1.25rem;
}

.action-log-heading {
  font-size: 1.25rem;
}
</style>
