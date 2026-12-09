<template>
  <responsiveModal id="renewLeagueForNewYear" ref="modal" title="Renew League for New Year" no-footer @show="initialize">
    <p>Renewing a league for {{ requiredConferenceYear.year }} will use the settings you have chosen for the Primary League.</p>
    <p>By default, the league will keep the same players as were in it last year. You can adjust this before you start the draft.</p>

    <b-alert v-if="load.errorInfo" variant="danger" :model-value="true">{{ load.errorInfo }}</b-alert>
    <loadingSpinner v-else-if="!renewableLeagues" />
    <div v-else-if="renewableLeagues.length === 0" class="alert alert-info mb-0">Every league in this conference is already renewed for {{ requiredConferenceYear.year }}.</div>
    <form v-else @submit.prevent="renewLeague">
      <div class="mb-3">
        <label for="renewLeague" class="form-label">League</label>
        <b-form-select id="renewLeague" v-model="selectedLeagueID" :disabled="submit.isBusy" @update:model-value="submit.reset()">
          <option v-for="league in renewableLeagues" :key="league.leagueID" :value="league.leagueID">
            {{ league.leagueName }}
          </option>
        </b-form-select>
      </div>
      <b-button type="submit" variant="primary" class="w-100" :disabled="!canRenew">Renew League</b-button>
    </form>
    <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true" class="mt-3">{{ submit.errorInfo }}</b-alert>
  </responsiveModal>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapActions, mapState } from 'pinia';

import { conferenceClient, type AddNewLeagueYearRequest, type ConferenceLeagueViewModel } from '@/api/clients';
import { useConferenceStore } from '@/store/conferenceStore';
import LoadingSpinner from '@/components/generic/loadingSpinner.vue';
import ResponsiveModal from '@/components/generic/responsiveModal.vue';
import { useRequest } from '@/composables/useRequest';

interface RenewLeagueForNewYearData {
  // Null until they're loaded.
  renewableLeagues: ConferenceLeagueViewModel[] | null;
  selectedLeagueID: string | null;
}

export default defineComponent({
  components: {
    LoadingSpinner,
    ResponsiveModal
  },
  setup() {
    return { load: useRequest(), submit: useRequest() };
  },
  computed: {
    ...mapState(useConferenceStore, ['requiredConference', 'requiredConferenceYear']),
    canRenew(): boolean {
      return !!this.selectedLeagueID && !this.submit.isBusy;
    }
  },
  data(): RenewLeagueForNewYearData {
    return {
      renewableLeagues: null,
      selectedLeagueID: null
    };
  },
  methods: {
    ...mapActions(useConferenceStore, ['notifyAction']),
    async initialize(): Promise<void> {
      this.renewableLeagues = null;
      this.selectedLeagueID = null;
      this.submit.reset();

      // The conference year only has the leagues already playing this year, so the full list comes from the conference.
      const result = await this.load.makeRequest(() => conferenceClient.getConference(this.requiredConference.conferenceID), 'Something went wrong when fetching the leagues in this conference.');
      if (!result.ok) {
        return;
      }
      const leaguesAlreadyRenewed = this.requiredConferenceYear.leagueYears.map((x) => x.leagueID);
      this.renewableLeagues = result.value.leaguesInConference.filter((x) => !leaguesAlreadyRenewed.includes(x.leagueID));
    },
    async renewLeague(): Promise<void> {
      if (!this.selectedLeagueID || !this.canRenew) {
        return;
      }

      const request: AddNewLeagueYearRequest = {
        conferenceID: this.requiredConference.conferenceID,
        year: this.requiredConferenceYear.year,
        leagueID: this.selectedLeagueID
      };

      const result = await this.submit.makeRequest(() => conferenceClient.addNewLeagueYear(request), 'Something went wrong when renewing the league.');
      if (!result.ok) {
        return;
      }

      (this.$refs.modal as InstanceType<typeof ResponsiveModal> | undefined)?.hide();
      await this.notifyAction(`League has been renewed for ${request.year}.`);
    }
  }
});
</script>
