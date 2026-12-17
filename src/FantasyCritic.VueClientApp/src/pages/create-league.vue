<template>
  <header class="page-header">
    <h1>Create a League</h1>
  </header>
  <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true">{{ submit.errorInfo }}</b-alert>
  <div v-if="possibleLeagueOptions.openYears.length === 0" class="alert alert-warning">
    Unfortunately, leagues cannot be created right now, as the current year is closed and the next year is not open yet. Check Discord for updates.
  </div>
  <form v-else @submit.prevent>
    <div class="alert alert-info">
      If you already have a league and are looking to renew it for a new year, use the "Start New League" link on the sidebar of your league. That will keep your years linked together.
    </div>
    <div class="text-well">
      <div class="mb-3">
        <label for="leagueName" class="form-label">League Name</label>
        <ValidationField v-slot="{ errors }" :model-value="leagueName" name="League Name" rules="required">
          <input id="leagueName" v-model="leagueName" name="leagueName" type="text" class="form-control" aria-describedby="leagueName-error" />
          <span id="leagueName-error" class="text-danger">{{ errors[0] }}</span>
        </ValidationField>
      </div>
      <div class="mb-3 topic-break">
        <label for="initialYear" class="form-label">Year to Play</label>
        <p>The best time to start a game is at the beginning of the year, the earlier the better. You are free to start playing as early as the December before the new year begins.</p>
        <select id="initialYear" v-model="initialYear" class="form-select" :disabled="presetSelected">
          <option v-for="possibleYear in possibleLeagueOptions.openYears" :key="possibleYear" :value="possibleYear">{{ possibleYear }}</option>
        </select>
      </div>
    </div>

    <div v-if="readyToSetupLeagueYear && !presetSelected" class="text-well topic-break">
      <leagueCreationPresets v-model="presetInput"></leagueCreationPresets>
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
            player league in
            <span class="selected-preset-option text-bg-primary">{{ presetInput.gameMode }}</span>
            mode, but you are free to change them.
          </div>
          <b-button variant="secondary" @click="unlockPresets">Select a different preset</b-button>
        </div>
        <leagueRosterSettings v-model="leagueYearSettings"></leagueRosterSettings>
        <section v-if="presetInput.gameMode !== 'One Shot'" class="topic-break">
          <h2>Draft Settings</h2>
          <div v-if="presetInput.gameMode === 'Multi Draft'" class="alert alert-info">This league will have multiple drafts. You need to add a least two now, but you can add more later.</div>
          <DraftCreationSettings
            v-model="drafts"
            :standard-games="leagueYearSettings.slots.standardGameSlots.length"
            :game-mode="presetInput.gameMode"
            :bids-only-before-next-scheduled-draft="leagueYearSettings.enableBids && leagueYearSettings.bidsOnlyBeforeNextScheduledDraft"></DraftCreationSettings>
          <b-alert v-if="draftDatesProblem" variant="warning" :model-value="true">{{ draftDatesProblem }}</b-alert>
        </section>
        <leagueInSeasonSettings v-model="leagueYearSettings" :game-mode="presetInput.gameMode" :is-multi-draft="presetInput.gameMode === 'Multi Draft'"></leagueInSeasonSettings>
        <leagueAdvancedSettings v-model="leagueYearSettings" :year="initialYear"></leagueAdvancedSettings>
      </div>

      <template v-if="leagueYearIsValid || leagueYearEverValid">
        <section class="text-well topic-break">
          <h2>Other Options</h2>
          <div>
            <b-form-checkbox v-model="publicLeague">
              <span class="checkbox-label">Public League</span>
              <p>If checked, everyone will be able to see your league. Players still need to be invited to join. If unchecked, your league will only be viewable by its members.</p>
            </b-form-checkbox>
          </div>
          <div>
            <b-form-checkbox v-model="customRulesLeague">
              <span class="checkbox-label">Custom Rules League</span>
              <p>
                If checked, this league won't affect the site's overall stats. Please use this if you are running a "highly custom" league, such as a league where you are picking the
                <em>worst</em>
                games of the year. If you want to change a custom rules league into a regular league, you'll need to contact us.
              </p>
            </b-form-checkbox>
          </div>
          <div>
            <b-form-checkbox v-model="testLeague">
              <span class="checkbox-label">Test League</span>
              <p>If checked, this league won't affect the site's overall stats. Please check this if you are just testing out the site.</p>
            </b-form-checkbox>
          </div>

          <div class="alert alert-info">
            The difference between a "Custom Rules League" and a "Test League" is that a "Custom Rules League" will still be listed alongside your normal leagues and you will see upcoming games for
            that league on your home page. There is a dedicated home page tab for test leagues, and the games are not listed in your upcoming games on the home page. You
            <em>are</em>
            allowed to change your "Test League" into a "Custom Rules League", since neither affect the site's stats.
          </div>
        </section>

        <div class="alert alert-info topic-break">Reminder: All of these settings can always be changed later.</div>

        <div v-if="!readyToSetupLeagueYear" class="alert alert-warning">Can't create league. Make sure all the required fields above are filled out.</div>
        <div v-else-if="settingsProblems.length > 0" class="alert alert-warning">
          <p>Can't create league.</p>
          <ul class="mb-0">
            <li v-for="problem in settingsProblems" :key="problem">{{ problem }}</li>
          </ul>
        </div>
        <div v-else-if="!formMeta.valid" class="alert alert-warning">Can't create league. Some of your settings are invalid.</div>

        <div class="mb-3">
          <b-button class="col-10 offset-1" variant="primary" :disabled="!leagueYearIsValid || submit.isBusy" @click="postRequest">Create League</b-button>
        </div>
      </template>
    </template>
  </form>
</template>
<script lang="ts">
import { defineComponent } from 'vue';
import { mapState } from 'pinia';

import { leagueManagerClient, type CreateLeagueRequest, type DraftSettingsRequest, type LeagueYearSettingsRequest } from '@/api/clients';
import { useInterLeagueStore } from '@/store/interLeagueStore';
import { buildOneShotDraft, computePreset, playerCountIsValid, type GameMode, type PresetInput } from '@/utilities/leagueCreationPresets';
import { draftDatesProblem, draftSettingsProblems } from '@/utilities/leagueSettingsValidation';
import DraftCreationSettings from '@/components/leagueSettings/DraftCreationSettings.vue';
import LeagueAdvancedSettings from '@/components/leagueSettings/leagueAdvancedSettings.vue';
import LeagueCreationPresets from '@/components/leagueSettings/leagueCreationPresets.vue';
import LeagueInSeasonSettings from '@/components/leagueSettings/leagueInSeasonSettings.vue';
import LeagueRosterSettings from '@/components/leagueSettings/leagueRosterSettings.vue';
import { useRequest } from '@/composables/useRequest';
import { useValidationForm } from '@/validation';

definePage({
  name: 'createLeague',
  meta: {
    title: 'Create League'
  }
});

interface CreateLeagueData {
  leagueName: string;
  initialYear: number;
  leagueYearSettings: LeagueYearSettingsRequest;
  drafts: DraftSettingsRequest[];
  presetInput: PresetInput;
  presetSelected: boolean;
  publicLeague: boolean;
  testLeague: boolean;
  customRulesLeague: boolean;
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
  data(): CreateLeagueData {
    const initialYear = Math.max(...useInterLeagueStore().possibleLeagueOptions.openYears);
    const defaultGameMode = 'Standard';
    const defaultExperienceLevel = 'Standard';
    //We don't actually want to show a default number of players, but we have to choose something here to get default values for everything.
    //The code is just simpler if we can always assume that leagueYearSettings is valid.
    const defaultNumberOfPlayers = 6;
    const defaultSettings = computePreset(defaultGameMode, defaultExperienceLevel, defaultNumberOfPlayers, initialYear);

    return {
      leagueName: '',
      initialYear: initialYear,
      leagueYearSettings: defaultSettings.settings,
      drafts: defaultSettings.drafts,
      presetInput: { playerCount: undefined, gameMode: defaultGameMode, experienceLevel: defaultExperienceLevel },
      presetSelected: false,
      publicLeague: true,
      testLeague: false,
      customRulesLeague: false,
      leagueYearEverValid: false
    };
  },
  computed: {
    ...mapState(useInterLeagueStore, ['possibleLeagueOptions']),
    readyToSetupLeagueYear(): boolean {
      return !!this.leagueName.trim();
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
      const presetValues = computePreset(this.presetInput.gameMode, this.presetInput.experienceLevel, this.presetInput.playerCount, this.initialYear);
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

      const request: CreateLeagueRequest = {
        leagueName: this.leagueName.trim(),
        publicLeague: this.publicLeague,
        testLeague: this.testLeague,
        customRulesLeague: this.customRulesLeague,
        leagueYearSettings: this.leagueYearSettings,
        drafts: this.drafts
      };

      const result = await this.submit.makeRequest(() => leagueManagerClient.createLeague(request), 'Something went wrong.');
      if (!result.ok) {
        window.scroll({
          top: 0,
          left: 0,
          behavior: 'smooth'
        });
        return;
      }

      const newLeagueID = result.value;
      this.$router.push({ name: 'league', params: { leagueid: newLeagueID, year: this.initialYear } });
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
