<template>
  <b-modal id="addNewConferenceYear" ref="addNewConferenceYearRef" title="Add New Conference Year" size="lg" @show="initialize">
    <b-alert v-if="load.errorInfo" variant="danger" :model-value="true">{{ load.errorInfo }}</b-alert>
    <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true">{{ submit.errorInfo }}</b-alert>
    <div class="alert alert-info">
      Starting a new year will not impact your current year. You will always be able to access all years of your conference, and starting a new year does not end your current year.
      <br />
      <br />
      Starting the new year will renew your Primary League, and you will be able to choose your settings which will then be applied to any other leagues you renew.
    </div>
    <div class="form-horizontal">
      <div class="form-group">
        <label for="selectedYear" class="control-label">New Year to Play</label>
        <b-form-select id="selectedYear" v-model="selectedYear" class="form-control">
          <template #first>
            <option :value="null">Select a Year</option>
          </template>
          <option v-for="possibleYear in availableYears" :key="possibleYear" :value="possibleYear">{{ possibleYear }}</option>
        </b-form-select>
      </div>
    </div>
    <template #footer>
      <input type="submit" class="btn btn-primary" value="Add New Conference Year" :disabled="!selectedYear || submit.isBusy" @click="addNewYear" />
    </template>
  </b-modal>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapState } from 'pinia';
import type { BModal } from 'bootstrap-vue-next';

import { conferenceClient, type NewConferenceYearRequest } from '@/api/clients';
import { useConferenceStore } from '@/store/conferenceStore';
import { useRequest } from '@/composables/useRequest';

interface AddNewConferenceYearData {
  availableYears: number[];
  selectedYear: number | null;
}

export default defineComponent({
  setup() {
    return { load: useRequest(), submit: useRequest() };
  },
  computed: {
    ...mapState(useConferenceStore, ['requiredConference'])
  },
  data(): AddNewConferenceYearData {
    return {
      availableYears: [],
      selectedYear: null
    };
  },
  methods: {
    async initialize(): Promise<void> {
      this.selectedYear = null;
      this.submit.reset();

      const result = await this.load.makeRequest(() => conferenceClient.availableYears(this.requiredConference.conferenceID), 'Failed to load the years you can start.');
      if (!result.ok) {
        return;
      }
      this.availableYears = result.value;
    },
    async addNewYear(): Promise<void> {
      if (!this.selectedYear) {
        return;
      }

      const request: NewConferenceYearRequest = {
        conferenceID: this.requiredConference.conferenceID,
        year: this.selectedYear
      };
      const primaryLeagueID = this.requiredConference.primaryLeague.leagueID;

      const result = await this.submit.makeRequest(() => conferenceClient.addNewConferenceYear(request), 'Something went wrong when starting the new year.');
      if (!result.ok) {
        return;
      }

      (this.$refs.addNewConferenceYearRef as InstanceType<typeof BModal> | undefined)?.hide();
      await this.$router.push({ name: 'editLeague', params: { leagueid: primaryLeagueID, year: request.year }, query: { freshSettings: 'true' } });
    }
  }
});
</script>
