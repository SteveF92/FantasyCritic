<template>
  <header class="page-header">
    <div>
      <h1>Create Master Game</h1>
      <div class="d-flex flex-wrap column-gap-3">
        <router-link :to="{ name: 'activeMasterGameRequests' }"><span aria-hidden="true">←</span> Back to Master Game requests</router-link>
        <router-link :to="{ name: 'adminConsole' }">Admin Console</router-link>
      </div>
    </div>
  </header>
  <div v-if="createdGame" class="alert alert-success" role="alert">
    Master Game created: {{ createdGame.masterGameID }}
    <span class="button-row d-inline-flex ms-2">
      <b-button variant="info" size="sm" @click="copyMasterGameID">Copy</b-button>
      <b-button variant="warning" size="sm" :to="{ name: 'masterGameEditor', params: { mastergameid: createdGame.masterGameID } }">Edit Master Game</b-button>
    </span>
  </div>
  <b-alert v-if="load.errorInfo" variant="danger" :model-value="true">{{ load.errorInfo }}</b-alert>
  <section v-if="openCriticLink || steamID || ggLink">
    <h2>Links</h2>
    <ul>
      <li>
        <a v-if="openCriticLink" :href="openCriticLink" target="_blank">
          OpenCritic Link
          <font-awesome-icon icon="external-link-alt" />
        </a>
        <span v-else>No OpenCritic Link</span>
      </li>
      <li>
        <a v-if="steamID" :href="steamLink" target="_blank">
          Steam Link
          <font-awesome-icon icon="external-link-alt" />
        </a>
        <span v-else>No Steam Link</span>
      </li>
      <li>
        <a v-if="ggLink" :href="ggLink" target="_blank">
          GG| Link
          <font-awesome-icon icon="external-link-alt" />
        </a>
        <span v-else>No GG| Link</span>
      </li>
    </ul>
    <hr />
  </section>
  <section v-if="request?.requestNote" class="text-well mb-3">
    <h2>Request Note</h2>
    <p>{{ request.requestNote }}</p>
  </section>
  <section v-if="requestingPlayerLeagues.length > 0" class="text-well mb-3">
    <h2>League Options for Requesting Player</h2>
    <ul>
      <li v-for="(league, index) in requestingPlayerLeagues" :key="league.key">
        League {{ index + 1 }}
        <router-link :to="{ name: 'league', params: { leagueid: league.options.leagueID, year: league.options.year } }" class="league-link">(Link)</router-link>
        <template v-if="league.supportedYear">
          <button v-b-modal="`leagueOptionsModal_${league.key}`" type="button" class="link-button">(Settings)</button>
          <leagueOptionsModal :league-year-options="league.options" :supported-year="league.supportedYear"></leagueOptionsModal>
        </template>
      </li>
    </ul>
  </section>
  <div class="text-well">
    <ValidationForm v-slot="{ meta }" as="">
      <form @submit.prevent="createMasterGame">
        <div class="mb-3">
          <label for="gameName" class="form-label">Game Name</label>
          <ValidationField v-slot="{ errors }" :model-value="gameName" name="Game Name" rules="required">
            <input id="gameName" v-model="gameName" name="Game Name" type="text" class="form-control" aria-describedby="gameName-error" />
            <span id="gameName-error" class="text-danger">{{ errors[0] }}</span>
          </ValidationField>
        </div>

        <div class="mb-3">
          <label for="releaseDate" class="form-label">Release Date</label>
          <dateInput id="releaseDate" v-model="releaseDate" />
        </div>

        <div class="button-row mb-3">
          <b-button variant="info" size="sm" @click="propagateDate">Propagate Date</b-button>
          <b-button variant="info" size="sm" @click="parseEstimatedReleaseDate">Parse Estimated</b-button>
          <b-button variant="warning" size="sm" @click="clearDates">Clear Dates</b-button>
        </div>
        <b-alert v-if="parse.errorInfo" variant="danger" :model-value="true">{{ parse.errorInfo }}</b-alert>

        <div class="mb-3">
          <label for="estimatedReleaseDate" class="form-label">Estimated Release Date</label>
          <input id="estimatedReleaseDate" v-model="estimatedReleaseDate" name="estimatedReleaseDate" class="form-control" />
        </div>
        <div class="mb-3">
          <label for="minimumReleaseDate" class="form-label">Minimum Release Date</label>
          <dateInput id="minimumReleaseDate" v-model="minimumReleaseDate" />
        </div>
        <div class="mb-3">
          <label for="maximumReleaseDate" class="form-label">Maximum Release Date</label>
          <dateInput id="maximumReleaseDate" v-model="maximumReleaseDate" />
        </div>
        <div class="mb-3">
          <label for="earlyAccessReleaseDate" class="form-label">Early Access Release Date</label>
          <dateInput id="earlyAccessReleaseDate" v-model="earlyAccessReleaseDate" />
        </div>
        <div class="mb-3">
          <label for="internationalReleaseDate" class="form-label">International Release Date</label>
          <dateInput id="internationalReleaseDate" v-model="internationalReleaseDate" />
        </div>

        <div class="mb-3">
          <label for="openCriticID" class="form-label">OpenCritic ID</label>
          <input id="openCriticID" v-model="openCriticID" name="openCriticID" type="number" class="form-control" />
        </div>

        <div class="mb-3">
          <label for="ggToken" class="form-label">GG| Token</label>
          <input id="ggToken" v-model="ggToken" name="ggToken" class="form-control" />
        </div>

        <div class="mb-3">
          <label for="tags" class="form-label">Tags</label>
          <masterGameTagSelector id="tags" v-model="tags" include-system></masterGameTagSelector>
        </div>

        <div class="mb-3">
          <label for="notes" class="form-label">Other Notes</label>
          <input id="notes" v-model="notes" name="notes" class="form-control" />
        </div>

        <div class="mb-3">
          <input type="submit" class="btn btn-primary" value="Submit" :disabled="!meta.valid || submit.isBusy || alreadyCreated" />
        </div>
        <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true">{{ submit.errorInfo }}</b-alert>
      </form>
    </ValidationForm>
  </div>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapState } from 'pinia';

import {
  factCheckerClient,
  type CreateMasterGameRequest,
  type LeagueYearSettingsResponse,
  type MasterGameRequestViewModel,
  type MasterGameTagViewModel,
  type MasterGameViewModel,
  type SupportedYearViewModel
} from '@/api/clients';
import { useInterLeagueStore } from '@/store/interLeagueStore';
import { getGGLinkForGame } from '@/utilities/ggLinks';
import { openCriticLink } from '@/utilities/openCriticLinks';
import { makeToast } from '@/utilities/toast';
import DateInput from '@/components/generic/dateInput.vue';
import LeagueOptionsModal from '@/components/leagueSettings/modals/leagueOptionsModal.vue';
import MasterGameTagSelector from '@/components/shared/masterGameTagSelector.vue';
import { useRequest } from '@/composables/useRequest';

definePage({
  name: 'masterGameCreator',
  meta: {
    title: 'Master Game Creator',
    adminOnly: true
  }
});

interface RequestingPlayerLeague {
  key: string;
  options: LeagueYearSettingsResponse;
  //Undefined when the league's year is no longer a supported year, so there are no settings to show.
  supportedYear: SupportedYearViewModel | undefined;
}

interface MasterGameCreatorData {
  createdGame: MasterGameViewModel | null;
  lastCreateRequest: CreateMasterGameRequest | null;
  request: MasterGameRequestViewModel | null;
  //A number input's value: '' when empty.
  openCriticID: number | '';
  ggToken: string;
  gameName: string;
  estimatedReleaseDate: string;
  minimumReleaseDate: string | null;
  maximumReleaseDate: string | null;
  earlyAccessReleaseDate: string | null;
  internationalReleaseDate: string | null;
  releaseDate: string | null;
  notes: string;
  tags: MasterGameTagViewModel[];
}

export default defineComponent({
  setup() {
    return { load: useRequest(), parse: useRequest(), submit: useRequest() };
  },
  components: {
    DateInput,
    MasterGameTagSelector,
    LeagueOptionsModal
  },
  data(): MasterGameCreatorData {
    return {
      createdGame: null,
      lastCreateRequest: null,
      request: null,
      openCriticID: '',
      ggToken: '',
      gameName: '',
      estimatedReleaseDate: '',
      minimumReleaseDate: null,
      maximumReleaseDate: null,
      earlyAccessReleaseDate: null,
      internationalReleaseDate: null,
      releaseDate: null,
      notes: '',
      tags: []
    };
  },
  computed: {
    ...mapState(useInterLeagueStore, ['supportedYears']),
    steamID(): number | undefined {
      return this.request?.steamID;
    },
    openCriticLink(): string | undefined {
      return openCriticLink({ openCriticID: this.openCriticID || null });
    },
    steamLink(): string {
      return `https://store.steampowered.com/app/${this.steamID}`;
    },
    ggLink(): string | undefined {
      return getGGLinkForGame({ ggToken: this.ggToken }) ?? undefined;
    },
    createRequest(): CreateMasterGameRequest {
      const ggToken = this.ggToken.trim();
      return {
        gameName: this.gameName,
        estimatedReleaseDate: this.estimatedReleaseDate,
        minimumReleaseDate: this.minimumReleaseDate ?? undefined,
        maximumReleaseDate: this.maximumReleaseDate ?? undefined,
        earlyAccessReleaseDate: this.earlyAccessReleaseDate ?? undefined,
        internationalReleaseDate: this.internationalReleaseDate ?? undefined,
        releaseDate: this.releaseDate ?? undefined,
        openCriticID: this.openCriticID === '' ? undefined : this.openCriticID,
        ggToken: ggToken || undefined,
        tags: this.tags.map((x) => x.name),
        notes: this.notes,
        //The server's defaults for a new game.
        syncWithExternalAPIs: true,
        useSimpleEligibility: false,
        delayContention: false,
        showNote: false
      };
    },
    //The form keeps its values once the game is created, so it can't be sent again until one of them changes.
    alreadyCreated(): boolean {
      return !!this.lastCreateRequest && JSON.stringify(this.createRequest) === JSON.stringify(this.lastCreateRequest);
    },
    requestingPlayerLeagues(): RequestingPlayerLeague[] {
      if (!this.request) {
        return [];
      }

      return this.request.leagueOptionsForRequestingPlayer.map((options) => ({
        key: `${options.leagueID}-${options.year}`,
        options,
        supportedYear: this.supportedYears.find((x) => x.year === options.year)
      }));
    }
  },
  async created() {
    await this.fetchRequest();
    await this.parseEstimatedReleaseDate();
  },
  methods: {
    async createMasterGame(): Promise<void> {
      if (this.alreadyCreated) {
        return;
      }

      this.createdGame = null;
      const request = this.createRequest;
      const result = await this.submit.makeRequest(() => factCheckerClient.createMasterGame(request), 'Something went wrong when creating the master game.');
      if (result.ok) {
        this.createdGame = result.value;
        this.lastCreateRequest = request;
        window.scroll({
          top: 0,
          left: 0,
          behavior: 'smooth'
        });
      }
    },
    async copyMasterGameID(): Promise<void> {
      if (!this.createdGame) {
        return;
      }

      await navigator.clipboard.writeText(this.createdGame.masterGameID);
      makeToast('Master Game ID copied to clipboard.');
    },
    async parseEstimatedReleaseDate(): Promise<void> {
      if (this.releaseDate || !this.estimatedReleaseDate) {
        return;
      }

      const estimatedReleaseDate = this.estimatedReleaseDate;
      const result = await this.parse.makeRequest(() => factCheckerClient.parseEstimatedDate(estimatedReleaseDate), 'Something went wrong when parsing the estimated release date.');
      if (result.ok) {
        this.minimumReleaseDate = result.value.minimumReleaseDate ?? null;
        this.maximumReleaseDate = result.value.maximumReleaseDate ?? null;
      }
    },
    async fetchRequest(): Promise<void> {
      const requestID = this.$route.query.requestID;
      if (typeof requestID !== 'string') {
        return;
      }

      const result = await this.load.makeRequest(() => factCheckerClient.getMasterGameRequest(requestID), 'Something went wrong when loading the request.');
      if (result.ok) {
        const request = result.value;
        this.request = request;
        this.gameName = request.gameName;
        this.estimatedReleaseDate = request.estimatedReleaseDate;
        if (request.releaseDate) {
          this.releaseDate = request.releaseDate;
          this.minimumReleaseDate = request.releaseDate;
          this.maximumReleaseDate = request.releaseDate;
        }
        this.openCriticID = request.openCriticID ?? '';
        this.ggToken = request.ggToken ?? '';
      }
    },
    propagateDate(): void {
      this.maximumReleaseDate = this.releaseDate;
      this.minimumReleaseDate = this.releaseDate;
      this.estimatedReleaseDate = this.releaseDate ?? '';
    },
    clearDates(): void {
      this.releaseDate = null;
      this.minimumReleaseDate = null;
      this.maximumReleaseDate = null;
      this.estimatedReleaseDate = '';
      this.internationalReleaseDate = null;
      this.earlyAccessReleaseDate = null;
    }
  }
});
</script>

<style scoped>
label {
  font-size: 18px;
}

.league-link {
  margin-right: 5px;
}
</style>
