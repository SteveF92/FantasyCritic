<template>
  <header class="page-header">
    <div>
      <h1>Active Master Game Requests</h1>
      <router-link :to="{ name: 'adminConsole' }"><span aria-hidden="true">←</span> Back to Admin Console</router-link>
    </div>
  </header>
  <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true">{{ submit.errorInfo }}</b-alert>
  <b-alert v-if="load.errorInfo" variant="danger" :model-value="true">{{ load.errorInfo }}</b-alert>
  <b-alert v-if="requestRespondedTo" variant="success" :model-value="true">Responded to the request for {{ requestRespondedTo.gameName }} by {{ requestRespondedTo.requesterDisplayName }}.</b-alert>

  <section v-if="requestSelected">
    <h2>Respond to Request for {{ requestSelected.gameName }} by {{ requestSelected.requesterDisplayName }}</h2>
    <div class="row">
      <div class="col-xl-8 col-lg-10 col-md-12 text-well">
        <form @submit.prevent="respondToRequest">
          <div class="mb-3">
            <label for="masterGameID" class="form-label">Master Game ID</label>
            <input id="masterGameID" v-model="masterGameID" name="masterGameID" class="form-control" />
          </div>
          <div class="mb-3">
            <label for="responseNote" class="form-label">Response Note</label>
            <input id="responseNote" v-model="responseNote" name="responseNote" class="form-control" />
          </div>
          <div class="mb-3">
            <input type="submit" class="btn btn-primary" value="Submit" :disabled="submit.isBusy || !responseNote.trim()" />
          </div>
        </form>
      </div>
    </div>
    <hr />
  </section>

  <loadingSpinner v-if="!activeRequests && load.isBusy"></loadingSpinner>
  <div v-if="activeRequests && activeRequests.length === 0" class="alert alert-info">No active requests.</div>
  <div v-if="activeRequests && activeRequests.length !== 0" class="table-responsive">
    <table class="table table-sm table-bordered table-striped">
      <thead>
        <tr class="bg-primary">
          <th scope="col">Game Name</th>
          <th scope="col">User Name</th>
          <th scope="col" colspan="2" class="text-center">Action</th>
        </tr>
      </thead>
      <tbody>
        <tr v-for="request in activeRequests" :key="request.requestID">
          <td>
            {{ request.gameName }}
            <span v-if="completedRequestIDs.includes(request.requestID)" class="badge text-bg-success">Responded</span>
          </td>
          <td>{{ request.requesterDisplayName }}</td>
          <td class="text-center">
            <b-button variant="info" size="sm" class="position-relative" :disabled="submit.isBusy" @click="assignGame(request)">
              Assign Game
              <span class="visually-hidden">{{ request.gameName }} {{ request.requesterDisplayName }}</span>
            </b-button>
          </td>
          <td class="text-center">
            <b-button variant="info" size="sm" class="position-relative" :to="{ name: 'masterGameCreator', query: { requestID: request.requestID } }">
              Create Game
              <span class="visually-hidden">{{ request.gameName }} {{ request.requesterDisplayName }}</span>
            </b-button>
          </td>
        </tr>
      </tbody>
    </table>
  </div>
</template>

<script lang="ts">
import { defineComponent } from 'vue';

import { factCheckerClient, type CompleteMasterGameRequestRequest, type MasterGameRequestViewModel } from '@/api/clients';
import LoadingSpinner from '@/components/generic/loadingSpinner.vue';
import { useRequest } from '@/composables/useRequest';

definePage({
  name: 'activeMasterGameRequests',
  meta: {
    title: 'Active Master Game Requests',
    adminOnly: true
  }
});

interface ActiveMasterGameRequestsData {
  activeRequests: MasterGameRequestViewModel[] | null;
  requestRespondedTo: MasterGameRequestViewModel | null;
  requestSelected: MasterGameRequestViewModel | null;
  completedRequestIDs: string[];
  masterGameID: string;
  responseNote: string;
}

export default defineComponent({
  components: {
    LoadingSpinner
  },
  setup() {
    return { load: useRequest(), submit: useRequest() };
  },
  data(): ActiveMasterGameRequestsData {
    return {
      activeRequests: null,
      requestRespondedTo: null,
      requestSelected: null,
      completedRequestIDs: [],
      masterGameID: '',
      responseNote: ''
    };
  },
  async created() {
    await this.fetchRequests();
  },
  methods: {
    async fetchRequests(): Promise<void> {
      const result = await this.load.makeRequest(() => factCheckerClient.activeMasterGameRequests(), 'Could not load the requests.');
      if (!result.ok) {
        return;
      }
      this.activeRequests = result.value;
    },
    assignGame(request: MasterGameRequestViewModel): void {
      this.submit.reset();
      this.requestSelected = request;
      //Don't set the master game ID to blank, because we're often responding to multiple requests for the same game in a row.

      if (this.requestSelected.openCriticID && this.requestSelected.ggToken) {
        this.responseNote = 'Got that added, thanks for including the OpenCritic and GG links!';
      } else if (this.requestSelected.openCriticID) {
        this.responseNote = 'Got that added, thanks for including the OpenCritic page!';
      } else if (this.requestSelected.ggToken) {
        this.responseNote = 'Got that added, thanks for including the GG link!';
      } else {
        this.responseNote = 'Got that added, thanks!';
      }
    },
    async respondToRequest(): Promise<void> {
      if (!this.requestSelected) {
        return;
      }

      const masterGameID = this.masterGameID.trim();
      const request: CompleteMasterGameRequestRequest = {
        requestID: this.requestSelected.requestID,
        responseNote: this.responseNote.trim(),
        masterGameID: masterGameID || undefined
      };

      this.requestRespondedTo = null;
      const result = await this.submit.makeRequest(() => factCheckerClient.completeMasterGameRequest(request), 'Something went wrong when responding to the request.');
      if (!result.ok) {
        return;
      }

      this.requestRespondedTo = this.requestSelected;
      this.completedRequestIDs.push(this.requestSelected.requestID);
      this.requestSelected = null;
    }
  }
});
</script>
