<template>
  <div>
    <h1>Support tickets</h1>
    <b-button variant="info" :to="{ name: 'adminConsole' }">Admin Console</b-button>
  </div>
  <hr />

  <b-alert v-if="load.errorInfo" variant="danger" :model-value="true">{{ load.errorInfo }}</b-alert>
  <b-alert v-if="search.errorInfo" variant="danger" :model-value="true">{{ search.errorInfo }}</b-alert>
  <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true">{{ submit.errorInfo }}</b-alert>

  <b-alert v-if="search.isBusy || submit.isBusy" variant="info" :model-value="true">Request is processing...</b-alert>
  <b-alert v-if="jobAttempted && !anyIsBusy && !anyErrors" variant="success" :model-value="true">'{{ jobAttempted }}' successfully run.</b-alert>

  <h2>Find user</h2>
  <p class="text-body-secondary">Search by user ID, display name (exact match), or email (exact).</p>
  <div class="row gx-2 align-items-end">
    <div class="mb-3 col-md-3">
      <label class="form-label" for="searchKind">Search by</label>
      <select id="searchKind" v-model="searchKind" class="form-select">
        <option :value="SupportUserSearchKind.UserId">User ID</option>
        <option :value="SupportUserSearchKind.DisplayName">Display name</option>
        <option :value="SupportUserSearchKind.Email">Email</option>
      </select>
    </div>
    <div class="mb-3 col-md-6">
      <label class="form-label" for="searchValue">Value</label>
      <input id="searchValue" v-model="searchValue" type="text" class="form-control" @keyup.enter="searchUsers" />
    </div>
    <div class="mb-3 col-md-3">
      <b-button variant="primary" :disabled="search.isBusy" @click="searchUsers">Search</b-button>
    </div>
  </div>

  <b-alert v-if="searchMatches && searchMatches.length === 0" variant="warning" :model-value="true">No users found.</b-alert>

  <div v-if="searchMatches && searchMatches.length > 0">
    <h3 class="mt-4">Results</h3>
    <div v-for="match in searchMatches" :key="match.user.userID" class="card mb-3">
      <div class="card-body">
        <div class="d-flex flex-wrap justify-content-between align-items-start">
          <div>
            <strong>{{ match.user.displayName }}</strong>
            <span class="text-body-secondary">#{{ match.user.displayNumber }}</span>
            <div class="small text-body-secondary">{{ match.user.emailAddress }}</div>
            <div class="small font-monospace">User ID: {{ match.user.userID }}</div>
          </div>
          <b-button :variant="selectedUserId === match.user.userID ? 'success' : 'outline-primary'" @click="selectUserForTicket(match.user.userID)">
            {{ selectedUserId === match.user.userID ? 'Selected for ticket' : 'Use for ticket' }}
          </b-button>
        </div>

        <div v-if="match.leagues.length === 0" class="mt-2 text-body-secondary small">No league publishers on file for this user.</div>
        <div class="table-responsive">
          <table class="table table-sm table-bordered table-striped">
            <thead>
              <tr class="bg-primary">
                <th>League</th>
                <th>Year</th>
                <th>Publisher name</th>
                <th></th>
              </tr>
            </thead>
            <tbody>
              <tr v-for="row in match.leagues" :key="row.leagueID + '-' + row.year">
                <td>{{ row.leagueName }}</td>
                <td>{{ row.year }}</td>
                <td>{{ row.publisherName }}</td>
                <td>
                  <router-link :to="{ name: 'league', params: { leagueid: row.leagueID, year: row.year } }">Open league</router-link>
                </td>
              </tr>
            </tbody>
          </table>
        </div>
      </div>
    </div>
  </div>

  <div v-if="selectedUserId" class="alert alert-info mt-4">
    Creating ticket for user ID:
    <strong class="font-monospace">{{ selectedUserId }}</strong>
  </div>

  <h2 class="mt-5">Open ticket</h2>
  <div class="mb-3">
    <label class="form-label" for="issueDescription">Issue description (private)</label>
    <textarea id="issueDescription" v-model="supportTicketIssueDescription" class="form-control" rows="3"></textarea>
  </div>
  <b-button variant="info" :disabled="!selectedUserId || submit.isBusy" @click="openSupportTicket">Open support ticket</b-button>

  <h2 class="mt-5">Active tickets</h2>
  <div>
    <b-button variant="info" class="mb-2" :disabled="load.isBusy" @click="getActiveSupportTickets">Refresh</b-button>
  </div>
  <b-table v-if="activeSupportTickets" class="mt-2" :items="activeSupportTickets" :fields="activeSupportTicketFields" primary-key="supportTicketID" striped bordered responsive>
    <template #cell(emailAddress)="row">{{ row.item.user.emailAddress }}</template>
    <template #cell(openedAt)="row">{{ formatDateTime(row.item.openedAt) }}</template>
    <template #cell(actions)="row">
      <b-button variant="primary" size="sm" @click="prefillCloseForm(row.item)">Close ticket</b-button>
    </template>
  </b-table>

  <div v-if="selectedCloseTicket">
    <h2 class="mt-5">Close ticket</h2>
    <div class="card mb-3">
      <div class="card-body">
        <div>
          <strong>Display name:</strong>
          {{ selectedCloseTicket.userDisplayName }}
        </div>
        <div>
          <strong>Email address:</strong>
          {{ selectedCloseTicket.user.emailAddress }}
        </div>
        <div>
          <strong>Verification code:</strong>
          {{ selectedCloseTicket.verificationCode }}
        </div>
        <div>
          <strong>Opened:</strong>
          {{ formatDateTime(selectedCloseTicket.openedAt) }}
        </div>
        <div>
          <strong>Issue:</strong>
          {{ selectedCloseTicket.issueDescription }}
        </div>
      </div>
    </div>
    <div class="mb-3">
      <label class="form-label" for="supportTicketResolutionNotes">Resolution notes</label>
      <textarea id="supportTicketResolutionNotes" v-model="supportTicketResolutionNotes" class="form-control"></textarea>
    </div>
    <b-button variant="warning" :disabled="submit.isBusy" @click="closeSupportTicket">Close support ticket</b-button>
  </div>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import type { TableField } from 'bootstrap-vue-next';

import {
  adminClient,
  SupportUserSearchKind,
  type CloseSupportTicketRequest,
  type OpenSupportTicketRequest,
  type SupportTicketAdminListEntryViewModel,
  type SupportUserSearchMatchViewModel,
  type SupportUserSearchRequest
} from '@/api/clients';
import { formatDateTime } from '@/utilities/formatters';
import { useRequest } from '@/composables/useRequest';

definePage({
  name: 'adminSupportTickets',
  meta: {
    title: 'Support Tickets',
    adminOnly: true
  }
});

interface AdminSupportTicketsData {
  jobAttempted: string;
  searchKind: SupportUserSearchKind;
  searchValue: string;
  searchMatches: SupportUserSearchMatchViewModel[] | null;
  selectedUserId: string | null;
  supportTicketIssueDescription: string;
  selectedCloseTicket: SupportTicketAdminListEntryViewModel | null;
  supportTicketResolutionNotes: string;
  activeSupportTickets: SupportTicketAdminListEntryViewModel[] | null;
}

const cannotLoadActiveSupportTicketsError = 'Something went wrong when loading active support tickets.';

export default defineComponent({
  setup() {
    const activeSupportTicketFields: TableField<SupportTicketAdminListEntryViewModel>[] = [
      { key: 'userDisplayName', label: 'Display name', thClass: 'bg-primary' },
      { key: 'emailAddress', label: 'Email address', thClass: 'bg-primary' },
      { key: 'verificationCode', label: 'Code', thClass: 'bg-primary' },
      { key: 'issueDescription', label: 'Issue', thClass: 'bg-primary' },
      { key: 'openedAt', label: 'Opened', thClass: 'bg-primary' },
      { key: 'actions', label: '', thClass: 'bg-primary' }
    ];

    return { activeSupportTicketFields, SupportUserSearchKind, load: useRequest(), search: useRequest(), submit: useRequest() };
  },
  data(): AdminSupportTicketsData {
    return {
      jobAttempted: '',
      searchKind: SupportUserSearchKind.UserId,
      searchValue: '',
      searchMatches: null,
      selectedUserId: null,
      supportTicketIssueDescription: '',
      selectedCloseTicket: null,
      supportTicketResolutionNotes: '',
      activeSupportTickets: null
    };
  },
  async created() {
    await this.fetchActiveSupportTickets();
  },
  computed: {
    anyIsBusy(): boolean {
      return this.load.isBusy || this.search.isBusy || this.submit.isBusy;
    },
    anyErrors(): boolean {
      return !!this.load.errorInfo || !!this.search.errorInfo || !!this.submit.errorInfo;
    }
  },
  methods: {
    formatDateTime,
    selectUserForTicket(userId: string): void {
      this.selectedUserId = userId;
    },
    prefillCloseForm(ticket: SupportTicketAdminListEntryViewModel): void {
      this.selectedCloseTicket = ticket;
      this.supportTicketResolutionNotes = '';
    },
    async searchUsers(): Promise<void> {
      const request: SupportUserSearchRequest = {
        searchKind: this.searchKind,
        searchValue: this.searchValue
      };

      const result = await this.search.makeRequest(() => adminClient.searchSupportUsers(request), 'Something went wrong when searching for users.');
      if (result.ok) {
        this.jobAttempted = 'Search users';
        this.searchMatches = result.value;
      }
    },
    async fetchActiveSupportTickets(): Promise<boolean> {
      const result = await this.load.makeRequest(() => adminClient.getActiveSupportTickets(), cannotLoadActiveSupportTicketsError);
      if (!result.ok) {
        return false;
      }

      this.activeSupportTickets = result.value;
      const selectedTicketID = this.selectedCloseTicket?.supportTicketID;
      if (selectedTicketID) {
        this.selectedCloseTicket = result.value.find((x) => x.supportTicketID === selectedTicketID) ?? null;
      }
      return true;
    },
    async getActiveSupportTickets(): Promise<void> {
      const loaded = await this.fetchActiveSupportTickets();
      if (loaded) {
        this.jobAttempted = 'Get active support tickets';
      }
    },
    async openSupportTicket(): Promise<void> {
      if (!this.selectedUserId) {
        return;
      }

      const request: OpenSupportTicketRequest = {
        userID: this.selectedUserId,
        issueDescription: this.supportTicketIssueDescription
      };

      const result = await this.submit.makeRequest(() => adminClient.openSupportTicket(request), 'Something went wrong when opening the support ticket.');
      if (result.ok) {
        this.jobAttempted = 'Open support ticket';
        await this.fetchActiveSupportTickets();
      }
    },
    async closeSupportTicket(): Promise<void> {
      if (!this.selectedCloseTicket) {
        return;
      }

      const request: CloseSupportTicketRequest = {
        supportTicketID: this.selectedCloseTicket.supportTicketID,
        resolutionNotes: this.supportTicketResolutionNotes
      };

      const result = await this.submit.makeRequest(() => adminClient.closeSupportTicket(request), 'Something went wrong when closing the support ticket.');
      if (result.ok) {
        this.jobAttempted = 'Close support ticket';
        this.selectedCloseTicket = null;
        this.supportTicketResolutionNotes = '';
        await this.fetchActiveSupportTickets();
      }
    }
  }
});
</script>
