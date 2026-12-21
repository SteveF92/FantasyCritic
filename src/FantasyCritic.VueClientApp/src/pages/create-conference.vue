<template>
  <header class="page-header">
    <h1>Create a Conference</h1>
  </header>
  <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true">{{ submit.errorInfo }}</b-alert>
  <div v-if="possibleLeagueOptions.openYears.length === 0" class="alert alert-warning">
    Unfortunately, conferences cannot be created right now, as the current year is closed and the next year is not open yet. Check Discord for updates.
  </div>
  <form v-else @submit.prevent>
    <div class="alert alert-info">Conferences are intended for large groups that do not fit into one league. For more details, see the FAQ page.</div>
    <section class="text-well">
      <h2>Basic Settings</h2>
      <div class="mb-3">
        <label for="conferenceName" class="form-label">Conference Name</label>
        <ValidationField v-slot="{ errors }" :model-value="conferenceName" name="Conference Name" rules="required">
          <input id="conferenceName" v-model="conferenceName" name="conferenceName" type="text" class="form-control" aria-describedby="conferenceName-error" />
          <span id="conferenceName-error" class="text-danger">{{ errors[0] }}</span>
        </ValidationField>
      </div>

      <div class="alert alert-info">
        The first step in setting up a conference is to set up your "primary league". By default, you will be in this league as its league manager. All other leagues that you create in this conference
        will have the same options as this league automatically set.
      </div>

      <div class="mb-3">
        <label for="primaryLeagueName" class="form-label">Primary League Name</label>
        <ValidationField v-slot="{ errors }" :model-value="primaryLeagueName" name="Primary League Name" rules="required">
          <input id="primaryLeagueName" v-model="primaryLeagueName" name="primaryLeagueName" type="text" class="form-control" aria-describedby="primaryLeagueName-error" />
          <span id="primaryLeagueName-error" class="text-danger">{{ errors[0] }}</span>
        </ValidationField>
      </div>
      <div class="mb-3 topic-break">
        <label for="initialYear" class="form-label">Year to Play</label>
        <p>The best time to start a game is at the beginning of the year, the earlier the better. You are free to start playing as early as the December before the new year begins.</p>
        <select id="initialYear" v-model="initialYear" class="form-select" :disabled="presetSelected">
          <option v-for="possibleYear in possibleLeagueOptions.openYears" :key="possibleYear" :value="possibleYear">{{ possibleYear }}</option>
        </select>
      </div>
    </section>

    <div v-if="readyToSetupLeagueYear && !presetSelected" class="text-well topic-break">
      <leagueCreationPresets v-model="presetInput" player-count-label="How many players do you think will be in each league in this conference?"></leagueCreationPresets>
      <div class="preset-step">
        <div class="alert alert-info preset-step-copy">These settings are just to provide a baseline, you'll be able to fine tune your settings in the next step.</div>
        <b-button variant="primary" :disabled="!playerCountIsValid(presetInput.playerCount)" @click="lockPresets">Select Preset</b-button>
      </div>
    </div>

    <template v-if="presetSelected">
      <div class="text-well topic-break">
        <div class="preset-step">
          <div class="alert alert-info preset-step-copy">
            The following settings are our recommendation for a
            <span class="selected-preset-option text-bg-primary">{{ presetInput.experienceLevel }}</span>
            level,
            <span class="selected-preset-option text-bg-primary">{{ presetInput.playerCount }}</span>
            player per league conference in
            <span class="selected-preset-option text-bg-primary">{{ presetInput.gameMode }}</span>
            mode, but you are free to change them.
          </div>
          <b-button variant="secondary" @click="unlockPresets">Select a different preset</b-button>
        </div>
        <leagueRosterSettings v-model="leagueYearSettings" :game-mode="presetInput.gameMode"></leagueRosterSettings>
        <section v-if="presetInput.gameMode !== 'One Shot'" class="topic-break">
          <h2>Draft Settings</h2>
          <div v-if="presetInput.gameMode === 'Multi Draft'" class="alert alert-info">These leagues will have multiple drafts. You need to add at least two now, but you can add more later.</div>
          <DraftCreationSettings
            v-model="drafts"
            :standard-games="leagueYearSettings.slots.standardGameSlots.length"
            :game-mode="presetInput.gameMode"
            :bids-only-before-next-scheduled-draft="leagueYearSettings.enableBids && leagueYearSettings.bidsOnlyBeforeNextScheduledDraft"></DraftCreationSettings>
          <b-alert v-if="draftDatesProblem" variant="warning" :model-value="true">{{ draftDatesProblem }}</b-alert>
        </section>
        <leagueInSeasonSettings v-model="leagueYearSettings" class="topic-break" :game-mode="presetInput.gameMode" :is-multi-draft="presetInput.gameMode === 'Multi Draft'"></leagueInSeasonSettings>
        <leagueAdvancedSettings v-model="leagueYearSettings" class="topic-break" :year="initialYear" :game-mode="presetInput.gameMode"></leagueAdvancedSettings>
      </div>

      <template v-if="leagueYearIsValid || leagueYearEverValid">
        <section class="text-well topic-break">
          <h2>Other Options</h2>
          <div>
            <b-form-checkbox v-model="customRulesConference">
              <span class="checkbox-label">Custom Rules Conference</span>
              <p>
                If checked, all leagues in this conference won't affect the site's overall stats. Please use this if you are running a "highly custom" conference, such as a conference where you are
                picking the
                <em>worst</em>
                games of the year. If you want to change a custom rules conference into a regular conference, you'll need to contact us.
              </p>
            </b-form-checkbox>
          </div>
        </section>

        <div class="alert alert-info topic-break">Reminder: All of these settings can always be changed later.</div>

        <div v-if="!readyToSetupLeagueYear" class="alert alert-warning">Can't create conference. Make sure all the required fields above are filled out.</div>
        <div v-else-if="settingsProblems.length > 0" class="alert alert-warning">
          <p>Can't create conference.</p>
          <ul class="mb-0">
            <li v-for="problem in settingsProblems" :key="problem">{{ problem }}</li>
          </ul>
        </div>
        <div v-else-if="!formMeta.valid" class="alert alert-warning">Can't create conference. Some of your settings are invalid.</div>

        <div class="mb-3">
          <b-button class="col-10 offset-1" variant="primary" :disabled="!leagueYearIsValid || submit.isBusy" @click="postRequest">Create Conference</b-button>
        </div>
      </template>
    </template>
  </form>
</template>
<script lang="ts">
import { defineComponent } from 'vue';
import { mapState } from 'pinia';

import { conferenceClient, type CreateConferenceRequest, type DraftSettingsRequest, type LeagueYearSettingsRequest } from '@/api/clients';
import { useInterLeagueStore } from '@/store/interLeagueStore';
import { buildOneShotDraft, computePreset, defaultNumberOfDrafts, playerCountIsValid, type GameMode, type PresetInput } from '@/utilities/leagueCreationPresets';
import { draftDatesProblem, draftSettingsProblems } from '@/utilities/leagueSettingsValidation';
import DraftCreationSettings from '@/components/leagueSettings/DraftCreationSettings.vue';
import LeagueAdvancedSettings from '@/components/leagueSettings/leagueAdvancedSettings.vue';
import LeagueCreationPresets from '@/components/leagueSettings/leagueCreationPresets.vue';
import LeagueInSeasonSettings from '@/components/leagueSettings/leagueInSeasonSettings.vue';
import LeagueRosterSettings from '@/components/leagueSettings/leagueRosterSettings.vue';
import { useRequest } from '@/composables/useRequest';
import { useValidationForm } from '@/validation';

definePage({
  name: 'createConference',
  meta: {
    title: 'Create Conference'
  }
});

interface CreateConferenceData {
  conferenceName: string;
  primaryLeagueName: string;
  initialYear: number;
  leagueYearSettings: LeagueYearSettingsRequest;
  drafts: DraftSettingsRequest[];
  presetInput: PresetInput;
  presetSelected: boolean;
  customRulesConference: boolean;
  leagueYearEverValid: boolean;
}

export default defineComponent({
  setup() {
    const { meta: formMeta } = useValidationForm();
    return { submit: useRequest(), formMeta };
  },
  components: {
    LeagueRosterSettings,
    LeagueInSeasonSettings,
    LeagueAdvancedSettings,
    LeagueCreationPresets,
    DraftCreationSettings
  },
  data(): CreateConferenceData {
    const initialYear = Math.max(...useInterLeagueStore().possibleLeagueOptions.openYears);
    const defaultGameMode = 'Standard';
    const defaultExperienceLevel = 'Standard';
    //We don't actually want to show a default number of players, but we have to choose something here to get default values for everything.
    //The code is just simpler if we can always assume that leagueYearSettings is valid.
    const defaultNumberOfPlayers = 10;
    const defaultSettings = computePreset(defaultGameMode, defaultExperienceLevel, defaultNumberOfPlayers, initialYear);

    return {
      conferenceName: '',
      primaryLeagueName: '',
      initialYear: initialYear,
      leagueYearSettings: defaultSettings.settings,
      drafts: defaultSettings.drafts,
      presetInput: { playerCount: undefined, gameMode: defaultGameMode, experienceLevel: defaultExperienceLevel, numberOfDrafts: defaultNumberOfDrafts },
      presetSelected: false,
      customRulesConference: false,
      leagueYearEverValid: false
    };
  },
  computed: {
    ...mapState(useInterLeagueStore, ['possibleLeagueOptions']),
    readyToSetupLeagueYear(): boolean {
      return !!this.conferenceName.trim() && !!this.primaryLeagueName.trim();
    },
    draftDatesProblem(): string | null {
      return draftDatesProblem(this.leagueYearSettings, this.presetInput.gameMode, this.drafts);
    },
    settingsProblems(): string[] {
      return draftSettingsProblems(this.leagueYearSettings, this.presetInput.gameMode, this.drafts);
    },
    leagueYearIsValid(): boolean {
      return this.readyToSetupLeagueYear && this.formMeta.valid && this.settingsProblems.length === 0;
    }
  },
  watch: {
    leagueYearIsValid: function (newValue: boolean) {
      if (newValue) {
        this.leagueYearEverValid = true;
      }
    },
    leagueYearSettings: {
      handler() {
        this.syncOneShotDrafts(this.presetInput.gameMode);
      }
    }
  },
  methods: {
    playerCountIsValid,
    syncOneShotDrafts(gameMode: GameMode): void {
      if (gameMode !== 'One Shot') {
        return;
      }
      this.drafts = [buildOneShotDraft(this.leagueYearSettings.slots.standardGameSlots.length, this.leagueYearSettings.slots.counterPickSlots.length)];
    },
    lockPresets() {
      if (!playerCountIsValid(this.presetInput.playerCount)) return;
      const presetValues = computePreset(this.presetInput.gameMode, this.presetInput.experienceLevel, this.presetInput.playerCount, this.initialYear, this.presetInput.numberOfDrafts);
      this.leagueYearSettings = presetValues.settings;
      this.drafts = presetValues.drafts;
      this.presetSelected = true;
    },
    unlockPresets() {
      this.presetSelected = false;
    },
    async postRequest(): Promise<void> {
      if (!this.leagueYearIsValid) {
        return;
      }

      const request: CreateConferenceRequest = {
        conferenceName: this.conferenceName.trim(),
        primaryLeagueName: this.primaryLeagueName.trim(),
        customRulesConference: this.customRulesConference,
        leagueYearSettings: this.leagueYearSettings,
        drafts: this.drafts
      };

      const result = await this.submit.makeRequest(() => conferenceClient.createConference(request), 'Something went wrong.');
      if (!result.ok) {
        window.scroll({
          top: 0,
          left: 0,
          behavior: 'smooth'
        });
        return;
      }

      const newConferenceID = result.value;
      this.$router.push({ name: 'conference', params: { conferenceid: newConferenceID, year: this.initialYear } });
    }
  }
});
</script>
<style scoped>
label {
  font-size: 18px;
}

.preset-step {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 0.5rem 1rem;
  margin-bottom: 1rem;
}

.preset-step-copy {
  flex: 1 1 20rem;
  margin-bottom: 0;
}

.selected-preset-option {
  padding: 0.1em 0.45em;
  border-radius: 0.25rem;
  white-space: nowrap;
}
</style>
