<template>
  <responsiveModal id="add-new-league-year-form" ref="modal" title="Start New Year" no-footer @show="initialize">
    <p>Starting a new year will not impact your current year. You will always be able to access all years of your league, and starting a new year does not end your current year.</p>
    <b-alert v-if="load.errorInfo" variant="danger" :model-value="true">{{ load.errorInfo }}</b-alert>
    <form @submit.prevent="addNewLeagueYear">
      <div class="mb-3">
        <label for="selectedYear" class="form-label">New Year to Play</label>
        <b-form-select id="selectedYear" v-model="selectedYear" :disabled="submit.isBusy" @update:model-value="submit.reset()">
          <template #first>
            <option :value="null">Select a Year</option>
          </template>
          <option v-for="possibleYear in availableYears" :key="possibleYear" :value="possibleYear">{{ possibleYear }}</option>
        </b-form-select>
      </div>
      <b-button type="submit" variant="primary" class="w-100" :disabled="!canStartYear">Start New Year</b-button>
    </form>
    <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true" class="mt-3">{{ submit.errorInfo }}</b-alert>
  </responsiveModal>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapState } from 'pinia';

import { leagueManagerClient, type NewLeagueYearRequest } from '@/api/clients';
import { useLeagueStore } from '@/store/leagueStore';
import ResponsiveModal from '@/components/generic/responsiveModal.vue';
import { useRequest } from '@/composables/useRequest';

interface AddNewLeagueYearFormData {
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
    ...mapState(useLeagueStore, ['requiredLeague']),
    canStartYear(): boolean {
      return !!this.selectedYear && !this.submit.isBusy;
    }
  },
  data(): AddNewLeagueYearFormData {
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

      const result = await this.load.makeRequest(() => leagueManagerClient.availableYears(this.requiredLeague.leagueID), 'Failed to load the years you can start.');
      if (!result.ok) {
        return;
      }
      this.availableYears = result.value;
      if (this.availableYears.length > 0) {
        this.selectedYear = Math.max(...this.availableYears);
      }
    },
    async addNewLeagueYear(): Promise<void> {
      if (!this.selectedYear || !this.canStartYear) {
        return;
      }

      const request: NewLeagueYearRequest = {
        leagueID: this.requiredLeague.leagueID,
        year: this.selectedYear
      };

      const result = await this.submit.makeRequest(() => leagueManagerClient.addNewLeagueYear(request), 'Something went wrong when starting the new year.');
      if (!result.ok) {
        return;
      }

      (this.$refs.modal as InstanceType<typeof ResponsiveModal> | undefined)?.hide();
      await this.$router.push({ name: 'editLeague', params: { leagueid: request.leagueID, year: request.year } });
    }
  }
});
</script>
