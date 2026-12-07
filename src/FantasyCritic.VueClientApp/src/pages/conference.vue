<template>
  <b-alert v-if="hasError" variant="danger" :model-value="true">
    Something went wrong with this conference. Contact us on Discord or via email for support. Please include the conference ID in your message (Linking the URL will do).
  </b-alert>

  <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true">{{ submit.errorInfo }}</b-alert>
  <div v-if="conferenceYear">
    <div v-if="isConferenceManager && !isPlusUser" class="alert alert-danger">
      Your Fantasy Critic Plus membership has expired. In order to continue acting as conference manager, you must resubscribe to Fantasy Critic Plus. The only conference action you can take while not
      a Fantasy Critic Plus member is to pass the conference manager role to another player in your conference.
    </div>
    <header class="page-header">
      <div class="title-with-button">
        <h1>{{ requiredConference.conferenceName }}</h1>
        {{ ' ' }}
        <button v-b-popover.hover.focus="'Copy Conference ID to Clipboard'" type="button" class="font-awesome-button" @click="copyConferenceID">
          <font-awesome-icon :icon="['far', 'copy']" size="xs" />
          <span class="visually-hidden">Copy Conference ID to Clipboard</span>
        </button>
      </div>

      <div>
        <label for="conferenceYearSelector" class="visually-hidden">Year</label>
        <b-form-select id="conferenceYearSelector" v-model="selectedYear" :options="requiredConference.years" class="year-selector" @update:model-value="changeConferenceYear" />
      </div>

      <div v-if="conferenceYear.managerMessages.length > 0 || royaleGroupLink || canEnableRoyale" class="conference-extra-links">
        <router-link v-if="conferenceYear.managerMessages.length > 0" :to="{ name: 'conferenceHistory', params: { conferenceid: requiredConference.conferenceID, year: conferenceYear.year } }">
          Conference History
        </router-link>
        <router-link v-if="royaleGroupLink" :to="royaleGroupLink">View Royale Group</router-link>
        <button v-else-if="canEnableRoyale" type="button" class="link-button" :disabled="submit.isBusy" @click="enableRoyale">Enable Royale</button>
      </div>
    </header>

    <div v-if="conferenceInviteCode && !requiredConference.userIsInConference" class="alert alert-secondary">
      You have been invited to join this conference.
      <b-button v-if="isAuth" variant="primary" class="ms-2" :disabled="submit.isBusy" @click="joinWithInviteLink()">Join Conference</b-button>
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

    <div v-if="requiredConference.userIsInConference && !conferenceYear.userIsInAtLeastOneLeague" class="alert alert-warning">
      You have joined the conference, but your conference manager has not yet assigned you to any of the leagues in the conference.
    </div>

    <template v-if="isConferenceManager && numberOfLeaguesFinishedDrafting === 0">
      <div class="alert alert-info">
        <p>Now that your conference is created, here are the next steps:</p>
        <ol>
          <li>Invite more players to your conference.</li>
          <li>Create additional leagues based off of the primary league. You will need to choose a league manager for each league.</li>
          <li>Assign all players to leagues.</li>
          <li>Once a given league has all of the players that you want, you can "lock" the league, which allows those players to start their draft.</li>
        </ol>
        <p>All of these actions can be accessed in the "Manager Actions" dropdown below.</p>
        <p>
          Alternatively, you can also invite players using the standard league-level invite links. That will allow players to join that specific league inside the conference. You will still need to
          "lock" the league via the "Assign Players to League" Conference Manager action in order to enable drafting for that league.
        </p>
      </div>

      <div class="alert alert-info">
        <template v-if="numberOfPlayersInConferenceNotInAnyLeague > 1">
          Your conference currently contains {{ numberOfPlayersActiveForYear }} active players, {{ numberOfPlayersInConferenceNotInAnyLeague }} of which have not been assigned to a league.
        </template>
        <template v-if="numberOfPlayersInConferenceNotInAnyLeague === 1">
          Your conference currently contains {{ numberOfPlayersActiveForYear }} active players, {{ numberOfPlayersInConferenceNotInAnyLeague }} of which has not been assigned to a league.
        </template>
        <template v-if="numberOfPlayersInConferenceNotInAnyLeague === 0">
          Your conference currently contains {{ numberOfPlayersActiveForYear }} active players, all of which have been assigned to a league.
        </template>
      </div>
    </template>

    <div v-if="numberOfLeaguesFinishedDrafting > 0 && numberOfLeaguesFinishedDrafting !== conferenceYear.leagueYears.length" class="alert alert-success">
      There are currently {{ numberOfLeaguesStartedDrafting }} leagues drafting, and {{ numberOfLeaguesNotStartedDrafting }} that still need to start their drafts.
    </div>

    <div class="conference-manager-section">
      <dl class="label-value-list mb-0">
        <div class="manager-line">
          <dt>Conference Manager:</dt>
          <dd>{{ requiredConference.conferenceManager.displayName }}</dd>
        </div>
      </dl>

      <ConferenceManagerActions v-if="isConferenceManager" class="mb-2"></ConferenceManagerActions>
    </div>

    <div v-if="mostRecentManagerMessage" class="alert alert-info alert-dismissible">
      <p class="manager-message-title">Manager's Message ({{ formatDateTime(mostRecentManagerMessage.timestamp) }})</p>
      <div class="preserve-whitespace">{{ mostRecentManagerMessage.messageText }}</div>
      <button type="button" class="btn-close" aria-label="Close" :disabled="submit.isBusy" @click="dismissRecentManagerMessage"></button>
    </div>

    <b-table :items="sortedLeagueYears" :fields="leagueYearFields" bordered small responsive striped>
      <template #cell(leagueName)="data">
        <router-link :to="{ name: 'league', params: { leagueid: data.item.leagueID, year: year } }">
          {{ data.item.leagueName }}
        </router-link>
        {{ ' ' }}
        <font-awesome-icon v-if="data.item.isPrimaryLeague" icon="chess-king" v-b-popover.hover="'This is the primary league, from which all other leagues share settings.'" />
        <font-awesome-icon v-if="data.item.userIsInLeague" icon="user" v-b-popover.hover="'You are in this league.'" />
        <font-awesome-icon
          v-if="data.item.activeDraftNumber !== null && data.item.activeDraftNumber !== undefined"
          icon="list-ol"
          v-b-popover.hover="data.item.activeDraftNumber > 1 ? `This league is currently drafting (Draft ${data.item.activeDraftNumber}).` : 'This league is currently drafting.'" />
      </template>
      <template #cell(leagueManager)="data">{{ data.item.leagueManager.displayName }}</template>
    </b-table>

    <ConferenceYearStandings></ConferenceYearStandings>

    <!-- Not only for the manager, or using it, which makes someone else the manager, would cut it off as it closes. -->
    <PromoteNewConferenceManager></PromoteNewConferenceManager>
  </div>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapActions, mapState } from 'pinia';
import type { RouteLocationNormalized, RouteLocationRaw } from 'vue-router';
import type { TableField } from 'bootstrap-vue-next';

import { conferenceClient, royaleGroupClient } from '@/api/clients';
import type {
  ConferenceLeagueYearViewModel,
  CreateConferenceTiedRoyaleGroupRequest,
  DismissConferenceManagerMessageRequest,
  JoinConferenceWithInviteLinkRequest,
  ManagerMessageViewModel,
  RoyaleGroupStatusViewModel
} from '@/api/clients';
import { useAuthStore } from '@/store/authStore';
import { useConferenceStore, type ConferencePageParams } from '@/store/conferenceStore';
import { useInterLeagueStore } from '@/store/interLeagueStore';
import { formatDateTime } from '@/utilities/formatters';
import { makeToast } from '@/utilities/toast';
import ConferenceManagerActions from '@/components/conference/conferenceManagerActions.vue';
import ConferenceYearStandings from '@/components/conference/conferenceYearStandings.vue';
import PromoteNewConferenceManager from '@/components/conference/modals/promoteNewConferenceManager.vue';
import { useRequest } from '@/composables/useRequest';
import { parseNumberParam } from '@/router';

definePage({
  name: 'conference',
  path: '/conference/:conferenceid/:year',
  meta: {
    title: 'Conference',
    isPublic: true,
    delayScroll: true
  },
  props: (route: RouteLocationNormalized<'conference'>) => {
    const parsedYear = parseNumberParam(route.params.year);

    return {
      conferenceid: route.params.conferenceid,
      year: parsedYear
    };
  }
});

interface ConferenceData {
  selectedYear: number | null;
  royaleGroupData: RoyaleGroupStatusViewModel | null;
  // The message a visitor has closed. A player's is kept on the server.
  closedMessageID: string | null;
}

export default defineComponent({
  components: {
    ConferenceManagerActions,
    ConferenceYearStandings,
    PromoteNewConferenceManager
  },
  setup() {
    const leagueYearFields: TableField<ConferenceLeagueYearViewModel>[] = [
      { key: 'leagueName', label: 'League', thClass: 'bg-primary' },
      { key: 'leagueManager', label: 'League Manager', thClass: 'bg-primary' }
    ];
    return { leagueYearFields, submit: useRequest() };
  },
  props: {
    conferenceid: { type: String, required: true },
    year: { type: Number, required: true }
  },
  data(): ConferenceData {
    return {
      selectedYear: null,
      royaleGroupData: null,
      closedMessageID: null
    };
  },
  computed: {
    ...mapState(useAuthStore, ['isPlusUser', 'isAuth']),
    ...mapState(useInterLeagueStore, ['activeRoyaleQuarter']),
    ...mapState(useConferenceStore, ['conferenceYear', 'requiredConference', 'requiredConferenceYear', 'hasError', 'conferenceInviteCode', 'isConferenceManager']),
    numberOfPlayersActiveForYear(): number {
      return this.requiredConferenceYear.playersForYear.length;
    },
    numberOfPlayersInConferenceNotInAnyLeague(): number {
      return this.requiredConferenceYear.playersForYear.filter((x) => x.leaguesActiveIn.length === 0).length;
    },
    numberOfLeaguesNotStartedDrafting(): number {
      return this.requiredConferenceYear.leagueYears.filter((x) => !x.draftStarted).length;
    },
    numberOfLeaguesStartedDrafting(): number {
      return this.requiredConferenceYear.leagueYears.filter((x) => x.draftStarted && !x.draftFinished).length;
    },
    numberOfLeaguesFinishedDrafting(): number {
      return this.requiredConferenceYear.leagueYears.filter((x) => x.draftFinished).length;
    },
    sortedLeagueYears(): ConferenceLeagueYearViewModel[] {
      return [...this.requiredConferenceYear.leagueYears].sort((a, b) => {
        if (a.isPrimaryLeague) {
          return -1;
        }
        if (b.isPrimaryLeague) {
          return 1;
        }

        return a.leagueName.localeCompare(b.leagueName);
      });
    },
    royaleGroupLink(): RouteLocationRaw | null {
      if (!this.royaleGroupData?.royaleGroup) return null;
      const group = this.royaleGroupData.royaleGroup;
      if (this.activeRoyaleQuarter) {
        return { name: 'royaleGroupQuarter', params: { groupid: group.groupID, year: this.activeRoyaleQuarter.year, quarter: this.activeRoyaleQuarter.quarter } };
      }
      return { name: 'royaleGroup', params: { groupid: group.groupID } };
    },
    canEnableRoyale(): boolean {
      return this.isConferenceManager && !!this.royaleGroupData && !this.royaleGroupData.hasRoyaleGroup;
    },
    mostRecentManagerMessage(): ManagerMessageViewModel | null {
      if (this.requiredConferenceYear.managerMessages.length === 0) {
        return null;
      }

      const mostRecentMessage = this.requiredConferenceYear.managerMessages[this.requiredConferenceYear.managerMessages.length - 1];
      if (mostRecentMessage.isDismissed || mostRecentMessage.messageID === this.closedMessageID) {
        return null;
      }

      return mostRecentMessage;
    }
  },
  watch: {
    async $route(to, from) {
      if (to.path !== from.path) {
        await this.initializePage();
      }
    }
  },
  async created() {
    await this.initializePage();
  },
  methods: {
    ...mapActions(useConferenceStore, ['refreshConferenceYear']),
    formatDateTime,
    async initializePage(): Promise<void> {
      this.selectedYear = this.year;
      this.submit.reset();
      this.royaleGroupData = null;
      let inviteCode = undefined;
      if (typeof this.$route.query.inviteCode === 'string') {
        inviteCode = this.$route.query.inviteCode;
      }

      const conferencePageParams: ConferencePageParams = { conferenceID: this.conferenceid, year: this.year, inviteCode };
      const conferenceStore = useConferenceStore();
      await conferenceStore.initializeConferencePage(conferencePageParams);
      this.fetchRoyaleGroupForConference();
    },
    changeConferenceYear(newVal: number | number[] | null): void {
      if (typeof newVal !== 'number') {
        throw new Error('Invalid year chosen.');
      }
      this.$router.push({ name: 'conference', params: { conferenceid: this.conferenceid, year: newVal } });
    },
    async joinWithInviteLink(): Promise<void> {
      if (!this.conferenceInviteCode) {
        return;
      }
      const request: JoinConferenceWithInviteLinkRequest = {
        conferenceID: this.conferenceid,
        inviteCode: this.conferenceInviteCode
      };

      const result = await this.submit.makeRequest(() => conferenceClient.joinWithInviteLink(request), 'Something went wrong joining the conference.');
      if (result.ok) {
        await this.refreshConferenceYear();
      }
    },
    async copyConferenceID(): Promise<void> {
      await navigator.clipboard.writeText(this.conferenceid);
      makeToast('Conference ID copied to clipboard.');
    },
    async dismissRecentManagerMessage(): Promise<void> {
      if (!this.mostRecentManagerMessage) {
        return;
      }

      if (!this.isAuth) {
        this.closedMessageID = this.mostRecentManagerMessage.messageID;
        return;
      }

      const request: DismissConferenceManagerMessageRequest = {
        messageID: this.mostRecentManagerMessage.messageID
      };

      const result = await this.submit.makeRequest(() => conferenceClient.dismissManagerMessage(request), 'Failed to dismiss manager message.');
      if (result.ok) {
        await this.refreshConferenceYear();
      }
    },
    async fetchRoyaleGroupForConference(): Promise<void> {
      try {
        this.royaleGroupData = await royaleGroupClient.getRoyaleGroupForConference(this.conferenceid);
      } catch {
        this.royaleGroupData = null;
      }
    },
    async enableRoyale(): Promise<void> {
      const request: CreateConferenceTiedRoyaleGroupRequest = {
        groupName: this.requiredConference.conferenceName + ' Royale',
        conferenceID: this.conferenceid
      };

      const result = await this.submit.makeRequest(() => royaleGroupClient.createConferenceTiedRoyaleGroup(request), 'Failed to enable Royale for this conference.');
      if (result.ok) {
        this.$router.push({ name: 'royaleGroup', params: { groupid: result.value.groupID } });
      }
    }
  }
});
</script>

<style scoped>
.conference-manager-section {
  display: flex;
  flex-direction: row;
  justify-content: space-between;
  align-items: center;
  flex-wrap: wrap;
}

/* A row of its own under the title and the year. */
.conference-extra-links {
  display: flex;
  gap: 15px;
  width: 100%;
}

.year-selector {
  width: 100px;
}
</style>
