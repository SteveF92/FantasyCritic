<template>
  <div v-if="forbidden" class="alert alert-danger">You do not have permission to view this league.</div>
  <b-alert v-if="hasError" variant="danger" :model-value="true">
    Something went wrong with this league. Contact us on Discord or via email for support. Please include the league ID in your message (Linking the URL will do).
  </b-alert>
  <div v-if="league && leagueYear" class="league-page">
    <sidebarLayout collapsed-storage-key="leagueActionsCollapsed">
      <template #sidebar>
        <leagueSidebar :royale="royale"></leagueSidebar>
      </template>
      <template #bar>
        <leagueBottomBar></leagueBottomBar>
      </template>
      <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true">{{ submit.errorInfo }}</b-alert>
      <header class="page-header">
        <div>
          <div class="title-with-button">
            <h1>
              {{ leagueYear.settings.leagueYearName || league.leagueName }}
              <font-awesome-layers v-if="oneShotMode" v-b-popover.hover.focus.right="oneShotText">
                <font-awesome-icon icon="square" class="text-primary" />
                <font-awesome-icon icon="1" size="xs" :style="{ color: 'white' }" />
              </font-awesome-layers>
            </h1>
            <button v-b-popover.hover.focus="'Copy League ID to Clipboard'" type="button" class="font-awesome-button" @click="copyLeagueID">
              <font-awesome-icon :icon="['far', 'copy']" size="xs" />
              <span class="visually-hidden">Copy League ID to Clipboard</span>
            </button>
          </div>
          <p v-if="leagueYear.settings.leagueYearName" class="league-year-name">{{ league.leagueName }}</p>
        </div>

        <div class="selector-area">
          <div v-if="!league.userIsInLeague && isAuth">
            <b-button v-if="!league.userIsFollowingLeague" variant="primary" :disabled="submit.isBusy" @click="followLeague">Follow</b-button>
            <b-button v-else variant="secondary" :disabled="submit.isBusy" @click="unfollowLeague">Unfollow</b-button>
          </div>
          <label for="leagueYearSelector" class="visually-hidden">Year</label>
          <b-form-select id="leagueYearSelector" v-model="selectedYear" :options="league.years" class="year-selector" @update:model-value="changeLeagueYear" />
        </div>

        <dl v-if="league.conferenceID" class="label-value-list conference-line">
          <div>
            <dt>Part of Conference:</dt>
            <dd>
              <router-link :to="{ name: 'conference', params: { conferenceid: league.conferenceID, year: year } }">{{ league.conferenceName }}</router-link>
            </dd>
          </div>
        </dl>
      </header>

      <dl class="label-value-list league-details">
        <div class="manager-line">
          <dt>League Manager:</dt>
          <dd>{{ league.leagueManager.displayName }}</dd>
        </div>
        <div class="followers-line">
          <dt>Followers:</dt>
          <dd>{{ league.numberOfFollowers }}</dd>
        </div>
      </dl>

      <div v-if="mostRecentManagerMessage" class="alert alert-info alert-dismissible">
        <p class="manager-message-title">Manager's Message ({{ formatDateTime(mostRecentManagerMessage.timestamp) }})</p>
        <div class="preserve-whitespace">{{ mostRecentManagerMessage.messageText }}</div>
        <button type="button" class="btn-close" aria-label="Close" :disabled="submit.isBusy" @click="dismissRecentManagerMessage"></button>
      </div>

      <div v-if="!league.publicLeague && !(league.userIsInLeague || league.outstandingInvite || inviteCode)" class="alert alert-warning">You are viewing a private league.</div>

      <draftCompleteModal ref="draftCompleteModalRef"></draftCompleteModal>
      <startDraftModal @draftStarted="refreshLeagueYear"></startDraftModal>

      <div v-if="inviteCode && !league.userIsInLeague && !playStarted" class="alert alert-secondary">
        You have been invited to join this league.
        <b-button v-if="isAuth" variant="primary" class="ms-2" :disabled="submit.isBusy" @click="joinWithInviteLink()">Join League</b-button>
        <span v-else class="button-row d-inline-flex ms-2">
          <b-button variant="info" href="/Account/Login">
            <span>Log In</span>
            <font-awesome-icon class="topnav-button-icon" icon="sign-in-alt" />
          </b-button>
          <b-button variant="primary" href="/Account/Register">
            <span>Sign Up</span>
            <font-awesome-icon class="topnav-button-icon" icon="user-plus" />
          </b-button>
        </span>
      </div>

      <div v-if="league.outstandingInvite" class="alert alert-info">
        You have been invited to join this league. Do you wish to join?
        <div class="button-row">
          <b-button variant="primary" :disabled="submit.isBusy" @click="acceptInvite">Join</b-button>
          <b-button variant="secondary" :disabled="submit.isBusy" @click="declineInvite">Decline</b-button>
        </div>
      </div>

      <b-alert v-if="leagueYear.userIsActive && hasProposedTrade" :model-value="true">
        Someone has proposed a trade with you.
        <b-button v-b-modal="'active-trades-modal'" variant="success" class="ms-2">View Trades</b-button>
      </b-alert>
      <b-alert v-if="(leagueYear.userIsActive || isManager) && hasActiveTrade" :model-value="true">
        There are active trades under consideration.
        <b-button v-b-modal="'active-trades-modal'" variant="success" class="ms-2">View Trades</b-button>
      </b-alert>
      <specialAuctionInfo
        v-for="activeSpecialAuction in leagueYear.activeSpecialAuctions"
        :key="activeSpecialAuction.masterGameYear.masterGameID"
        :special-auction="activeSpecialAuction"></specialAuctionInfo>
      <template v-if="playStarted && leagueYear.supportedYear.finished">
        <div v-if="leagueYear.underReview" class="alert alert-danger">This league has been set to "under review", which allows the league manager to make changes after the year is over.</div>

        <div v-if="topPublisher" class="alert alert-success">
          This year is finished! The winner is
          <strong>{{ topPublisher.publisherName }}</strong
          >!
        </div>
      </template>
      <div v-if="!leagueYear.userIsActive && league.userIsInLeague && !isManager" class="alert alert-warning">You are set to inactive for this year.</div>

      <draftReadinessBanner></draftReadinessBanner>

      <div v-if="leagueYear.userIsActive && !userPublisher" class="alert alert-info">
        <p>You need to create your publisher for this year.</p>
        <b-button v-b-modal="'create-publisher'" variant="primary">Create Publisher</b-button>
      </div>

      <div v-if="leagueYear.userIsActive && !userPublisher && isManager" class="alert alert-info">
        Alternatively, if you want to manage this league without playing in it, you will need to set yourself as "inactive" by going to "Manager Active Players" in the Manage League menu.
      </div>

      <div v-if="isManager && !playStarted && !leagueYear.userIsActive" class="alert alert-info">You are currently set to manage this league without playing in it.</div>

      <draftStatusHeader></draftStatusHeader>

      <leagueYearStandings></leagueYearStandings>
      <div v-if="postDraftPlayable">
        <gameNews v-if="gameNews" class="mb-4" :game-news="gameNews" mode="league" />
        <template v-if="biddingAllowed">
          <bidCountdowns v-if="showPublicRevealCountdown" mode="NextPublic" @publicBidRevealTimeElapsed="refreshLeagueYear"></bidCountdowns>
          <bidCountdowns v-else mode="NextBid"></bidCountdowns>
          <section v-if="leagueYear.publicBiddingGames">
            <h2>This week's bids</h2>
            <activeBids />
          </section>
        </template>
      </div>
      <leagueGameSummary class="mt-4"></leagueGameSummary>
    </sidebarLayout>
    <leagueActionModals></leagueActionModals>
  </div>
  <audio id="draft-notification-sound" src="/sounds/draft-notification.mp3"></audio>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapActions, mapState } from 'pinia';
import type { RouteLocationNormalized } from 'vue-router';
import * as signalR from '@microsoft/signalr';

import { leagueClient, royaleGroupClient } from '@/api/clients';
import type {
  AcceptInviteRequest,
  CreateLeagueTiedRoyaleGroupRequest,
  DeleteInviteRequest,
  DismissManagerMessageRequest,
  FollowLeagueRequest,
  JoinWithInviteLinkRequest,
  ManagerMessageViewModel,
  RoyaleGroupStatusViewModel
} from '@/api/clients';
import { useAuthStore } from '@/store/authStore';
import { useInterLeagueStore } from '@/store/interLeagueStore';
import { LeaguePageParams, useLeagueStore } from '@/store/leagueStore';
import { formatDateTime } from '@/utilities/formatters';
import type { LeagueRoyale } from '@/utilities/leagueSidebarActions';
import { makeToast } from '@/utilities/toast';
import SidebarLayout from '@/components/generic/sidebarLayout.vue';
import ActiveBids from '@/components/league/activeBids.vue';
import BidCountdowns from '@/components/league/bidCountdowns.vue';
import DraftReadinessBanner from '@/components/league/draftReadinessBanner.vue';
import DraftStatusHeader from '@/components/league/draftStatusHeader.vue';
import LeagueActionModals from '@/components/league/leagueActionModals.vue';
import LeagueBottomBar from '@/components/league/leagueBottomBar.vue';
import LeagueGameSummary from '@/components/league/leagueGameSummary.vue';
import LeagueSidebar from '@/components/league/leagueSidebar.vue';
import LeagueYearStandings from '@/components/league/leagueYearStandings.vue';
import DraftCompleteModal from '@/components/league/modals/draftCompleteModal.vue';
import StartDraftModal from '@/components/league/modals/startDraftModal.vue';
import SpecialAuctionInfo from '@/components/league/specialAuctionInfo.vue';
import GameNews from '@/components/shared/gameNews.vue';
import { useRequest } from '@/composables/useRequest';
import { parseNumberParam } from '@/router';

definePage({
  name: 'league',
  path: '/league/:leagueid/:year',
  meta: {
    title: 'League',
    isPublic: true,
    delayScroll: true,
    fullWidth: true
  },
  props: (route: RouteLocationNormalized<'league'>) => {
    const parsedYear = parseNumberParam(route.params.year);

    return {
      leagueid: route.params.leagueid,
      year: parsedYear
    };
  }
});

interface LeagueData {
  selectedYear: number | null;
  royaleGroupData: RoyaleGroupStatusViewModel | null;
  // The message a visitor has closed. A player's is kept on the server.
  closedMessageID: string | null;
}

function hubRetryDelay(previousRetryCount: number): number {
  return previousRetryCount === 0 ? 0 : previousRetryCount === 1 ? 2000 : 10000;
}

export default defineComponent({
  setup() {
    const oneShotText = "This is a 'one shot' league, meaning there are no bids or drops. The draft is final.";
    // Not reactive: the page only swaps it, and Vue mustn't proxy the connection.
    const hub: { connection: signalR.HubConnection | null; pageLeft: boolean } = { connection: null, pageLeft: false };
    return { oneShotText, hub, submit: useRequest() };
  },
  components: {
    LeagueGameSummary,
    LeagueYearStandings,
    StartDraftModal,
    DraftCompleteModal,
    LeagueBottomBar,
    LeagueSidebar,
    LeagueActionModals,
    SidebarLayout,
    GameNews,
    ActiveBids,
    BidCountdowns,
    SpecialAuctionInfo,
    DraftReadinessBanner,
    DraftStatusHeader
  },
  props: {
    leagueid: { type: String, required: true },
    year: { type: Number, required: true }
  },
  data(): LeagueData {
    return {
      selectedYear: null,
      royaleGroupData: null,
      closedMessageID: null
    };
  },
  computed: {
    ...mapState(useAuthStore, ['isAuth']),
    ...mapState(useInterLeagueStore, ['activeRoyaleQuarter']),
    ...mapState(useLeagueStore, [
      'hasError',
      'forbidden',
      'inviteCode',
      'leagueYear',
      'requiredLeagueYear',
      'requiredLeague',
      'userPublisher',
      'isManager',
      'league',
      'pendingDraft',
      'hasPendingOrActiveDraft',
      'yearIsFinished',
      'userIsNextInDraft',
      'topPublisher',
      'gameNews',
      'oneShotMode',
      'playStarted',
      'biddingAllowed',
      'postDraftPlayable'
    ]),
    mostRecentManagerMessage(): ManagerMessageViewModel | null {
      if (!this.leagueYear || !this.leagueYear.managerMessages || this.leagueYear.managerMessages.length === 0) {
        return null;
      }

      let mostRecentMessage = this.leagueYear.managerMessages[this.leagueYear.managerMessages.length - 1];
      if (mostRecentMessage.isDismissed || mostRecentMessage.messageID === this.closedMessageID) {
        return null;
      }

      return mostRecentMessage;
    },
    showPublicRevealCountdown(): boolean {
      const publicBiddingSystems = ['SemiPublicBidding', 'SemiPublicBiddingSecretCounterPicks', 'SemiPublicBiddingSemiPublicCounterPicks'];
      if (!this.leagueYear || !publicBiddingSystems.includes(this.leagueYear.settings.pickupSystem)) {
        return false;
      }

      const interLeagueStore = useInterLeagueStore();
      const revealIsNext = interLeagueStore.bidTimes.nextPublicBiddingTime < interLeagueStore.bidTimes.nextBidLockTime;
      return revealIsNext;
    },
    hasActiveTrade(): boolean {
      if (this.requiredLeagueYear.userIsActive) {
        return this.requiredLeagueYear.activeTrades.some((x) => x.counterPartyPublisherID !== this.userPublisher?.publisherID);
      } else if (this.isManager) {
        return this.requiredLeagueYear.activeTrades.length > 0;
      }
      return false;
    },
    hasProposedTrade(): boolean {
      if (this.requiredLeagueYear.userIsActive) {
        return this.requiredLeagueYear.activeTrades.some((x) => x.counterPartyPublisherID === this.userPublisher?.publisherID);
      } else if (this.isManager) {
        return this.requiredLeagueYear.activeTrades.length > 0;
      }
      return false;
    },
    mustSetDraftOrder(): boolean {
      return (this.pendingDraft?.readyToSetDraftOrder ?? false) && (this.pendingDraft?.startDraftErrors ?? []).includes('You must set the draft order.');
    },
    royale(): LeagueRoyale {
      const group = this.royaleGroupData?.royaleGroup;
      if (group && this.activeRoyaleQuarter) {
        return { link: { name: 'royaleGroupQuarter', params: { groupid: group.groupID, year: this.activeRoyaleQuarter.year, quarter: this.activeRoyaleQuarter.quarter } } };
      }
      if (group) {
        return { link: { name: 'royaleGroup', params: { groupid: group.groupID } } };
      }
      if (this.royaleGroupData && !this.royaleGroupData.hasRoyaleGroup && this.isManager) {
        return { enable: () => this.enableRoyale(), busy: this.submit.isBusy };
      }
      return null;
    }
  },
  watch: {
    async $route(to, from) {
      if (to.path !== from.path) {
        await this.initializePage();
      }
    },
    userIsNextInDraft(val, oldVal) {
      if (val && val !== oldVal) {
        // play() rejects when the browser blocks autoplay; the sound is only a nicety.
        (document.getElementById('draft-notification-sound') as HTMLAudioElement | null)?.play().catch(() => {});
      }
    }
  },
  async created() {
    await this.initializePage();
  },
  async beforeUnmount() {
    this.hub.pageLeft = true;
    await this.stopHubConnection();
  },
  methods: {
    formatDateTime,
    ...mapActions(useLeagueStore, ['refreshLeagueYear']),
    async initializePage(): Promise<void> {
      this.selectedYear = this.year;
      this.submit.reset();
      let inviteCode = undefined;
      if (typeof this.$route.query.inviteCode === 'string') {
        inviteCode = this.$route.query.inviteCode;
      }
      const leaguePageParams: LeaguePageParams = { leagueID: this.leagueid, year: this.year, inviteCode };
      const leagueStore = useLeagueStore();
      await leagueStore.initializeLeaguePage(leaguePageParams);
      this.fetchRoyaleGroupForLeague();
      await this.startHubConnection();
    },
    changeLeagueYear(newVal: number | number[] | null): void {
      if (typeof newVal !== 'number') {
        throw new Error('Invalid year chosen.');
      }
      this.$router.push({ name: 'league', params: { leagueid: this.leagueid, year: newVal } });
    },
    async acceptInvite(): Promise<void> {
      const request: AcceptInviteRequest = {
        leagueID: this.requiredLeagueYear.leagueID
      };
      const result = await this.submit.makeRequest(() => leagueClient.acceptInvite(request), 'Failed to accept invite.');
      if (result.ok) {
        await this.refreshLeagueYear();
      }
    },
    async declineInvite(): Promise<void> {
      const invite = this.requiredLeague.outstandingInvite;
      if (!invite) {
        return;
      }
      const request: DeleteInviteRequest = {
        leagueID: invite.leagueID,
        inviteID: invite.inviteID
      };
      const result = await this.submit.makeRequest(() => leagueClient.declineInvite(request), 'Failed to decline invite.');
      if (result.ok) {
        this.$router.push({ name: 'home' });
      }
    },
    async joinWithInviteLink(): Promise<void> {
      if (!this.inviteCode) {
        return;
      }
      const request: JoinWithInviteLinkRequest = {
        leagueID: this.requiredLeagueYear.leagueID,
        inviteCode: this.inviteCode
      };
      const result = await this.submit.makeRequest(() => leagueClient.joinWithInviteLink(request), 'Failed to join league.');
      if (result.ok) {
        await this.refreshLeagueYear();
      }
    },
    async followLeague(): Promise<void> {
      const model: FollowLeagueRequest = {
        leagueID: this.requiredLeagueYear.leagueID
      };
      const result = await this.submit.makeRequest(() => leagueClient.followLeague(model), 'Failed to follow league.');
      if (result.ok) {
        await this.refreshLeagueYear();
      }
    },
    async unfollowLeague(): Promise<void> {
      const model: FollowLeagueRequest = {
        leagueID: this.requiredLeagueYear.leagueID
      };
      const result = await this.submit.makeRequest(() => leagueClient.unfollowLeague(model), 'Failed to unfollow league.');
      if (result.ok) {
        await this.refreshLeagueYear();
      }
    },
    async dismissRecentManagerMessage(): Promise<void> {
      if (!this.mostRecentManagerMessage) {
        return;
      }

      if (!this.isAuth) {
        this.closedMessageID = this.mostRecentManagerMessage.messageID;
        return;
      }

      const model: DismissManagerMessageRequest = {
        messageID: this.mostRecentManagerMessage.messageID
      };

      const result = await this.submit.makeRequest(() => leagueClient.dismissManagerMessage(model), 'Failed to dismiss manager message.');
      if (result.ok) {
        await this.refreshLeagueYear();
      }
    },
    async startHubConnection(): Promise<void> {
      await this.stopHubConnection();
      // Before a draft too, so that everyone waiting on the page sees it start.
      if (this.hub.pageLeft || !this.leagueYear || !this.hasPendingOrActiveDraft || this.yearIsFinished) {
        return;
      }

      console.log('Connecting SignalR');
      // Keeps trying for as long as the page is open. The default gives up after 42 seconds, and the page would stop updating.
      const reconnectPolicy: signalR.IRetryPolicy = {
        nextRetryDelayInMilliseconds: ({ previousRetryCount }) => hubRetryDelay(previousRetryCount)
      };
      const connection = new signalR.HubConnectionBuilder().withUrl('/updatehub').withAutomaticReconnect(reconnectPolicy).configureLogging(signalR.LogLevel.Error).build();
      this.hub.connection = connection;

      connection.on('RefreshLeagueYear', async () => {
        await this.refreshLeagueYear();
      });

      connection.on('DraftFinished', () => {
        (this.$refs.draftCompleteModalRef as InstanceType<typeof DraftCompleteModal> | undefined)?.show();
      });

      connection.onreconnecting(() => {
        console.log('Reconnecting SignalR');
      });

      // A reconnect gets a new connection ID, which the server's group for the league doesn't know. Once it does, the
      // refresh gets whatever was drafted in the meantime.
      connection.onreconnected(async () => {
        await this.connectAndSubscribe(connection);
        if (this.hub.connection === connection && this.leagueYear) {
          await this.refreshLeagueYear();
        }
      });

      // The server closed it and said not to reconnect. A connection the page stopped, or replaced, stays closed.
      connection.onclose(async () => {
        if (this.hub.connection === connection) {
          await this.startHubConnection();
        }
      });

      const failedAttempts = await this.connectAndSubscribe(connection);
      // The page may have missed something while it wasn't connected.
      if (failedAttempts > 0 && this.hub.connection === connection && this.leagueYear) {
        await this.refreshLeagueYear();
      }
    },
    // Keeps trying until it works, or the page stops or replaces the connection: SignalR only retries one that was connected and then
    // lost. Returns how many attempts failed.
    async connectAndSubscribe(connection: signalR.HubConnection): Promise<number> {
      let failedAttempts = 0;
      while (this.hub.connection === connection) {
        try {
          if (connection.state === signalR.HubConnectionState.Disconnected) {
            await connection.start();
          }
          if (this.hub.connection === connection) {
            await connection.invoke('Subscribe', this.leagueid, this.year);
          } else {
            await connection.stop();
          }
          break;
        } catch (err) {
          if (this.hub.connection !== connection) {
            break;
          }
          console.error(String(err));
          await new Promise((resolve) => setTimeout(resolve, hubRetryDelay(++failedAttempts)));
        }
      }
      return failedAttempts;
    },
    async stopHubConnection(): Promise<void> {
      const connection = this.hub.connection;
      this.hub.connection = null;
      // SignalR logs an error when it's stopped while connecting, so connectAndSubscribe stops that one once it has connected.
      if (connection?.state !== signalR.HubConnectionState.Connecting) {
        await connection?.stop();
      }
    },
    async copyLeagueID(): Promise<void> {
      await navigator.clipboard.writeText(this.leagueid);
      makeToast('League ID copied to clipboard.');
    },
    async fetchRoyaleGroupForLeague(): Promise<void> {
      try {
        this.royaleGroupData = await royaleGroupClient.getRoyaleGroupForLeague(this.leagueid);
      } catch {
        this.royaleGroupData = null;
      }
    },
    async enableRoyale(): Promise<void> {
      const request: CreateLeagueTiedRoyaleGroupRequest = {
        groupName: this.requiredLeague.leagueName + ' Royale',
        leagueID: this.leagueid
      };
      const result = await this.submit.makeRequest(() => royaleGroupClient.createLeagueTiedRoyaleGroup(request), 'Failed to enable Royale for this league.');
      if (result.ok) {
        this.$router.push({ name: 'royaleGroup', params: { groupid: result.value.groupID } });
      }
    }
  }
});
</script>

<style scoped>
/* Fills main down to the footer, and the sidebar layout with it. */
.league-page {
  display: flex;
  flex-direction: column;
  flex-grow: 1;
}

.conference-line,
.league-details {
  margin-bottom: 0;
}

/* A row of its own under the title and the year. */
.conference-line {
  width: 100%;
}

.conference-line dt {
  font-weight: normal;
}

.followers-line dt {
  margin-bottom: 0.5rem;
}

.selector-area {
  display: flex;
  gap: 0.5rem;
}

.year-selector {
  width: 100px;
}

/* An h4's look, as it had. */
.league-year-name {
  margin-top: 3px;
  margin-bottom: 0;
  font-size: calc(1.275rem + 0.3vw);
  font-weight: bold;
  line-height: 1.2;
}

@media (min-width: 1200px) {
  .league-year-name {
    font-size: 1.5rem;
  }
}
</style>
