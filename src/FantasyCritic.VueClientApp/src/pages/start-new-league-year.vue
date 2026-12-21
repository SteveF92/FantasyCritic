<template>
  <div class="start-new-league-year-page">
    <b-alert v-if="load.errorInfo" variant="danger" :model-value="true">{{ load.errorInfo }}</b-alert>
    <template v-else-if="startingPoint">
      <header class="page-header">
        <h1>Renew League for the {{ year }} season</h1>
      </header>
      <form @submit.prevent>
        <leagueCreationStepper
          v-model:page-fields="fields"
          :page-route="{ name: 'startNewLeagueYear', params: { leagueid } }"
          :starting-point="startingPoint"
          :saved-form-name="`startNewLeagueYear:${leagueid}`"
          :form-version="startNewLeagueYearFormVersion"
          :year="year"
          resume-question="You previously started this process but didn't finish. Do you want to resume from where you were?"
          create-title="Start New Year"
          :create="startNewLeagueYear">
          <template #basics>
            <label for="leagueYearName" class="form-label">League Year Name (Optional)</label>
            <input
              id="leagueYearName"
              v-model="fields.leagueYearName"
              name="League Year Name"
              type="text"
              class="form-control"
              placeholder="Leave blank to use the league name"
              aria-describedby="leagueYearName-hint" />
            <p id="leagueYearName-hint">
              If set, this name will be displayed instead of the league name for this specific year only. Some leagues like to have year-specific names as "flavor", but it's entirely optional.
            </p>
          </template>
          <template #multi-draft-note>
            <p>This league will have multiple drafts. You need to add at least two now, but you can add more later.</p>
          </template>
          <template #review-intro>
            <p>
              Take this time to review the settings you have chosen. After you create the new season, you will still be able to change these settings, but after you hold your draft, things get harder
              to change, from both a technical and fairness perspective.
            </p>
          </template>
          <template #review-alerts="{ allStepsValid, settingsProblems }">
            <div v-if="settingsProblems.length > 0" class="alert alert-warning">
              <p>Can't renew league.</p>
              <ul class="mb-0">
                <li v-for="problem in settingsProblems" :key="problem">{{ problem }}</li>
              </ul>
            </div>
            <div v-else-if="!allStepsValid" class="alert alert-warning">Can't renew league. Some of your settings are invalid.</div>
            <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true">{{ submit.errorInfo }}</b-alert>
          </template>
        </leagueCreationStepper>
      </form>
    </template>
    <loadingSpinner v-else />
  </div>
</template>
<script lang="ts">
import { defineComponent } from 'vue';

import { leagueManagerClient, type DraftSettingsRequest, type LeagueYearSettingsRequest, type StartNewLeagueYearRequest } from '@/api/clients';
import {
  buildDefaultStartNewLeagueYearFields,
  startingPointFromResponse,
  startNewLeagueYearFormVersion,
  type LeagueCreationStartingPoint,
  type StartNewLeagueYearFields
} from '@/utilities/leagueCreationForm';
import LoadingSpinner from '@/components/generic/loadingSpinner.vue';
import LeagueCreationStepper from '@/components/shared/leagueCreationStepper.vue';
import { useRequest } from '@/composables/useRequest';

definePage({
  name: 'startNewLeagueYear',
  path: '/start-new-league-year/:leagueid',
  meta: {
    title: 'Start New Year'
  },
  props: true
});

interface StartNewLeagueYearData {
  year: number;
  startingPoint: LeagueCreationStartingPoint | null;
  fields: StartNewLeagueYearFields;
}

// A league's next year, on the create steps, starting from last year's settings and drafts.
export default defineComponent({
  setup() {
    return { load: useRequest(), submit: useRequest(), startNewLeagueYearFormVersion };
  },
  components: {
    LeagueCreationStepper,
    LoadingSpinner
  },
  props: {
    leagueid: { type: String, required: true }
  },
  data(): StartNewLeagueYearData {
    return {
      year: 0,
      startingPoint: null,
      fields: buildDefaultStartNewLeagueYearFields()
    };
  },
  async created() {
    const result = await this.load.makeRequest(() => leagueManagerClient.newLeagueYearStartingPoint(this.leagueid), "Something went wrong when fetching last year's settings.");
    if (!result.ok) {
      return;
    }
    this.year = result.value.year;
    this.startingPoint = startingPointFromResponse(result.value);
  },
  methods: {
    async startNewLeagueYear(leagueYearSettings: LeagueYearSettingsRequest, drafts: DraftSettingsRequest[]): Promise<boolean> {
      const leagueYearName = this.fields.leagueYearName.trim();
      const request: StartNewLeagueYearRequest = {
        leagueID: this.leagueid,
        leagueYearSettings: { ...leagueYearSettings, leagueYearName: leagueYearName || undefined },
        drafts
      };

      const result = await this.submit.makeRequest(() => leagueManagerClient.startNewLeagueYear(request), 'Something went wrong when starting the new year.');
      if (!result.ok) {
        return false;
      }

      this.$router.push({ name: 'league', params: { leagueid: this.leagueid, year: this.year } });
      return true;
    }
  }
});
</script>

<style scoped>
label {
  font-size: 18px;
}

.start-new-league-year-page {
  max-width: 62.5rem;
  margin-inline: auto;
}
</style>
