<template>
  <h1>Master Game Request</h1>
  <hr />
  <div v-if="showSent" class="alert alert-success">Master Game request made.</div>
  <div v-if="showDeleted" class="alert alert-success">Master Game request was deleted.</div>
  <b-alert v-if="load.errorInfo" variant="danger" :model-value="true">{{ load.errorInfo }}</b-alert>
  <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true">{{ submit.errorInfo }}</b-alert>
  <div class="row">
    <div class="col-lg-10 col-md-12 offset-lg-1 offset-md-0 text-well">
      <p>
        <strong>
          If there's a game you want to see added to the site, you can fill out this form and I'll look into adding the game. You can check back on this page to see the status of previous requests, as
          well.
        </strong>
      </p>

      <ValidationForm ref="form" v-slot="{ meta }" as="">
        <hr />
        <form @submit.prevent="sendMasterGameRequestRequest">
          <div class="mb-3">
            <label for="gameName" class="form-label">Game Name</label>
            <ValidationField v-slot="{ errors }" :model-value="gameName" name="Game Name" rules="required">
              <input id="gameName" v-model="gameName" name="Game Name" type="text" class="form-control" aria-describedby="gameName-error" />
              <span id="gameName-error" class="text-danger">{{ errors[0] }}</span>
            </ValidationField>
          </div>

          <div class="mb-3">
            <b-form-checkbox v-model="hasReleaseDate">
              <span class="checkbox-label">Does this game have a confirmed release date?</span>
            </b-form-checkbox>
            <div v-if="hasReleaseDate">
              <label for="releaseDate" class="form-label">Release Date</label>
              <dateInput id="releaseDate" v-model="releaseDate" />
            </div>
            <div v-if="!hasReleaseDate">
              <div class="alert alert-info">
                Please note that when we ask for "Estimated Release Date", we are looking for something with a source we can cite, not just your own personal estimate of when the game will release.
              </div>
              <label for="estimatedReleaseDate" class="form-label">Estimated Release Date</label>
              <input id="estimatedReleaseDate" v-model="estimatedReleaseDate" name="estimatedReleaseDate" class="form-control" />
            </div>
          </div>
          <div class="mb-3">
            <label for="steamLink" class="form-label">Link to Steam Page (Optional)</label>
            <input id="steamLink" v-model="steamLink" name="steamLink" class="form-control" />
          </div>
          <div class="mb-3">
            <label for="openCriticLink" class="form-label">Link to OpenCritic Page (Optional)</label>
            <input id="openCriticLink" v-model="openCriticLink" name="openCriticLink" class="form-control" />
          </div>
          <div class="mb-3">
            <label for="ggLink" class="form-label">Link to GG| Page (Optional)</label>
            <input id="ggLink" v-model="ggLink" name="ggLink" class="form-control" />
          </div>

          <div class="mb-3">
            <label for="requestNote" class="form-label">Any other notes?</label>
            <div class="alert alert-info">
              In particular, please indicate if this game needs any special tags. Such as:
              <ul>
                <li>Is this game currently in early access or planned for early access?</li>
                <li>Is this game the start of a new franchise or part of an existing one?</li>
                <li>Is this game a remake, remaster, or something like that?</li>
              </ul>
            </div>
            <div class="alert alert-info">
              Please also include at least a brief description of why you would like to see this game added. The reason I ask this question is because having an obscure game on the list that is not
              drafted by anyone doesn't do much for the site, other than requiring effort to make sure the game's info is up to date (for example, release date changes). Please don't request a game
              "just for the sake of having it on the site".
            </div>
            <ValidationField v-slot="{ errors }" :model-value="requestNote" name="Request Note" rules="required|min:30">
              <input id="requestNote" v-model="requestNote" name="Request Note" class="form-control" aria-describedby="requestNote-error" />
              <span id="requestNote-error" class="text-danger">{{ errors[0] }}</span>
            </ValidationField>
          </div>

          <div v-if="showUnannouncedWarning" class="alert alert-warning">
            <p>It looks like you are requesting an unannounced or rumored game. While there are many of these games on the site, we are trying to scale back on adding them.</p>
            <p>
              If you are requesting this in order to draft it, we ask that you would instead use the "Unlisted Game" feature, which will allow you to draft a game not on the Master Game list. The game
              can be linked to a master game later if it does in fact get announced.
            </p>
            <p>
              If you are requesting this in order to bid on it, then it will need to be added to the master games list. Please use the 'notes' field above to provide an explanation of your situation
              and as much detail on this predicted game as you can.
            </p>
            <b-form-checkbox v-model="unannouncedCheckbox">
              <span class="checkbox-label">I have read and understand this message.</span>
            </b-form-checkbox>
          </div>

          <div class="mb-3">
            <div class="right-button">
              <input type="submit" class="btn btn-primary" value="Submit" :disabled="!meta.valid || !validRequest || submit.isBusy" />
            </div>
          </div>
        </form>
      </ValidationForm>
    </div>
  </div>
  <div v-if="myRequests.length !== 0">
    <h3>My Current Requests</h3>
    <div class="table-responsive">
      <table class="table table-sm table-bordered table-striped">
        <thead>
          <tr class="bg-primary">
            <th scope="col" class="game-column">Game Name</th>
            <th scope="col">Answered By</th>
            <th scope="col">Response</th>
            <th scope="col">Response Time</th>
            <th scope="col"></th>
          </tr>
        </thead>
        <tbody>
          <tr v-for="request in myRequests" :key="request.requestID">
            <td>
              <span v-if="request.masterGame"><masterGamePopover :master-game="request.masterGame"></masterGamePopover></span>
              <span v-else>{{ request.gameName }}</span>
            </td>
            <td>
              <span v-if="request.responseUser">{{ request.responseUser.displayName }}</span>
              <span v-else>&lt;Pending&gt;</span>
            </td>
            <td>
              <span v-if="request.responseNote">{{ request.responseNote }}</span>
              <span v-else>&lt;Pending&gt;</span>
            </td>
            <td>
              <span v-if="request.responseTimestamp">{{ formatDateTime(request.responseTimestamp) }}</span>
              <span v-else>&lt;Pending&gt;</span>
            </td>
            <td class="select-cell">
              <span v-if="request.answered"><b-button variant="info" size="sm" :disabled="submit.isBusy" @click="dismissRequest(request)">Dismiss Request</b-button></span>
              <span v-else><b-button variant="danger" size="sm" :disabled="submit.isBusy" @click="cancelRequest(request)">Cancel Request</b-button></span>
            </td>
          </tr>
        </tbody>
      </table>
    </div>
  </div>
</template>

<script lang="ts">
import { defineComponent } from 'vue';

import { gameClient, type MasterGameRequestRequest, type MasterGameRequestViewModel } from '@/api/clients';
import { formatDateTime } from '@/utilities/formatters';
import DateInput from '@/components/generic/dateInput.vue';
import MasterGamePopover from '@/components/shared/masterGamePopover.vue';
import { useRequest } from '@/composables/useRequest';
import { ValidationForm } from '@/validation';

definePage({
  name: 'masterGameRequest',
  meta: {
    title: 'Master Game Request'
  }
});

interface MasterGameRequestData {
  myRequests: MasterGameRequestViewModel[];
  showSent: boolean;
  showDeleted: boolean;
  gameName: string;
  requestNote: string;
  steamLink: string;
  openCriticLink: string;
  ggLink: string;
  releaseDate: string | null;
  estimatedReleaseDate: string;
  hasReleaseDate: boolean;
  wantToPickup: boolean;
  nearCertainInterested: boolean;
  unannouncedCheckbox: boolean;
}

export default defineComponent({
  setup() {
    return { load: useRequest(), submit: useRequest() };
  },
  components: {
    DateInput,
    MasterGamePopover
  },
  data(): MasterGameRequestData {
    return {
      myRequests: [],
      showSent: false,
      showDeleted: false,
      gameName: '',
      requestNote: '',
      steamLink: '',
      openCriticLink: '',
      ggLink: '',
      releaseDate: null,
      estimatedReleaseDate: '',
      hasReleaseDate: false,
      wantToPickup: false,
      nearCertainInterested: false,
      unannouncedCheckbox: false
    };
  },
  computed: {
    validRequest(): boolean {
      if (!this.estimatedReleaseDate && !this.releaseDate) {
        return false;
      }

      if (this.showUnannouncedWarning && !this.unannouncedCheckbox) {
        return false;
      }

      return true;
    },
    showUnannouncedWarning(): boolean {
      const fieldsToCheck = [this.gameName, this.estimatedReleaseDate, this.requestNote];
      const keywords = ['unannounced', 'rumor'];

      for (const variable of fieldsToCheck) {
        for (const word of keywords) {
          if (variable.toLowerCase().includes(word.toLowerCase())) {
            return true;
          }
        }
      }
      return false;
    }
  },
  async created() {
    await this.fetchMyRequests();
  },
  methods: {
    formatDateTime,
    async fetchMyRequests(): Promise<void> {
      const result = await this.load.makeRequest(() => gameClient.myMasterGameRequests(), 'Something went wrong when loading your requests.');
      if (result.ok) {
        this.myRequests = result.value;
      }
    },
    async sendMasterGameRequestRequest() {
      const request: MasterGameRequestRequest = {
        gameName: this.gameName,
        requestNote: this.requestNote,
        steamLink: this.steamLink,
        openCriticLink: this.openCriticLink,
        ggLink: this.ggLink,
        estimatedReleaseDate: this.estimatedReleaseDate
      };

      if (!this.hasReleaseDate && this.estimatedReleaseDate) {
        request.estimatedReleaseDate = this.estimatedReleaseDate;
      }
      if (this.hasReleaseDate && this.releaseDate) {
        request.releaseDate = this.releaseDate;
        request.estimatedReleaseDate = this.releaseDate;
      }

      const result = await this.submit.makeRequest(() => gameClient.createMasterGameRequest(request), 'Something went wrong with your request.');
      if (result.ok) {
        this.showSent = true;
        window.scroll({
          top: 0,
          left: 0,
          behavior: 'smooth'
        });
        this.clearData();
        await this.fetchMyRequests();
      }
    },
    clearData() {
      this.gameName = '';
      this.requestNote = '';
      this.steamLink = '';
      this.openCriticLink = '';
      this.ggLink = '';
      this.releaseDate = null;
      this.estimatedReleaseDate = '';
      (this.$refs.form as InstanceType<typeof ValidationForm>).resetForm();
    },
    async cancelRequest(request: MasterGameRequestViewModel): Promise<void> {
      const model = {
        requestID: request.requestID
      };
      const result = await this.submit.makeRequest(() => gameClient.deleteMasterGameRequest(model), 'Something went wrong when cancelling the request.');
      if (result.ok) {
        this.showDeleted = true;
        await this.fetchMyRequests();
      }
    },
    async dismissRequest(request: MasterGameRequestViewModel): Promise<void> {
      const model = {
        requestID: request.requestID
      };
      const result = await this.submit.makeRequest(() => gameClient.dismissMasterGameRequest(model), 'Something went wrong when dismissing the request.');
      if (result.ok) {
        await this.fetchMyRequests();
      }
    }
  }
});
</script>

<style scoped>
.select-cell {
  text-align: center;
}
.eligibility-explanation {
  margin-bottom: 50px;
  max-width: 1300px;
}

.eligibility-section {
  margin-bottom: 10px;
}

.eligibility-description {
  margin-top: 25px;
}

.checkbox-label {
  padding-left: 25px;
}

label {
  font-size: 18px;
}
</style>
