<template>
  <div class="renew-conference-page">
    <b-alert v-if="load.errorInfo" variant="danger" :model-value="true">{{ load.errorInfo }}</b-alert>
    <template v-else-if="startingPoint && conference">
      <header class="page-header">
        <h1>Renew Conference for the {{ year }} season</h1>
      </header>
      <form @submit.prevent>
        <leagueCreationStepper
          v-model:page-fields="fields"
          :page-route="{ name: 'renewConference', params: { conferenceid } }"
          :starting-point="startingPoint"
          :saved-form-name="`renewConference:${conferenceid}`"
          :form-version="renewConferenceFormVersion"
          :year="year"
          resume-question="You previously started this process but didn't finish. Do you want to resume from where you were?"
          player-count-label="How many players do you think will be in each league in this conference?"
          create-title="Renew Conference"
          :create="renewConference">
          <template #basics-full-width>
            <dl class="label-value-list">
              <div>
                <dt>Conference:</dt>
                <dd>{{ conference.conferenceName }}</dd>
              </div>
              <div>
                <dt>Primary League:</dt>
                <dd>{{ conference.primaryLeague.leagueName }}</dd>
              </div>
            </dl>
            <explainerBox> Starting the new year will renew your Primary League, and you will be able to choose your settings which will then be applied to any other leagues you renew. </explainerBox>
          </template>
          <template #basics>
            <leagueYearNameField v-model="fields.leagueYearName"></leagueYearNameField>
          </template>
          <template #multi-draft-note>
            <p>These leagues will have multiple drafts. You need to add at least two now, but you can add more later.</p>
          </template>
          <template #review-intro>
            <p>
              Take this time to review the settings you have chosen. After you create the new season, you will still be able to change these settings, but after your leagues start drafting, things get
              harder to change, from both a technical and fairness perspective.
            </p>
          </template>
          <template #review-alerts="{ allStepsValid, settingsProblems }">
            <div v-if="settingsProblems.length > 0" class="alert alert-warning">
              <p>Can't renew conference.</p>
              <ul class="mb-0">
                <li v-for="problem in settingsProblems" :key="problem">{{ problem }}</li>
              </ul>
            </div>
            <div v-else-if="!allStepsValid" class="alert alert-warning">Can't renew conference. Some of your settings are invalid.</div>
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

import { conferenceClient, type ConferenceViewModel, type DraftSettingsRequest, type LeagueYearSettingsRequest, type StartNewConferenceYearRequest } from '@/api/clients';
import { buildDefaultRenewLeagueFields, renewConferenceFormVersion, startingPointFromResponse, type LeagueCreationStartingPoint, type RenewLeagueFields } from '@/utilities/leagueCreationForm';
import ExplainerBox from '@/components/generic/explainerBox.vue';
import LoadingSpinner from '@/components/generic/loadingSpinner.vue';
import LeagueYearNameField from '@/components/leagueSettings/leagueYearNameField.vue';
import LeagueCreationStepper from '@/components/shared/leagueCreationStepper.vue';
import { useRequest } from '@/composables/useRequest';

definePage({
  name: 'renewConference',
  path: '/renew-conference/:conferenceid',
  meta: {
    title: 'Renew Conference'
  },
  props: true
});

interface RenewConferenceData {
  year: number;
  conference: ConferenceViewModel | null;
  startingPoint: LeagueCreationStartingPoint | null;
  fields: RenewLeagueFields;
}

// A conference's next year, on the create steps, starting from its primary league's settings and drafts last year. It
// starts the primary league's year too; the other leagues are renewed from the conference page and copy it.
export default defineComponent({
  setup() {
    return { load: useRequest(), submit: useRequest(), renewConferenceFormVersion };
  },
  components: {
    ExplainerBox,
    LeagueCreationStepper,
    LeagueYearNameField,
    LoadingSpinner
  },
  props: {
    conferenceid: { type: String, required: true }
  },
  data(): RenewConferenceData {
    return {
      year: 0,
      conference: null,
      startingPoint: null,
      fields: buildDefaultRenewLeagueFields()
    };
  },
  async created() {
    const result = await this.load.makeRequest(
      () => Promise.all([conferenceClient.newConferenceYearStartingPoint(this.conferenceid), conferenceClient.getConference(this.conferenceid)]),
      "Something went wrong when fetching last year's settings."
    );
    if (!result.ok) {
      return;
    }
    const [startingPoint, conference] = result.value;
    this.year = startingPoint.year;
    this.conference = conference;
    this.startingPoint = startingPointFromResponse(startingPoint);
  },
  methods: {
    async renewConference(leagueYearSettings: LeagueYearSettingsRequest, drafts: DraftSettingsRequest[]): Promise<boolean> {
      const leagueYearName = this.fields.leagueYearName.trim();
      const request: StartNewConferenceYearRequest = {
        conferenceID: this.conferenceid,
        leagueYearSettings: { ...leagueYearSettings, leagueYearName: leagueYearName || undefined },
        drafts
      };

      const result = await this.submit.makeRequest(() => conferenceClient.startNewConferenceYear(request), 'Something went wrong when starting the new year.');
      if (!result.ok) {
        return false;
      }

      this.$router.push({ name: 'conference', params: { conferenceid: this.conferenceid, year: this.year } });
      return true;
    }
  }
});
</script>

<style scoped>
.renew-conference-page {
  max-width: 62.5rem;
  margin-inline: auto;
}
</style>
