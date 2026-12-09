<template>
  <responsiveModal id="addNewConferenceYear" ref="modal" title="Add New Conference Year" no-footer @show="initialize">
    <p>Starting a new year will not impact your current year. You will always be able to access all years of your conference, and starting a new year does not end your current year.</p>
    <p>Starting the new year will renew your Primary League, and you will be able to choose your settings which will then be applied to any other leagues you renew.</p>
    <b-alert v-if="load.errorInfo" variant="danger" :model-value="true">{{ load.errorInfo }}</b-alert>
    <form @submit.prevent="addNewYear">
      <div class="mb-3">
        <label for="selectedYear" class="form-label">New Year to Play</label>
        <b-form-select id="selectedYear" v-model="selectedYear" :disabled="submit.isBusy" @update:model-value="submit.reset()">
          <template #first>
            <option :value="null">Select a Year</option>
          </template>
          <option v-for="possibleYear in availableYears" :key="possibleYear" :value="possibleYear">{{ possibleYear }}</option>
        </b-form-select>
      </div>
      <b-button type="submit" variant="primary" class="w-100" :disabled="!canAddYear">Add New Conference Year</b-button>
    </form>
    <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true" class="mt-3">{{ submit.errorInfo }}</b-alert>
  </responsiveModal>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapState } from 'pinia';

import { conferenceClient, type NewConferenceYearRequest } from '@/api/clients';
import { useConferenceStore } from '@/store/conferenceStore';
import ResponsiveModal from '@/components/generic/responsiveModal.vue';
import { useRequest } from '@/composables/useRequest';

interface AddNewConferenceYearData {
  availableYears: number[];
  selectedYear: number | null;
}

export default defineComponent({
  components: {
    ResponsiveModal
  },
  setup() {
    return { load: useRequest(), submit: useRequest() };
  },
  computed: {
    ...mapState(useConferenceStore, ['requiredConference']),
    canAddYear(): boolean {
      return !!this.selectedYear && !this.submit.isBusy;
    }
  },
  data(): AddNewConferenceYearData {
    return {
      availableYears: [],
      selectedYear: null
    };
  },
  methods: {
    async initialize(): Promise<void> {
      this.availableYears = [];
      this.selectedYear = null;
      this.submit.reset();

      const result = await this.load.makeRequest(() => conferenceClient.availableYears(this.requiredConference.conferenceID), 'Something went wrong when fetching the years you can start.');
      if (!result.ok) {
        return;
      }
      this.availableYears = result.value;
      if (this.availableYears.length > 0) {
        this.selectedYear = Math.max(...this.availableYears);
      }
    },
    async addNewYear(): Promise<void> {
      if (!this.selectedYear || !this.canAddYear) {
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

      (this.$refs.modal as InstanceType<typeof ResponsiveModal> | undefined)?.hide();
      await this.$router.push({ name: 'editLeague', params: { leagueid: primaryLeagueID, year: request.year } });
    }
  }
});
</script>
