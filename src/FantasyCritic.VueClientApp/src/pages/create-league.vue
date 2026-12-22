<template>
  <div class="create-league-page">
    <header class="page-header">
      <h1>Create a League for the {{ initialYear }} season</h1>
    </header>
    <div v-if="possibleLeagueOptions.openYears.length === 0" class="alert alert-warning">
      Unfortunately, leagues cannot be created right now, as the current year is closed and the next year is not open yet. Check Discord for updates.
    </div>
    <form v-else @submit.prevent>
      <leagueCreationStepper
        v-model:page-fields="fields"
        :page-route="{ name: 'createLeague' }"
        saved-form-name="createLeague"
        :form-version="createLeagueFormVersion"
        :year="initialYear"
        resume-question="Do you want to resume creating the league you didn't finish making?"
        create-title="Create League"
        :create="createLeague">
        <template #basics-alert>
          <b-alert v-if="leaguesToRenew.length > 0" id="leaguesToRenew" variant="info" :model-value="true" dismissible @close="leaguesToRenew = []">
            <p>
              This page is used to create a new league. You have at least one league from last year that has not yet been renewed for {{ initialYear }}. Click on
              {{ leaguesToRenew.length === 1 ? ' the button ' : ' one of the buttons ' }} below to be taken to the page to renew that league for {{ initialYear }}. That will keep your years linked
              together.
            </p>
            <div class="button-row">
              <router-link v-for="league in leaguesToRenew" :key="league.leagueID" class="btn btn-primary" :to="{ name: 'renewLeague', params: { leagueid: league.leagueID } }">
                {{ league.leagueName }}
              </router-link>
            </div>
            <p class="mt-3">If creating a fully new league is indeed what you want, disregard this warning.</p>
          </b-alert>
        </template>
        <template #basics>
          <label for="leagueName" class="form-label">League Name</label>
          <ValidationField v-slot="{ errors }" :model-value="fields.leagueName" name="League Name" rules="required">
            <input id="leagueName" v-model="fields.leagueName" name="leagueName" type="text" class="form-control" aria-describedby="leagueName-error" />
            <span id="leagueName-error" class="text-danger">{{ errors[0] }}</span>
          </ValidationField>
        </template>
        <template #multi-draft-note>
          <p>This league will have multiple drafts. You need to add at least two now, but you can add more later.</p>
        </template>
        <template #review-intro>
          <p>
            Take this time to review the settings you have chosen. After you create the league, you will still be able to change these settings, but after you hold your draft, things get harder to
            change, from both a technical and fairness perspective.
          </p>
        </template>
        <template #other-options>
          <section class="topic-break">
            <h2>League Visibility</h2>
            <optionCards v-model="visibility" :options="visibilityOptions" label="League Visibility" hide-label>
              <explainerBox>
                <p>With a public league, everyone will be able to see your league. Players still need to be invited to join. Private leagues can only be viewed by their members.</p>
              </explainerBox>
            </optionCards>
          </section>
          <section class="topic-break">
            <h2>Other Options</h2>
            <b-form-checkbox v-model="fields.customRulesLeague">
              <span class="checkbox-label">Will this league be using a very unique ruleset?</span>
              <p>
                If checked, this league won't affect the site's overall stats. Please use this if you are running a "highly custom" league, such as a league where you are picking the
                <em>worst</em>
                games of the year. If you want to change a custom rules league into a regular league, you'll need to contact us.
              </p>
            </b-form-checkbox>
            <b-form-checkbox v-model="fields.testLeague">
              <span class="checkbox-label">Is this league just for testing purposes?</span>
              <p>If checked, this league won't affect the site's overall stats. Please check this if you are just testing out the site.</p>
            </b-form-checkbox>
            <explainerBox>
              <p>
                The difference between a "Custom Rules League" and a "Test League" is that a "Custom Rules League" will still be listed alongside your normal leagues and you will see upcoming games
                for that league on your home page. There is a dedicated home page tab for test leagues, and the games are not listed in your upcoming games on the home page. You
                <em>are</em>
                allowed to change your "Test League" into a "Custom Rules League", since neither affect the site's stats.
              </p>
            </explainerBox>
          </section>
        </template>
        <template #review-alerts="{ allStepsValid, settingsProblems }">
          <div v-if="!fields.leagueName.trim()" class="alert alert-warning">Can't create league. Make sure all the required fields above are filled out.</div>
          <div v-else-if="settingsProblems.length > 0" class="alert alert-warning">
            <p>Can't create league.</p>
            <ul class="mb-0">
              <li v-for="problem in settingsProblems" :key="problem">{{ problem }}</li>
            </ul>
          </div>
          <div v-else-if="!allStepsValid" class="alert alert-warning">Can't create league. Some of your settings are invalid.</div>
          <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true">{{ submit.errorInfo }}</b-alert>
        </template>
      </leagueCreationStepper>
    </form>
  </div>
</template>
<script lang="ts">
import { defineComponent } from 'vue';
import { mapState } from 'pinia';

import { leagueClient, leagueManagerClient, type CreateLeagueRequest, type DraftSettingsRequest, type LeagueWithStatusViewModel, type LeagueYearSettingsRequest } from '@/api/clients';
import { useInterLeagueStore } from '@/store/interLeagueStore';
import { buildDefaultCreateLeagueFields, createLeagueFormVersion, type CreateLeagueFields } from '@/utilities/leagueCreationForm';
import { getLeaguesToRenew } from '@/utilities/leaguesToRenew';
import ExplainerBox from '@/components/generic/explainerBox.vue';
import OptionCards, { type OptionCard } from '@/components/generic/optionCards.vue';
import LeagueCreationStepper from '@/components/shared/leagueCreationStepper.vue';
import { useRequest } from '@/composables/useRequest';

definePage({
  name: 'createLeague',
  meta: {
    title: 'Create League'
  }
});

type Visibility = 'Public' | 'Private';

const visibilityOptions: OptionCard<Visibility>[] = [
  { value: 'Public', title: 'Public League', icon: 'globe' },
  { value: 'Private', title: 'Private League', icon: 'lock' }
];

interface CreateLeagueData {
  initialYear: number;
  fields: CreateLeagueFields;
  leaguesToRenew: LeagueWithStatusViewModel[];
}

export default defineComponent({
  setup() {
    return { loadLeagues: useRequest(), submit: useRequest(), visibilityOptions, createLeagueFormVersion };
  },
  components: {
    LeagueCreationStepper,
    ExplainerBox,
    OptionCards
  },
  data(): CreateLeagueData {
    return {
      initialYear: Math.max(...useInterLeagueStore().possibleLeagueOptions.openYears),
      fields: buildDefaultCreateLeagueFields(),
      leaguesToRenew: []
    };
  },
  computed: {
    ...mapState(useInterLeagueStore, ['possibleLeagueOptions']),
    visibility: {
      get(): Visibility {
        return this.fields.publicLeague ? 'Public' : 'Private';
      },
      set(value: Visibility): void {
        this.fields.publicLeague = value === 'Public';
      }
    }
  },
  async created() {
    // If this fails, the page only loses its suggestion, so it says nothing.
    const result = await this.loadLeagues.makeRequest(() => leagueClient.myLeagues(undefined), 'Something went wrong when fetching your leagues.');
    if (result.ok) {
      this.leaguesToRenew = getLeaguesToRenew(result.value, this.initialYear);
    }
  },
  methods: {
    async createLeague(leagueYearSettings: LeagueYearSettingsRequest, drafts: DraftSettingsRequest[]): Promise<boolean> {
      const request: CreateLeagueRequest = {
        leagueName: this.fields.leagueName.trim(),
        publicLeague: this.fields.publicLeague,
        testLeague: this.fields.testLeague,
        customRulesLeague: this.fields.customRulesLeague,
        leagueYearSettings,
        drafts
      };

      const result = await this.submit.makeRequest(() => leagueManagerClient.createLeague(request), 'Something went wrong.');
      if (!result.ok) {
        return false;
      }

      this.$router.push({ name: 'league', params: { leagueid: result.value, year: this.initialYear } });
      return true;
    }
  }
});
</script>

<style scoped>
label {
  font-size: 18px;
}

.create-league-page {
  max-width: 62.5rem;
  margin-inline: auto;
}
</style>
