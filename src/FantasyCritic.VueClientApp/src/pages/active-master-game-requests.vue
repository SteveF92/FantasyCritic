<template>
  <div>
    <h1>Active Master Game Requests</h1>
    <b-button variant="info" :to="{ name: 'adminConsole' }">Admin Console</b-button>
  </div>
  <hr />
  <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true">{{ submit.errorInfo }}</b-alert>
  <b-alert v-if="load.errorInfo" variant="danger" :model-value="true">{{ load.errorInfo }}</b-alert>
  <b-alert v-if="requestRespondedTo" variant="success" :model-value="true">Responded to the request for {{ requestRespondedTo.gameName }} by {{ requestRespondedTo.requesterDisplayName }}.</b-alert>

  <div v-if="requestSelected">
    <h3>Respond to Request for {{ requestSelected.gameName }} by {{ requestSelected.requesterDisplayName }}</h3>
    <div class="row">
      <div class="col-xl-8 col-lg-10 col-md-12 text-well">
        <form @submit.prevent="respondToRequest">
          <div class="form-group">
            <label for="masterGameID" class="control-label">Master Game ID</label>
            <input id="masterGameID" v-model="masterGameID" name="masterGameID" class="form-control input" />
          </div>
          <div class="form-group">
            <label for="responseNote" class="control-label">Response Note</label>
            <input id="responseNote" v-model="responseNote" name="responseNote" class="form-control input" />
          </div>
          <div class="form-group">
            <div class="col-md-offset-2 col-md-4">
              <input type="submit" class="btn btn-primary" value="Submit" :disabled="submit.isBusy || !responseNote.trim()" />
            </div>
          </div>
        </form>
      </div>
    </div>
    <hr />
  </div>

  <b-alert v-if="activeRequests && activeRequests.length === 0" variant="info" :model-value="true">No active requests.</b-alert>
  <div v-if="activeRequests && activeRequests.length !== 0" class="row">
    <table class="table table-sm table-responsive-sm table-bordered table-striped">
      <thead>
        <tr class="bg-primary">
          <th scope="col" class="game-column">Game Name</th>
          <th scope="col">User Name</th>
          <th scope="col"></th>
          <th scope="col"></th>
        </tr>
      </thead>
      <tbody>
        <tr v-for="request in activeRequests" :key="request.requestID">
          <td>{{ request.gameName }}</td>
          <td>{{ request.requesterDisplayName }}</td>
          <td class="select-cell">
            <b-button variant="info" size="sm" @click="assignGame(request)">Assign Game</b-button>
          </td>
          <td class="select-cell">
            <b-button variant="info" :to="{ name: 'masterGameCreator', query: { requestID: request.requestID } }">Create Game</b-button>
          </td>
        </tr>
      </tbody>
    </table>
  </div>
</template>

<script lang="ts">
import { defineComponent } from 'vue';

import { factCheckerClient, type CompleteMasterGameRequestRequest, type MasterGameRequestViewModel } from '@/api/clients';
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
  masterGameID: string;
  responseNote: string;
}

export default defineComponent({
  setup() {
    return { load: useRequest(), submit: useRequest() };
  },
  data(): ActiveMasterGameRequestsData {
    return {
      activeRequests: null,
      requestRespondedTo: null,
      requestSelected: null,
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
        responseNote: this.responseNote,
        masterGameID: masterGameID || undefined
      };

      this.requestRespondedTo = null;
      const result = await this.submit.makeRequest(() => factCheckerClient.completeMasterGameRequest(request), 'Something went wrong when responding to the request.');
      if (!result.ok) {
        return;
      }

      this.requestRespondedTo = this.requestSelected;
      this.requestSelected = null;
      await this.fetchRequests();
    }
  }
});
</script>

<style scoped>
.select-cell {
  text-align: center;
}
</style>
