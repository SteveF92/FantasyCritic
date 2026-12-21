<template>
  <div class="create-league-page">
    <header class="page-header">
      <h1>Create a League for the {{ initialYear }} season</h1>
    </header>
    <div v-if="possibleLeagueOptions.openYears.length === 0" class="alert alert-warning">
      Unfortunately, leagues cannot be created right now, as the current year is closed and the next year is not open yet. Check Discord for updates.
    </div>
    <form v-else @submit.prevent>
      <div class="alert alert-info" v-if="comeBackToThis">
        If you already have a league and are looking to renew it for a new year, use the "Start New League" link on the sidebar of your league. That will keep your years linked together.
      </div>
      <formStepper v-model:visited="visitedSteps" :model-value="currentStep" :steps="steps" @update:model-value="requestStep" @next="goToNextStep">
        <template #basics>
          <b-alert v-if="resumePending" variant="info" :model-value="true">
            <p>Do you want to resume creating the league you didn't finish making?</p>
            <div class="button-row">
              <b-button variant="primary" @click="resumeSavedForm">Yes, bring me back to where I left off.</b-button>
              <b-button variant="secondary" @click="startOver">No, I want to start over.</b-button>
            </div>
          </b-alert>
          <validationGroup ref="basicsGroup" v-model:valid="stepValidity.basics" class="text-well">
            <leagueCreationPresets v-model="presetInput">
              <label for="leagueName" class="form-label">League Name</label>
              <ValidationField v-slot="{ errors }" :model-value="leagueName" name="League Name" rules="required">
                <input id="leagueName" v-model="leagueName" name="leagueName" type="text" class="form-control" aria-describedby="leagueName-error" />
                <span id="leagueName-error" class="text-danger">{{ errors[0] }}</span>
              </ValidationField>
            </leagueCreationPresets>
          </validationGroup>
        </template>
        <template #roster>
          <validationGroup ref="rosterGroup" v-model:valid="stepValidity.roster" class="text-well">
            <leagueRosterSettings v-model="leagueYearSettings" :game-mode="presetInput.gameMode"></leagueRosterSettings>
          </validationGroup>
        </template>
        <template #draft>
          <validationGroup ref="draftGroup" v-model:valid="stepValidity.draft" class="text-well">
            <explainerBox v-if="presetInput.gameMode === 'Multi Draft'">
              <p>This league will have multiple drafts. You need to add at least two now, but you can add more later.</p>
            </explainerBox>
            <DraftCreationSettings
              v-model="drafts"
              :standard-games="leagueYearSettings.slots.standardGameSlots.length"
              :game-mode="presetInput.gameMode"
              :bids-only-before-next-scheduled-draft="leagueYearSettings.enableBids && leagueYearSettings.bidsOnlyBeforeNextScheduledDraft"></DraftCreationSettings>
            <section v-if="presetInput.gameMode === 'Multi Draft'" class="topic-break">
              <h2>Bidding Settings</h2>
              <div class="mb-3">
                <b-form-checkbox :model-value="leagueYearSettings.enableBids" @update:model-value="(checked) => setEnableBids(checked === true)">
                  <span class="checkbox-label">Enable Bids</span>
                  <p>
                    Allow players to bid on pickup games after the first draft is complete. This also applies to counter picks if you have chosen more counter pick slots than you are set to draft.
                  </p>
                </b-form-checkbox>
              </div>
              <div v-if="leagueYearSettings.enableBids" class="mb-3">
                <b-form-checkbox :model-value="leagueYearSettings.bidsOnlyBeforeNextScheduledDraft" @update:model-value="(checked) => setBidsOnlyBeforeNextScheduledDraft(checked === true)">
                  <span class="checkbox-label">Only allow bids for games that release before the next scheduled draft</span>
                  <p>
                    When enabled, bids can only be placed on games whose maximum known release date falls before your next draft's scheduled date. This ensures the bidding system is used only for
                    games that no one will have a chance to draft.
                  </p>
                </b-form-checkbox>
              </div>
              <b-alert v-if="draftDatesProblem" variant="warning" :model-value="true">{{ draftDatesProblem }}</b-alert>
            </section>
            <section v-if="presetInput.gameMode !== 'One Shot'" class="topic-break">
              <h2>Game Breakdown</h2>
              <dl class="label-value-list roster-split">
                <div>
                  <dt>Drafted Games:</dt>
                  <dd>{{ rosterSplit.draftedGames }}</dd>
                </div>
                <template v-if="presetInput.gameMode === 'Multi Draft'">
                  <div v-for="(draft, index) in drafts" :key="index" class="draft-games">
                    <dt>{{ draft.name?.trim() || getDefaultDraftName(index) }}:</dt>
                    <dd>{{ draft.gamesToDraft }}</dd>
                  </div>
                </template>
                <div>
                  <dt>Pickup Games:</dt>
                  <dd>{{ rosterSplit.pickupGames }}</dd>
                </div>
                <div>
                  <dt>Drafted Counter Picks:</dt>
                  <dd>{{ rosterSplit.draftedCounterPicks }}</dd>
                </div>
                <div>
                  <dt>Pickup Counter Picks:</dt>
                  <dd>{{ rosterSplit.pickupCounterPicks }}</dd>
                </div>
              </dl>

              <explainerBox v-if="rosterSplit.pickupCounterPicks > 0">
                <p>Pickup counter picks have a special rule. If a player doesn't fill the slot, they will lose 15 points at the end of the year.</p>
              </explainerBox>

              <b-alert v-if="pickupsNeedBids" variant="warning" :model-value="true"
                >Your current settings leave some slots unfillable, because your number of drafted games (or counter picks) doesn't add up to the total roster size, and you have disabled
                bidding.</b-alert
              >
            </section>
          </validationGroup>
        </template>
        <template #inSeason>
          <validationGroup ref="inSeasonGroup" v-model:valid="stepValidity.inSeason" class="text-well">
            <leagueInSeasonSettings
              v-model="leagueYearSettings"
              :game-mode="presetInput.gameMode"
              :is-multi-draft="presetInput.gameMode === 'Multi Draft'"
              :show-bid-toggles="false"></leagueInSeasonSettings>
          </validationGroup>
        </template>
        <template #advanced>
          <validationGroup ref="advancedGroup" v-model:valid="stepValidity.advanced" class="text-well">
            <leagueAdvancedSettings v-model="leagueYearSettings" :year="initialYear" :game-mode="presetInput.gameMode" rows></leagueAdvancedSettings>
          </validationGroup>
        </template>
        <template #review>
          <div class="text-well">
            <leagueCreationReview :settings="leagueYearSettings" :drafts="drafts" :game-mode="presetInput.gameMode"></leagueCreationReview>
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
              <b-form-checkbox v-model="customRulesLeague">
                <span class="checkbox-label">Will this league be using a very unique ruleset?</span>
                <p>
                  If checked, this league won't affect the site's overall stats. Please use this if you are running a "highly custom" league, such as a league where you are picking the
                  <em>worst</em>
                  games of the year. If you want to change a custom rules league into a regular league, you'll need to contact us.
                </p>
              </b-form-checkbox>
              <b-form-checkbox v-model="testLeague">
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
          </div>

          <div v-if="!readyToSetupLeagueYear" class="alert alert-warning">Can't create league. Make sure all the required fields above are filled out.</div>
          <div v-else-if="settingsProblems.length > 0" class="alert alert-warning">
            <p>Can't create league.</p>
            <ul class="mb-0">
              <li v-for="problem in settingsProblems" :key="problem">{{ problem }}</li>
            </ul>
          </div>
          <div v-else-if="!allStepsValid" class="alert alert-warning">Can't create league. Some of your settings are invalid.</div>
          <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true">{{ submit.errorInfo }}</b-alert>
        </template>
        <template #last-step-actions>
          <b-button variant="primary" :disabled="!allStepsValid || submit.isBusy" @click="postRequest">Create League</b-button>
        </template>
      </formStepper>
    </form>
  </div>
</template>
<script lang="ts">
import { defineComponent } from 'vue';
import { mapState } from 'pinia';

import { leagueManagerClient, type CreateLeagueRequest } from '@/api/clients';
import { useAuthStore } from '@/store/authStore';
import { useInterLeagueStore } from '@/store/interLeagueStore';
import { useConfirm } from '@/utilities/confirm';
import { buildDefaultCreateLeagueForm, createLeagueFormVersion, type CreateLeagueForm } from '@/utilities/createLeagueForm';
import { buildOneShotDraft, computePreset, getDefaultDraftName, playerCountIsValid, type GameMode, type PresetInput } from '@/utilities/leagueCreationPresets';
import { draftDatesProblem, draftSettingsProblems } from '@/utilities/leagueSettingsValidation';
import { countRosterSplit, type RosterSplit } from '@/utilities/modelPublisher';
import { savedForm } from '@/utilities/savedForm';
import { canOpenStep, isForwardMove, nextStepKey, restoredStepKey, stepKeyFromParam, stepParam, type StepperStep } from '@/utilities/stepper';
import ExplainerBox from '@/components/generic/explainerBox.vue';
import FormStepper from '@/components/generic/formStepper.vue';
import OptionCards, { type OptionCard } from '@/components/generic/optionCards.vue';
import ValidationGroup from '@/components/generic/validationGroup.vue';
import DraftCreationSettings from '@/components/leagueSettings/DraftCreationSettings.vue';
import LeagueAdvancedSettings from '@/components/leagueSettings/leagueAdvancedSettings.vue';
import LeagueCreationPresets from '@/components/leagueSettings/leagueCreationPresets.vue';
import LeagueCreationReview from '@/components/leagueSettings/leagueCreationReview.vue';
import LeagueInSeasonSettings from '@/components/leagueSettings/leagueInSeasonSettings.vue';
import LeagueRosterSettings from '@/components/leagueSettings/leagueRosterSettings.vue';
import { useRequest } from '@/composables/useRequest';

definePage({
  name: 'createLeague',
  meta: {
    title: 'Create League'
  }
});

type StepKey = 'basics' | 'roster' | 'draft' | 'inSeason' | 'advanced';
type Visibility = 'Public' | 'Private';

const visibilityOptions: OptionCard<Visibility>[] = [
  { value: 'Public', title: 'Public League', icon: 'globe' },
  { value: 'Private', title: 'Private League', icon: 'lock' }
];

function presetAnswersMatch(first: PresetInput, second: PresetInput): boolean {
  const sameDrafts = first.gameMode !== 'Multi Draft' || first.numberOfDrafts === second.numberOfDrafts;
  return first.playerCount === second.playerCount && first.gameMode === second.gameMode && first.experienceLevel === second.experienceLevel && sameDrafts;
}

interface CreateLeagueData extends CreateLeagueForm {
  initialYear: number;
  currentStep: string;
  stepValidity: Record<StepKey, boolean>;
  resumePending: boolean;
}

function openYear(): number {
  return Math.max(...useInterLeagueStore().possibleLeagueOptions.openYears);
}

export default defineComponent({
  setup() {
    //TODO I'm hiding this warning for now.
    const comeBackToThis = false;
    const userID = useAuthStore().userInfo?.userID;
    const saved = userID ? savedForm<CreateLeagueForm>('createLeague', { version: createLeagueFormVersion, year: openYear(), userID }) : null;
    return { submit: useRequest(), confirm: useConfirm(), comeBackToThis, visibilityOptions, saved };
  },
  components: {
    FormStepper,
    ValidationGroup,
    LeagueRosterSettings,
    LeagueInSeasonSettings,
    LeagueAdvancedSettings,
    LeagueCreationPresets,
    LeagueCreationReview,
    DraftCreationSettings,
    ExplainerBox,
    OptionCards
  },
  data(): CreateLeagueData {
    const initialYear = openYear();
    return {
      ...buildDefaultCreateLeagueForm(initialYear),
      initialYear,
      currentStep: 'basics',
      stepValidity: { basics: false, roster: true, draft: true, inSeason: true, advanced: true },
      resumePending: false
    };
  },
  computed: {
    ...mapState(useInterLeagueStore, ['possibleLeagueOptions']),
    visibility: {
      get(): Visibility {
        return this.publicLeague ? 'Public' : 'Private';
      },
      set(value: Visibility): void {
        this.publicLeague = value === 'Public';
      }
    },
    readyToSetupLeagueYear(): boolean {
      return !!this.leagueName.trim();
    },
    draftDatesProblem(): string | null {
      return draftDatesProblem(this.leagueYearSettings, this.presetInput.gameMode, this.drafts);
    },
    rosterSplit(): RosterSplit {
      return countRosterSplit(this.leagueYearSettings, this.drafts);
    },
    // Without bids, a multi-draft league can only fill its roster in the drafts.
    pickupsNeedBids(): boolean {
      const anyPickups = this.rosterSplit.pickupGames > 0 || this.rosterSplit.pickupCounterPicks > 0;
      return this.presetInput.gameMode === 'Multi Draft' && !this.leagueYearSettings.enableBids && anyPickups;
    },
    settingsProblems(): string[] {
      return draftSettingsProblems(this.leagueYearSettings, this.presetInput.gameMode, this.drafts);
    },
    presetChanged(): boolean {
      return !!this.appliedPreset && !presetAnswersMatch(this.appliedPreset, this.presetInput);
    },
    steps(): StepperStep[] {
      return [
        { key: 'basics', title: 'Basics', valid: this.stepValidity.basics && !this.presetChanged },
        { key: 'roster', title: 'Roster', valid: this.stepValidity.roster },
        { key: 'draft', title: 'Draft', valid: this.stepValidity.draft && this.settingsProblems.length === 0 && !this.pickupsNeedBids },
        { key: 'inSeason', title: 'In-Season', valid: this.stepValidity.inSeason, disabled: this.presetInput.gameMode === 'One Shot' },
        { key: 'advanced', title: 'Advanced Settings', valid: this.stepValidity.advanced },
        { key: 'review', title: 'Review + Create', valid: true }
      ];
    },
    allStepsValid(): boolean {
      return this.steps.every((step) => step.disabled || step.valid);
    },
    form(): CreateLeagueForm {
      return {
        leagueName: this.leagueName,
        presetInput: this.presetInput,
        appliedPreset: this.appliedPreset,
        leagueYearSettings: this.leagueYearSettings,
        drafts: this.drafts,
        publicLeague: this.publicLeague,
        testLeague: this.testLeague,
        customRulesLeague: this.customRulesLeague,
        visitedSteps: this.visitedSteps
      };
    }
  },
  watch: {
    leagueYearSettings: {
      handler() {
        this.syncOneShotDrafts(this.presetInput.gameMode);
      }
    },
    // Nothing is saved while the manager hasn't yet chosen whether to resume, so the saved form is still there to resume.
    form: {
      handler(form: CreateLeagueForm) {
        if (!this.resumePending) {
          this.saved?.save(form);
        }
      },
      deep: true
    },
    '$route.query.step'(param: unknown) {
      if (this.$route.name === 'createLeague') {
        this.followUrl(param);
      }
    }
  },
  // A refresh, or Back into the page, has a step in the URL and restores what was saved without asking. Arriving without
  // one, the manager chooses on Basics.
  created() {
    const form = this.saved?.load();
    if (form && this.$route.query.step !== undefined) {
      this.applyForm(form);
      this.currentStep = restoredStepKey(this.steps, stepKeyFromParam(this.steps, this.$route.query.step), new Set(this.visitedSteps));
    } else if (form) {
      this.resumePending = true;
    }
    this.putStepInUrl('replace');
  },
  methods: {
    playerCountIsValid,
    getDefaultDraftName,
    syncOneShotDrafts(gameMode: GameMode): void {
      if (gameMode !== 'One Shot') {
        return;
      }
      this.drafts = [buildOneShotDraft(this.leagueYearSettings.slots.standardGameSlots.length, this.leagueYearSettings.slots.counterPickSlots.length, this.drafts[0])];
    },
    setEnableBids(enableBids: boolean): void {
      this.leagueYearSettings = { ...this.leagueYearSettings, enableBids };
    },
    setBidsOnlyBeforeNextScheduledDraft(bidsOnlyBeforeNextScheduledDraft: boolean): void {
      this.leagueYearSettings = { ...this.leagueYearSettings, bidsOnlyBeforeNextScheduledDraft };
    },
    applyForm(form: CreateLeagueForm): void {
      this.leagueName = form.leagueName;
      this.presetInput = form.presetInput;
      this.appliedPreset = form.appliedPreset;
      this.leagueYearSettings = form.leagueYearSettings;
      this.drafts = form.drafts;
      this.publicLeague = form.publicLeague;
      this.testLeague = form.testLeague;
      this.customRulesLeague = form.customRulesLeague;
      this.visitedSteps = form.visitedSteps;
    },
    resumeSavedForm(): void {
      const form = this.saved?.load();
      this.resumePending = false;
      if (!form) {
        return;
      }
      this.applyForm(form);
      this.currentStep = restoredStepKey(this.steps, null, new Set(this.visitedSteps));
      this.putStepInUrl('push');
    },
    startOver(): void {
      this.saved?.clear();
      this.resumePending = false;
    },
    putStepInUrl(mode: 'push' | 'replace'): void {
      const step = this.currentStep === 'basics' ? undefined : stepParam(this.currentStep);
      if (this.$route.query.step === step) {
        return;
      }
      const location = { name: 'createLeague' as const, query: step ? { step } : {} };
      if (mode === 'push') {
        this.$router.push(location);
      } else {
        this.$router.replace(location);
      }
    },
    async goToNextStep(): Promise<void> {
      if (this.resumePending) {
        this.startOver();
      }
      const nextKey = nextStepKey(this.steps, this.currentStep);
      if (nextKey) {
        await this.requestStep(nextKey);
      }
    },
    // Next, Back and the header ask for a step here; it opens if the rules allow and goes in the URL's history.
    async requestStep(key: string): Promise<void> {
      if (await this.openStep(key)) {
        this.putStepInUrl('push');
      }
    },
    // Back and Forward change the URL first, so a move the rules refuse puts the URL back on the current step.
    async followUrl(param: unknown): Promise<void> {
      const key = stepKeyFromParam(this.steps, param) ?? 'basics';
      if (!(await this.openStep(key))) {
        this.putStepInUrl('replace');
      }
    },
    async openStep(key: string): Promise<boolean> {
      if (key === this.currentStep) {
        return true;
      }
      if (isForwardMove(this.steps, this.currentStep, key)) {
        if (!(await this.checkCurrentStep())) {
          return false;
        }
        // The step's validity comes back from its validation group after a render.
        await this.$nextTick();
      }
      if (!canOpenStep(this.steps, this.currentStep, key, new Set(this.visitedSteps))) {
        return false;
      }
      this.currentStep = key;
      return true;
    },
    // What Next checks before leaving a step, which every move forward checks too.
    async checkCurrentStep(): Promise<boolean> {
      const stepKey = this.currentStep as StepKey | 'review';
      if (stepKey === 'review') {
        return true;
      }
      const group = this.$refs[`${stepKey}Group`] as { validate(): Promise<{ valid: boolean }> };
      const { valid } = await group.validate();
      if (!valid || (stepKey === 'draft' && (this.settingsProblems.length > 0 || this.pickupsNeedBids))) {
        return false;
      }
      return stepKey !== 'basics' || (await this.applyPreset());
    },
    // The preset fills in every later step, so it is applied the first time Basics is left, and again only when its
    // answers have changed and the manager agrees to lose what they set since.
    async applyPreset(): Promise<boolean> {
      if (!playerCountIsValid(this.presetInput.playerCount)) {
        return false;
      }
      if (this.appliedPreset && !this.presetChanged) {
        return true;
      }
      if (this.appliedPreset) {
        const confirmed = await this.confirm("Changing your preset will revert any options you've chosen on later steps to the default for your new preset.", {
          title: 'Are you sure?',
          okTitle: 'Change Preset',
          cancelTitle: 'Cancel'
        });
        if (!confirmed) {
          return false;
        }
      }

      const presetValues = computePreset(this.presetInput.gameMode, this.presetInput.experienceLevel, this.presetInput.playerCount, this.initialYear, this.presetInput.numberOfDrafts);
      this.leagueYearSettings = presetValues.settings;
      this.drafts = presetValues.drafts;
      this.appliedPreset = { ...this.presetInput };
      return true;
    },
    async postRequest(): Promise<void> {
      if (!this.allStepsValid) {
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
        return;
      }

      this.saved?.clear();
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

.roster-split {
  margin-bottom: 1rem;
}

/* Each draft's share of the drafted games, under them. */
.draft-games {
  padding-left: 1.5rem;
}

.draft-games dt {
  font-weight: normal;
}

.create-league-page {
  max-width: 62.5rem;
  margin-inline: auto;
}
</style>
