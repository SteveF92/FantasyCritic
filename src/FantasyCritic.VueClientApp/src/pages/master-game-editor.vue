<template>
  <header class="page-header">
    <div>
      <h1>Edit Master Game</h1>
      <div class="d-flex flex-wrap column-gap-3">
        <router-link :to="{ name: 'adminConsole' }"><span aria-hidden="true">←</span> Back to Admin Console</router-link>
        <router-link :to="{ name: 'activeMasterGameChangeRequests' }">View master game change requests</router-link>
      </div>
    </div>
  </header>
  <b-alert v-if="edited" variant="success" :model-value="true">Master Game edited successfully!</b-alert>
  <b-alert v-if="load.errorInfo" variant="danger" :model-value="true">{{ load.errorInfo }}</b-alert>
  <loadingSpinner v-if="!masterGame && load.isBusy"></loadingSpinner>
  <template v-if="masterGame && form">
    <h2>{{ masterGame.gameName }}</h2>
    <router-link class="text-primary" :to="{ name: 'mastergame', params: { mastergameid: masterGame.masterGameID } }"><strong>View full details</strong></router-link>
    <b-button variant="info" size="sm" class="ms-2" @click="generateSQL()">Generate SQL</b-button>
    <section v-if="generatedSQL" class="my-3">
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
    <section v-if="changeRequest" class="text-well">
      <h2>Request Note</h2>
      <p>{{ changeRequest.requestNote }}</p>
    </section>
    <hr />

    <div class="text-well">
      <ValidationForm v-slot="{ meta }" as="">
        <form @submit.prevent="sendEditMasterGameRequest">
          <div class="mb-3">
            <label for="gameName" class="form-label">Game Name</label>
            <ValidationField v-slot="{ errors }" :model-value="form.gameName" name="Game Name" rules="required">
              <input id="gameName" v-model="form.gameName" name="Game Name" type="text" class="form-control" aria-describedby="gameName-error" />
              <span id="gameName-error" class="text-danger">{{ errors[0] }}</span>
            </ValidationField>
          </div>

          <div class="mb-3">
            <label for="releaseDate" class="form-label">Release Date</label>
            <dateInput id="releaseDate" v-model="form.releaseDate" />
          </div>

          <div class="button-row mb-3">
            <b-button variant="info" size="sm" @click="propagateDate">Propagate Date</b-button>
            <b-button variant="info" size="sm" @click="parseEstimatedReleaseDate">Parse Estimated</b-button>
            <b-button variant="warning" size="sm" @click="clearDates">Clear Dates</b-button>
          </div>
          <b-alert v-if="parse.errorInfo" variant="danger" :model-value="true">{{ parse.errorInfo }}</b-alert>

          <div class="mb-3">
            <label for="estimatedReleaseDate" class="form-label">Estimated Release Date</label>
            <input id="estimatedReleaseDate" v-model="form.estimatedReleaseDate" name="estimatedReleaseDate" class="form-control" />
          </div>
          <div class="mb-3">
            <label for="minimumReleaseDate" class="form-label">Minimum Release Date</label>
            <ValidationField v-slot="{ errors }" :model-value="form.minimumReleaseDate" name="Minimum Release Date" rules="required">
              <dateInput id="minimumReleaseDate" v-model="form.minimumReleaseDate" aria-describedby="minimumReleaseDate-error" />
              <span id="minimumReleaseDate-error" class="text-danger">{{ errors[0] }}</span>
            </ValidationField>
          </div>
          <div class="mb-3">
            <label for="maximumReleaseDate" class="form-label">Maximum Release Date</label>
            <dateInput id="maximumReleaseDate" v-model="form.maximumReleaseDate" />
          </div>
          <div class="mb-3">
            <label for="earlyAccessReleaseDate" class="form-label">Early Access Release Date</label>
            <dateInput id="earlyAccessReleaseDate" v-model="form.earlyAccessReleaseDate" />
          </div>
          <div class="mb-3">
            <label for="internationalReleaseDate" class="form-label">International Release Date</label>
            <dateInput id="internationalReleaseDate" v-model="form.internationalReleaseDate" />
          </div>
          <div class="mb-3">
            <label for="announcementDate" class="form-label">Announcement Date</label>
            <dateInput id="announcementDate" v-model="form.announcementDate" />
          </div>

          <div class="mb-3">
            <label for="openCriticID" class="form-label">OpenCritic ID</label>
            <input id="openCriticID" v-model="form.openCriticID" name="openCriticID" type="number" class="form-control" />
          </div>

          <div v-if="masterGame.criticScore" class="mb-3">
            <label for="criticScore" class="form-label">Critic Score</label>
            <input id="criticScore" :value="masterGame.criticScore" name="criticScore" class="form-control" disabled />
            <b-form-checkbox v-model="clearCriticScore">
              <span class="checkbox-label">Clear Critic Score?</span>
            </b-form-checkbox>
          </div>

          <div class="mb-3">
            <label for="ggToken" class="form-label">GG Token</label>
            <input id="ggToken" v-model="form.ggToken" name="ggToken" class="form-control" />
          </div>

          <div class="mb-3">
            <label for="tags" class="form-label">Tags</label>
            <masterGameTagSelector id="tags" v-model="tags" include-system></masterGameTagSelector>
          </div>

          <div class="mb-3">
            <label for="notes" class="form-label">Other Notes</label>
            <input id="notes" v-model="form.notes" name="notes" class="form-control" />
          </div>

          <h3>Other</h3>
          <div class="mb-3">
            <b-form-checkbox v-model="form.syncWithExternalAPIs">
              <span class="checkbox-label">Sync with OpenCritic and GG|</span>
            </b-form-checkbox>
          </div>
          <div class="mb-3">
            <b-form-checkbox v-model="form.useSimpleEligibility">
              <span class="checkbox-label">Use Simple Eligibility</span>
            </b-form-checkbox>
          </div>
          <div class="mb-3">
            <b-form-checkbox v-model="form.delayContention">
              <span class="checkbox-label">Delay in Contention</span>
            </b-form-checkbox>
          </div>
          <div class="mb-3">
            <b-form-checkbox v-model="form.showNote">
              <span class="checkbox-label">Show Note on League Page</span>
            </b-form-checkbox>
          </div>
          <div class="mb-3">
            <label for="boxartFileName" class="form-label">Box Art File Name</label>
            <input id="boxartFileName" :value="masterGame.boxartFileName" name="boxartFileName" class="form-control" disabled />
          </div>

          <b-alert v-if="clearCriticScore && form.syncWithExternalAPIs" variant="warning" :model-value="true">
            Are you sure you want to clear the critic score while leaving OpenCritic Score Refreshing on?
          </b-alert>

          <div class="submit-button">
            <input type="submit" class="btn btn-primary" value="Submit" :disabled="!meta.valid || submit.isBusy" />
            <b-form-checkbox v-model="minorEdit">
              <span class="checkbox-label">Minor Edit (Will not push to Discord)</span>
            </b-form-checkbox>
          </div>
          <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true" class="mt-3">{{ submit.errorInfo }}</b-alert>
        </form>
      </ValidationForm>
    </div>
  </template>
</template>

<script lang="ts">
import { defineComponent } from 'vue';

import { factCheckerClient, gameClient, type EditMasterGameRequest, type MasterGameChangeRequestViewModel, type MasterGameTagViewModel, type MasterGameViewModel } from '@/api/clients';
import { useInterLeagueStore } from '@/store/interLeagueStore';
import DateInput from '@/components/generic/dateInput.vue';
import LoadingSpinner from '@/components/generic/loadingSpinner.vue';
import MasterGameTagSelector from '@/components/shared/masterGameTagSelector.vue';
import { useRequest } from '@/composables/useRequest';

definePage({
  name: 'masterGameEditor',
  path: '/master-game-editor/:mastergameid',
  alias: '/mastergameeditor/:mastergameid',
  meta: {
    title: 'Master Game Editor',
    adminOnly: true
  },
  props: true
});

//The editable fields. Dates are null when cleared, as dateInput gives them.
interface MasterGameEditForm {
  gameName: string;
  estimatedReleaseDate: string;
  releaseDate: string | null;
  minimumReleaseDate: string | null;
  maximumReleaseDate: string | null;
  earlyAccessReleaseDate: string | null;
  internationalReleaseDate: string | null;
  announcementDate: string | null;
  //A number input's value: '' when empty.
  openCriticID: number | '';
  ggToken: string;
  notes: string;
  syncWithExternalAPIs: boolean;
  useSimpleEligibility: boolean;
  delayContention: boolean;
  showNote: boolean;
}

interface MasterGameEditorData {
  masterGame: MasterGameViewModel | null;
  form: MasterGameEditForm | null;
  changeRequest: MasterGameChangeRequestViewModel | null;
  tags: MasterGameTagViewModel[];
  edited: boolean;
  generatedSQL: string;
  minorEdit: boolean;
  clearCriticScore: boolean;
}

//The server's maximum release date for a game with no known latest date.
const noMaximumReleaseDate = '9999-12-31';

function toForm(masterGame: MasterGameViewModel): MasterGameEditForm {
  return {
    gameName: masterGame.gameName,
    estimatedReleaseDate: masterGame.estimatedReleaseDate,
    releaseDate: masterGame.releaseDate ?? null,
    minimumReleaseDate: masterGame.minimumReleaseDate,
    maximumReleaseDate: masterGame.maximumReleaseDate === noMaximumReleaseDate ? null : masterGame.maximumReleaseDate,
    earlyAccessReleaseDate: masterGame.earlyAccessReleaseDate ?? null,
    internationalReleaseDate: masterGame.internationalReleaseDate ?? null,
    announcementDate: masterGame.announcementDate ?? null,
    openCriticID: masterGame.openCriticID ?? '',
    ggToken: masterGame.ggToken ?? '',
    notes: masterGame.notes ?? '',
    syncWithExternalAPIs: masterGame.syncWithExternalAPIs,
    useSimpleEligibility: masterGame.useSimpleEligibility,
    delayContention: masterGame.delayContention,
    showNote: masterGame.showNote
  };
}

export default defineComponent({
  setup() {
    return { load: useRequest(), parse: useRequest(), submit: useRequest() };
  },
  components: {
    DateInput,
    LoadingSpinner,
    MasterGameTagSelector
  },
  props: {
    mastergameid: { type: String, required: true }
  },
  data(): MasterGameEditorData {
    return {
      masterGame: null,
      form: null,
      changeRequest: null,
      tags: [],
      edited: false,
      generatedSQL: '',
      minorEdit: false,
      clearCriticScore: false
    };
  },
  watch: {
    async mastergameid() {
      await this.initializePage();
    }
  },
  async created() {
    await this.initializePage();
  },
  methods: {
    async initializePage(): Promise<void> {
      this.parse.reset();
      this.submit.reset();
      this.masterGame = null;
      this.form = null;
      this.changeRequest = null;
      this.edited = false;
      this.generatedSQL = '';
      this.minorEdit = false;
      this.clearCriticScore = false;

      const masterGameID = this.mastergameid;
      const changeRequestID = this.$route.query.changeRequestID;
      const result = await this.load.makeRequest(async () => {
        const masterGame = await gameClient.masterGame(masterGameID);
        const changeRequest = typeof changeRequestID === 'string' ? await factCheckerClient.getMasterGameChangeRequest(changeRequestID) : null;
        return { masterGame, changeRequest };
      }, 'Something went wrong when loading the master game.');
      if (result.ok) {
        this.masterGame = result.value.masterGame;
        this.form = toForm(result.value.masterGame);
        this.populateTags(result.value.masterGame);
        this.changeRequest = result.value.changeRequest;
      }
    },
    populateTags(masterGame: MasterGameViewModel): void {
      const interLeagueStore = useInterLeagueStore();
      this.tags = interLeagueStore.allTags.filter((x) => masterGame.tags.includes(x.name));
    },
    async parseEstimatedReleaseDate(): Promise<void> {
      const form = this.form;
      if (!form || form.releaseDate || !form.estimatedReleaseDate) {
        return;
      }

      const estimatedReleaseDate = form.estimatedReleaseDate;
      const result = await this.parse.makeRequest(() => factCheckerClient.parseEstimatedDate(estimatedReleaseDate), 'Something went wrong when parsing the estimated release date.');
      if (result.ok) {
        form.minimumReleaseDate = result.value.minimumReleaseDate ?? null;
        form.maximumReleaseDate = result.value.maximumReleaseDate ?? null;
      }
    },
    propagateDate(): void {
      if (!this.form) {
        return;
      }

      this.form.maximumReleaseDate = this.form.releaseDate;
      this.form.minimumReleaseDate = this.form.releaseDate;
      this.form.estimatedReleaseDate = this.form.releaseDate ?? '';
    },
    clearDates(): void {
      if (!this.form) {
        return;
      }

      this.form.releaseDate = null;
      this.form.minimumReleaseDate = null;
      this.form.maximumReleaseDate = null;
      this.form.estimatedReleaseDate = '';
      this.form.internationalReleaseDate = null;
      this.form.announcementDate = null;
      this.form.earlyAccessReleaseDate = null;
    },
    async sendEditMasterGameRequest(): Promise<void> {
      const form = this.form;
      if (!this.masterGame || !form || !form.minimumReleaseDate) {
        return;
      }

      const ggToken = form.ggToken.trim();
      //No critic score is sent, so the server keeps the game's own. The one shown can be its sub-games' average.
      const request: EditMasterGameRequest = {
        masterGameID: this.masterGame.masterGameID,
        gameName: form.gameName,
        estimatedReleaseDate: form.estimatedReleaseDate,
        releaseDate: form.releaseDate ?? undefined,
        minimumReleaseDate: form.minimumReleaseDate,
        maximumReleaseDate: form.maximumReleaseDate ?? undefined,
        earlyAccessReleaseDate: form.earlyAccessReleaseDate ?? undefined,
        internationalReleaseDate: form.internationalReleaseDate ?? undefined,
        announcementDate: form.announcementDate ?? undefined,
        openCriticID: form.openCriticID === '' ? undefined : form.openCriticID,
        ggToken: ggToken || undefined,
        notes: form.notes,
        tags: this.tags.map((x) => x.name),
        syncWithExternalAPIs: form.syncWithExternalAPIs,
        useSimpleEligibility: form.useSimpleEligibility,
        delayContention: form.delayContention,
        showNote: form.showNote,
        clearCriticScore: this.clearCriticScore,
        minorEdit: this.minorEdit
      };

      this.edited = false;
      const result = await this.submit.makeRequest(() => factCheckerClient.editMasterGame(request), 'Something went wrong when editing the master game.');
      if (result.ok) {
        this.masterGame = result.value;
        this.edited = true;
        this.clearCriticScore = false;
        window.scroll({
          top: 0,
          left: 0,
          behavior: 'smooth'
        });
      }
    },
    generateSQL(): void {
      this.generatedSQL = `select * from tbl_mastergame where MasterGameID = '${this.mastergameid}';`;
    }
  }
});
</script>

<style scoped>
.checkbox-label {
  padding-left: 5px;
}

label {
  font-size: 18px;
}

.submit-button {
  display: flex;
  align-items: center;
  gap: 15px;
}
</style>
