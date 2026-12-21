<template>
  <div class="create-conference-page">
    <header class="page-header">
      <h1>Create a Conference for the {{ initialYear }} season</h1>
    </header>
    <div v-if="possibleLeagueOptions.openYears.length === 0" class="alert alert-warning">
      Unfortunately, conferences cannot be created right now, as the current year is closed and the next year is not open yet. Check Discord for updates.
    </div>
    <form v-else @submit.prevent>
      <leagueCreationStepper
        v-model:page-fields="fields"
        :page-route="{ name: 'createConference' }"
        saved-form-name="createConference"
        :form-version="createConferenceFormVersion"
        :year="initialYear"
        resume-question="Do you want to resume creating the conference you didn't finish making?"
        player-count-label="How many players do you think will be in each league in this conference?"
        create-title="Create Conference"
        :create="createConference">
        <template #basics-full-width>
          <explainerBox>Conferences are intended for large groups that do not fit into one league. For more details, see the <a href="/faq#conferences" target="_blank">FAQ page.</a></explainerBox>

          <div class="mb-3">
            <label for="conferenceName" class="form-label">Conference Name</label>
            <ValidationField v-slot="{ errors }" :model-value="fields.conferenceName" name="Conference Name" rules="required">
              <input id="conferenceName" v-model="fields.conferenceName" name="conferenceName" type="text" class="form-control" aria-describedby="conferenceName-error" />
              <span id="conferenceName-error" class="text-danger">{{ errors[0] }}</span>
            </ValidationField>
          </div>

          <explainerBox>
            The first step in setting up a conference is to set up your "primary league". By default, you will be in this league as its league manager. All other leagues that you create in this
            conference will have the same options as this league automatically set.
          </explainerBox>

          <div class="mb-3">
            <label for="primaryLeagueName" class="form-label">Primary League Name</label>
            <ValidationField v-slot="{ errors }" :model-value="fields.primaryLeagueName" name="Primary League Name" rules="required">
              <input id="primaryLeagueName" v-model="fields.primaryLeagueName" name="primaryLeagueName" type="text" class="form-control" aria-describedby="primaryLeagueName-error" />
              <span id="primaryLeagueName-error" class="text-danger">{{ errors[0] }}</span>
            </ValidationField>
          </div>
        </template>
        <template #multi-draft-note>
          <p>These leagues will have multiple drafts. You need to add at least two now, but you can add more later.</p>
        </template>
        <template #review-intro>
          <p>
            Take this time to review the settings you have chosen. After you create the conference, you will still be able to change these settings, but after your leagues start drafting, things get
            harder to change, from both a technical and fairness perspective.
          </p>
        </template>
        <template #other-options>
          <section class="topic-break">
            <h2>Other Options</h2>
            <b-form-checkbox v-model="fields.customRulesConference">
              <span class="checkbox-label">Custom Rules Conference</span>
              <p>
                If checked, all leagues in this conference won't affect the site's overall stats. Please use this if you are running a "highly custom" conference, such as a conference where you are
                picking the
                <em>worst</em>
                games of the year. If you want to change a custom rules conference into a regular conference, you'll need to contact us.
              </p>
            </b-form-checkbox>
          </section>
        </template>
        <template #review-alerts="{ allStepsValid, settingsProblems }">
          <div v-if="!namesFilledIn" class="alert alert-warning">Can't create conference. Make sure all the required fields above are filled out.</div>
          <div v-else-if="settingsProblems.length > 0" class="alert alert-warning">
            <p>Can't create conference.</p>
            <ul class="mb-0">
              <li v-for="problem in settingsProblems" :key="problem">{{ problem }}</li>
            </ul>
          </div>
          <div v-else-if="!allStepsValid" class="alert alert-warning">Can't create conference. Some of your settings are invalid.</div>
          <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true">{{ submit.errorInfo }}</b-alert>
        </template>
      </leagueCreationStepper>
    </form>
  </div>
</template>
<script lang="ts">
import { defineComponent } from 'vue';
import { mapState } from 'pinia';

import { conferenceClient, type CreateConferenceRequest, type DraftSettingsRequest, type LeagueYearSettingsRequest } from '@/api/clients';
import { useInterLeagueStore } from '@/store/interLeagueStore';
import { buildDefaultCreateConferenceFields, createConferenceFormVersion, type CreateConferenceFields } from '@/utilities/leagueCreationForm';
import ExplainerBox from '@/components/generic/explainerBox.vue';
import LeagueCreationStepper from '@/components/shared/leagueCreationStepper.vue';
import { useRequest } from '@/composables/useRequest';

definePage({
  name: 'createConference',
  meta: {
    title: 'Create Conference'
  }
});

interface CreateConferenceData {
  initialYear: number;
  fields: CreateConferenceFields;
}

export default defineComponent({
  setup() {
    return { submit: useRequest(), createConferenceFormVersion };
  },
  components: {
    LeagueCreationStepper,
    ExplainerBox
  },
  data(): CreateConferenceData {
    return {
      initialYear: Math.max(...useInterLeagueStore().possibleLeagueOptions.openYears),
      fields: buildDefaultCreateConferenceFields()
    };
  },
  computed: {
    ...mapState(useInterLeagueStore, ['possibleLeagueOptions']),
    namesFilledIn(): boolean {
      return !!this.fields.conferenceName.trim() && !!this.fields.primaryLeagueName.trim();
    }
  },
  methods: {
    async createConference(leagueYearSettings: LeagueYearSettingsRequest, drafts: DraftSettingsRequest[]): Promise<boolean> {
      const request: CreateConferenceRequest = {
        conferenceName: this.fields.conferenceName.trim(),
        primaryLeagueName: this.fields.primaryLeagueName.trim(),
        customRulesConference: this.fields.customRulesConference,
        leagueYearSettings,
        drafts
      };

      const result = await this.submit.makeRequest(() => conferenceClient.createConference(request), 'Something went wrong.');
      if (!result.ok) {
        return false;
      }

      this.$router.push({ name: 'conference', params: { conferenceid: result.value, year: this.initialYear } });
      return true;
    }
  }
});
</script>

<style scoped>
label {
  font-size: 18px;
}

.create-conference-page {
  max-width: 62.5rem;
  margin-inline: auto;
}
</style>
