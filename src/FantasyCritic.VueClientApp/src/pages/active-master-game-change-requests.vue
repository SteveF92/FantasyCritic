<template>
  <header class="page-header">
    <div>
      <h1>Active Master Game Change Requests</h1>
      <router-link :to="{ name: 'adminConsole' }"><span aria-hidden="true">←</span> Back to Admin Console</router-link>
    </div>
  </header>
  <b-alert v-if="load.errorInfo" variant="danger" :model-value="true">{{ load.errorInfo }}</b-alert>
  <b-alert v-if="link.errorInfo" variant="danger" :model-value="true">{{ link.errorInfo }}</b-alert>
  <b-alert v-if="successMessage" variant="success" :model-value="true">{{ successMessage }}</b-alert>

  <loadingSpinner v-if="!activeRequests && load.isBusy"></loadingSpinner>
  <div v-if="activeRequests && activeRequests.length === 0" class="alert alert-info">No active requests.</div>

  <div v-if="activeRequests && activeRequests.length !== 0" class="table-responsive">
    <table class="table table-sm table-bordered table-striped">
      <thead>
        <tr class="bg-primary">
          <th scope="col">Game Name</th>
          <th scope="col">User Name</th>
          <th scope="col">Note</th>
          <th scope="col">OpenCritic ID</th>
          <th scope="col">GG Token</th>
          <th scope="col" colspan="5" class="text-center">Action</th>
        </tr>
      </thead>
      <tbody>
        <tr v-for="request in activeRequests" :key="request.requestID">
          <td>
            <masterGamePopover :master-game="request.masterGame"></masterGamePopover>
            <span v-if="completedRequestIDs.includes(request.requestID)" class="badge text-bg-success">Responded</span>
          </td>
          <td>{{ request.requesterDisplayName }}</td>
          <td>{{ request.requestNote }}</td>
          <td>
            <a v-if="request.openCriticID" :href="openCriticLink(request)" target="_blank">
              <strong>
                OpenCritic Link
                <font-awesome-icon icon="external-link-alt" />
              </strong>
            </a>
          </td>
          <td>
            <a v-if="request.ggToken" :href="getGGLinkForGame(request) ?? undefined" target="_blank">
              <strong>
                GG| Link
                <font-awesome-icon icon="external-link-alt" />
              </strong>
            </a>
          </td>
          <td class="text-center">
            <b-button variant="info" size="sm" class="position-relative" :disabled="respond.isBusy" @click="createResponse(request)">
              Respond
              <span class="visually-hidden">{{ request.masterGame.gameName }} {{ request.requesterDisplayName }}</span>
            </b-button>
          </td>
          <td class="text-center">
            <b-button
              variant="info"
              class="position-relative"
              :to="{ name: 'masterGameEditor', params: { mastergameid: request.masterGame.masterGameID }, query: { changeRequestID: request.requestID } }">
              Edit Game
              <span class="visually-hidden">{{ request.masterGame.gameName }} {{ request.requesterDisplayName }}</span>
            </b-button>
          </td>
          <td class="text-center">
            <b-button variant="info" size="sm" class="position-relative" @click="generateSQL(request)">
              Generate SQL
              <span class="visually-hidden">{{ request.masterGame.gameName }} {{ request.requesterDisplayName }}</span>
            </b-button>
          </td>
          <td class="text-center">
            <b-button v-if="request.openCriticID" variant="danger" size="sm" class="position-relative" :disabled="link.isBusy" @click="linkToOpenCritic(request, request.openCriticID)">
              Link OpenCritic
              <span class="visually-hidden">{{ request.masterGame.gameName }} {{ request.requesterDisplayName }}</span>
            </b-button>
          </td>
          <td class="text-center">
            <b-button v-if="request.ggToken" variant="danger" size="sm" class="position-relative" :disabled="link.isBusy" @click="linkToGG(request, request.ggToken)">
              Link GG|
              <span class="visually-hidden">{{ request.masterGame.gameName }} {{ request.requesterDisplayName }}</span>
            </b-button>
          </td>
        </tr>
      </tbody>
    </table>
  </div>

  <section v-if="generatedSQL">
    <h2>Generated SQL</h2>
    <div class="row">
      <div class="col-xl-8 col-lg-10 col-md-12 text-well">
        <div class="mb-3">
          <label for="generatedSQL" class="form-label">Generated SQL</label>
          <input id="generatedSQL" v-model="generatedSQL" name="generatedSQL" class="form-control" />
        </div>
      </div>
    </div>
  </section>

  <section v-if="requestSelected">
    <h2>Respond to Request for {{ requestSelected.masterGame.gameName }} by {{ requestSelected.requesterDisplayName }}</h2>
    <div class="row">
      <div class="col-xl-8 col-lg-10 col-md-12 text-well">
        <form @submit.prevent="respondToRequest">
          <div class="mb-3">
            <label for="responseNote" class="form-label">Response Note</label>
            <input id="responseNote" v-model="responseNote" name="responseNote" class="form-control" />
          </div>
          <div class="mb-3">
            <input type="submit" class="btn btn-primary" value="Submit" :disabled="respond.isBusy || !responseNote.trim()" />
          </div>
        </form>
        <b-alert v-if="respond.errorInfo" variant="danger" :model-value="true">{{ respond.errorInfo }}</b-alert>
      </div>
    </div>
  </section>
</template>

<script lang="ts">
import { defineComponent } from 'vue';

import { factCheckerClient, type CompleteMasterGameChangeRequestRequest, type LinkGameToGGRequest, type LinkGameToOpenCriticRequest, type MasterGameChangeRequestViewModel } from '@/api/clients';
import { getGGLinkForGame } from '@/utilities/ggLinks';
import { openCriticLink } from '@/utilities/openCriticLinks';
import LoadingSpinner from '@/components/generic/loadingSpinner.vue';
import MasterGamePopover from '@/components/shared/masterGamePopover.vue';
import { useRequest } from '@/composables/useRequest';

definePage({
  name: 'activeMasterGameChangeRequests',
  meta: {
    title: 'Active Master Game Change Requests',
    adminOnly: true
  }
});

interface ActiveMasterGameChangeRequestsData {
  activeRequests: MasterGameChangeRequestViewModel[] | null;
  successMessage: string;
  requestSelected: MasterGameChangeRequestViewModel | null;
  completedRequestIDs: string[];
  responseNote: string;
  generatedSQL: string;
}

export default defineComponent({
  setup() {
    return { load: useRequest(), respond: useRequest(), link: useRequest() };
  },
  components: {
    LoadingSpinner,
    MasterGamePopover
  },
  data(): ActiveMasterGameChangeRequestsData {
    return {
      activeRequests: null,
      successMessage: '',
      requestSelected: null,
      completedRequestIDs: [],
      responseNote: '',
      generatedSQL: ''
    };
  },
  async created() {
    await this.fetchRequests();
  },
  methods: {
    openCriticLink,
    getGGLinkForGame,
    async fetchRequests(): Promise<void> {
      const result = await this.load.makeRequest(() => factCheckerClient.activeMasterGameChangeRequests(), 'Could not load the change requests.');
      if (result.ok) {
        this.activeRequests = result.value;
      }
    },
    createResponse(request: MasterGameChangeRequestViewModel): void {
      this.respond.reset();
      this.requestSelected = request;
      this.responseNote = 'Got that fixed, thanks!';
    },
    async respondToRequest(): Promise<void> {
      const requestSelected = this.requestSelected;
      if (!requestSelected) {
        return;
      }

      const request: CompleteMasterGameChangeRequestRequest = {
        requestID: requestSelected.requestID,
        responseNote: this.responseNote.trim()
      };

      this.successMessage = '';
      const result = await this.respond.makeRequest(() => factCheckerClient.completeMasterGameChangeRequest(request), 'Something went wrong when responding to the request.');
      if (result.ok) {
        this.successMessage = `Responded to the request for ${requestSelected.masterGame.gameName}.`;
        this.completedRequestIDs.push(requestSelected.requestID);
        this.requestSelected = null;
      }
    },
    async linkToOpenCritic(request: MasterGameChangeRequestViewModel, openCriticID: number): Promise<void> {
      const linkRequest: LinkGameToOpenCriticRequest = {
        masterGameID: request.masterGame.masterGameID,
        openCriticID
      };

      this.successMessage = '';
      const result = await this.link.makeRequest(() => factCheckerClient.linkGameToOpenCritic(linkRequest), 'Something went wrong when linking to OpenCritic.');
      if (result.ok) {
        this.successMessage = `${request.masterGame.gameName} has been linked to OpenCritic.`;
      }
    },
    async linkToGG(request: MasterGameChangeRequestViewModel, ggToken: string): Promise<void> {
      const linkRequest: LinkGameToGGRequest = {
        masterGameID: request.masterGame.masterGameID,
        ggToken
      };

      this.successMessage = '';
      const result = await this.link.makeRequest(() => factCheckerClient.linkGameToGG(linkRequest), 'Something went wrong when linking to GG|.');
      if (result.ok) {
        this.successMessage = `${request.masterGame.gameName} has been linked to GG|.`;
      }
    },
    generateSQL(request: MasterGameChangeRequestViewModel): void {
      this.generatedSQL = `select * from tbl_mastergame where MasterGameID = '${request.masterGame.masterGameID}';`;
    }
  }
});
</script>
