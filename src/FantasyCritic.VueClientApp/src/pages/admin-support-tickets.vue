<template>
  <header class="page-header">
    <div>
      <h1>Support tickets</h1>
      <router-link :to="{ name: 'adminConsole' }"><span aria-hidden="true">←</span> Back to Admin Console</router-link>
    </div>
  </header>

  <b-alert v-if="search.isBusy || open.isBusy || close.isBusy" variant="info" :model-value="true">Request is processing...</b-alert>
  <b-alert v-else-if="jobAttempted" variant="success" :model-value="true">'{{ jobAttempted }}' successfully run.</b-alert>

  <section>
    <h2>Find user</h2>
    <p class="text-body-secondary">Search by user ID, display name (exact match), or email (exact).</p>
    <form role="search" class="row gx-2 align-items-end" @submit.prevent="searchUsers">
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
        <input id="searchValue" v-model="searchValue" type="text" class="form-control" />
      </div>
      <div class="mb-3 col-md-3">
        <b-button type="submit" variant="primary" :disabled="!canSearch">Search</b-button>
      </div>
    </form>
    <b-alert v-if="search.errorInfo" variant="danger" :model-value="true">{{ search.errorInfo }}</b-alert>
    <b-alert v-if="searchMatches && searchMatches.length === 0" variant="warning" :model-value="true">No users found.</b-alert>

    <template v-if="searchMatches && searchMatches.length > 0">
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
            <b-button :variant="isSelected(match) ? 'success' : 'outline-primary'" @click="selectedUser = match.user">
              {{ isSelected(match) ? 'Selected for ticket' : 'Use for ticket' }}
              <span class="visually-hidden">{{ match.user.displayName }} #{{ match.user.displayNumber }}</span>
            </b-button>
          </div>

          <p v-if="match.leagues.length === 0" class="mt-2 mb-0 text-body-secondary small">No league publishers on file for this user.</p>
          <div v-else class="table-responsive mt-2">
            <table class="table table-sm table-bordered table-striped mb-0">
              <thead>
                <tr class="bg-primary">
                  <th scope="col">League</th>
                  <th scope="col">Year</th>
                  <th scope="col">Publisher name</th>
                </tr>
              </thead>
              <tbody>
                <tr v-for="row in match.leagues" :key="row.leagueID + '-' + row.year">
                  <td>
                    <router-link :to="{ name: 'league', params: { leagueid: row.leagueID, year: row.year } }">{{ row.leagueName }}</router-link>
                  </td>
                  <td>{{ row.year }}</td>
                  <td>{{ row.publisherName }}</td>
                </tr>
              </tbody>
            </table>
          </div>
        </div>
      </div>
    </template>
  </section>

  <section class="mt-5">
    <h2>Open ticket</h2>
    <b-alert v-if="selectedUser" variant="info" :model-value="true">
      Creating ticket for user ID:
      <strong class="font-monospace">{{ selectedUser.userID }}</strong>
      ({{ selectedUser.displayName }} #{{ selectedUser.displayNumber }})
    </b-alert>
    <form @submit.prevent="openSupportTicket">
      <div class="mb-3">
        <label class="form-label" for="issueDescription">Issue description (private)</label>
        <textarea id="issueDescription" v-model="supportTicketIssueDescription" class="form-control" rows="3"></textarea>
      </div>
      <b-button type="submit" variant="info" :disabled="!selectedUser || open.isBusy">Open support ticket</b-button>
    </form>
    <b-alert v-if="open.errorInfo" variant="danger" :model-value="true" class="mt-3">{{ open.errorInfo }}</b-alert>
  </section>

  <section class="mt-5">
    <h2>Active tickets</h2>
    <b-button variant="info" class="mb-3" :disabled="load.isBusy" @click="getActiveSupportTickets">Refresh</b-button>
    <b-alert v-if="load.errorInfo" variant="danger" :model-value="true">{{ load.errorInfo }}</b-alert>
    <loadingSpinner v-if="!activeSupportTickets && load.isBusy"></loadingSpinner>
    <p v-if="activeSupportTickets?.length === 0">There are no records to show</p>
    <b-table v-else-if="activeSupportTickets" :items="activeSupportTickets" :fields="activeSupportTicketFields" primary-key="supportTicketID" striped bordered responsive>
      <template #cell(emailAddress)="row">{{ row.item.user.emailAddress }}</template>
      <template #cell(openedAt)="row">{{ formatDateTime(row.item.openedAt) }}</template>
      <template #cell(actions)="row">
        <b-button variant="primary" size="sm" class="position-relative" @click="prefillCloseForm(row.item)">
          Close ticket
          <span class="visually-hidden">{{ row.item.userDisplayName }}</span>
        </b-button>
      </template>
    </b-table>
  </section>

  <section v-if="selectedCloseTicket" class="mt-5">
    <h2>Close ticket</h2>
    <div class="card mb-3">
      <dl class="card-body label-value-list mb-0">
        <div>
          <dt>Display name:</dt>
          <dd>{{ selectedCloseTicket.userDisplayName }}</dd>
        </div>
        <div>
          <dt>Email address:</dt>
          <dd>{{ selectedCloseTicket.user.emailAddress }}</dd>
        </div>
        <div>
          <dt>Verification code:</dt>
          <dd>{{ selectedCloseTicket.verificationCode }}</dd>
        </div>
        <div>
          <dt>Opened:</dt>
          <dd>{{ formatDateTime(selectedCloseTicket.openedAt) }}</dd>
        </div>
        <div>
          <dt>Issue:</dt>
          <dd>{{ selectedCloseTicket.issueDescription }}</dd>
        </div>
      </dl>
    </div>
    <form @submit.prevent="closeSupportTicket">
      <div class="mb-3">
        <label class="form-label" for="supportTicketResolutionNotes">Resolution notes</label>
        <textarea id="supportTicketResolutionNotes" ref="resolutionNotes" v-model="supportTicketResolutionNotes" class="form-control"></textarea>
      </div>
      <b-button type="submit" variant="warning" :disabled="close.isBusy">Close support ticket</b-button>
    </form>
    <b-alert v-if="close.errorInfo" variant="danger" :model-value="true" class="mt-3">{{ close.errorInfo }}</b-alert>
  </section>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import type { TableField } from 'bootstrap-vue-next';

import {
  adminClient,
  SupportUserSearchKind,
  type CloseSupportTicketRequest,
  type FantasyCriticUserViewModel,
  type OpenSupportTicketRequest,
  type SupportTicketAdminListEntryViewModel,
  type SupportUserSearchMatchViewModel,
  type SupportUserSearchRequest
} from '@/api/clients';
import { formatDateTime } from '@/utilities/formatters';
import LoadingSpinner from '@/components/generic/loadingSpinner.vue';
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
  selectedUser: FantasyCriticUserViewModel | null;
  supportTicketIssueDescription: string;
  selectedCloseTicket: SupportTicketAdminListEntryViewModel | null;
  supportTicketResolutionNotes: string;
  activeSupportTickets: SupportTicketAdminListEntryViewModel[] | null;
}

const cannotLoadActiveSupportTicketsError = 'Something went wrong when loading active support tickets.';

export default defineComponent({
  components: {
    LoadingSpinner
  },
  setup() {
    const activeSupportTicketFields: TableField<SupportTicketAdminListEntryViewModel>[] = [
      { key: 'userDisplayName', label: 'Display name', thClass: 'bg-primary' },
      { key: 'emailAddress', label: 'Email address', thClass: 'bg-primary' },
      { key: 'verificationCode', label: 'Code', thClass: 'bg-primary' },
      { key: 'issueDescription', label: 'Issue', thClass: 'bg-primary' },
      { key: 'openedAt', label: 'Opened', thClass: 'bg-primary' },
      { key: 'actions', label: 'Action', thClass: 'bg-primary' }
    ];

    return { activeSupportTicketFields, SupportUserSearchKind, load: useRequest(), search: useRequest(), open: useRequest(), close: useRequest() };
  },
  data(): AdminSupportTicketsData {
    return {
      jobAttempted: '',
      searchKind: SupportUserSearchKind.UserId,
      searchValue: '',
      searchMatches: null,
      selectedUser: null,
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
    canSearch(): boolean {
      return !!this.searchValue.trim() && !this.search.isBusy;
    }
  },
  methods: {
    formatDateTime,
    isSelected(match: SupportUserSearchMatchViewModel): boolean {
      return this.selectedUser?.userID === match.user.userID;
    },
    async prefillCloseForm(ticket: SupportTicketAdminListEntryViewModel): Promise<void> {
      this.selectedCloseTicket = ticket;
      this.supportTicketResolutionNotes = '';
      this.close.reset();

      //The form is below the table, which can be off the screen.
      await this.$nextTick();
      (this.$refs.resolutionNotes as HTMLTextAreaElement | undefined)?.focus();
    },
    async searchUsers(): Promise<void> {
      if (!this.canSearch) {
        return;
      }

      //A ticket is for someone in the results on screen, so a new search drops the last one's user with its results.
      this.jobAttempted = '';
      this.searchMatches = null;
      this.selectedUser = null;
      const request: SupportUserSearchRequest = {
        searchKind: this.searchKind,
        searchValue: this.searchValue.trim()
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
      this.jobAttempted = '';
      const loaded = await this.fetchActiveSupportTickets();
      if (loaded) {
        this.jobAttempted = 'Get active support tickets';
      }
    },
    async openSupportTicket(): Promise<void> {
      if (!this.selectedUser || this.open.isBusy) {
        return;
      }

      this.jobAttempted = '';
      const request: OpenSupportTicketRequest = {
        userID: this.selectedUser.userID,
        issueDescription: this.supportTicketIssueDescription.trim()
      };

      const result = await this.open.makeRequest(() => adminClient.openSupportTicket(request), 'Something went wrong when opening the support ticket.');
      if (result.ok) {
        this.jobAttempted = 'Open support ticket';
        this.selectedUser = null;
        this.supportTicketIssueDescription = '';
        await this.fetchActiveSupportTickets();
      }
    },
    async closeSupportTicket(): Promise<void> {
      if (!this.selectedCloseTicket || this.close.isBusy) {
        return;
      }

      this.jobAttempted = '';
      const request: CloseSupportTicketRequest = {
        supportTicketID: this.selectedCloseTicket.supportTicketID,
        resolutionNotes: this.supportTicketResolutionNotes.trim()
      };

      const result = await this.close.makeRequest(() => adminClient.closeSupportTicket(request), 'Something went wrong when closing the support ticket.');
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
