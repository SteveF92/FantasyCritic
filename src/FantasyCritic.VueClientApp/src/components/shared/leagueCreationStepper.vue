<template>
  <formStepper
    v-model:visited="visitedSteps"
    :model-value="currentStep"
    :steps="steps"
    :next-disabled="currentStep === 'advanced' && legacyNeedsAcknowledging"
    @update:model-value="requestStep"
    @next="goToNextStep">
    <template #basics>
      <b-alert v-if="resumePending" variant="info" :model-value="true">
        <p>{{ resumeQuestion }}</p>
        <div class="button-row">
          <b-button variant="primary" @click="resumeSavedForm">Yes, bring me back to where I left off.</b-button>
          <b-button variant="secondary" @click="startOver">No, I want to start over.</b-button>
        </div>
      </b-alert>
      <slot v-else name="basics-alert"></slot>
      <validationGroup ref="basicsGroup" v-model:valid="stepValidity.basics" class="text-well">
        <slot name="basics-full-width"></slot>
        <ValidationField v-if="startingPoint" v-slot="{ errors }" :model-value="sameRulesAsLastYear" name="Rules Starting Point" rules="required">
          <optionCards v-model="sameRulesChoice" :options="sameRulesOptions" label="What rules do you want to use as a starting point?" wide>
            <span id="sameRulesAsLastYear-error" class="text-danger">{{ errors[0] }}</span>
          </optionCards>
          <explainerBox>
            <p>
              With either selection, you still have the ability to tweak whatever settings you want before you create the new season. This just sets your starting point. If you are happy with the
              settings you used last year, it's more than reasonable to stick with them. If you are looking for a different experience, consider starting fresh.
            </p>
            <p v-if="year2027CreationChangesNote(year)">
              For 2027 in particular, this creation process has changed a lot, and there's a good chance you might find a new setting that you like by starting fresh.
            </p>
          </explainerBox>
        </ValidationField>
        <leagueCreationPresets v-if="!startingPoint || sameRulesAsLastYear === 'No'" v-model="presetInput" :player-count-label="playerCountLabel">
          <template v-if="$slots.basics" #default>
            <slot name="basics"></slot>
          </template>
        </leagueCreationPresets>
        <div v-else-if="sameRulesAsLastYear === 'Yes' && $slots.basics" class="form-columns">
          <div class="mb-3">
            <slot name="basics"></slot>
          </div>
        </div>
      </validationGroup>
    </template>
    <template #roster>
      <validationGroup ref="rosterGroup" v-model:valid="stepValidity.roster" class="text-well">
        <leagueRosterSettings
          :model-value="leagueYearSettings"
          :game-mode="presetInput.gameMode"
          show-presets
          :hide-slot-editor="hidesSlotEditor"
          :times-filled="timesFilled"
          @update:model-value="updateRoster"></leagueRosterSettings>
      </validationGroup>
    </template>
    <template #draft>
      <validationGroup ref="draftGroup" v-model:valid="stepValidity.draft" class="text-well">
        <explainerBox v-if="presetInput.gameMode === 'Multi Draft'">
          <slot name="multi-draft-note"></slot>
        </explainerBox>
        <b-alert v-if="tooManyCounterPicks" variant="warning" :model-value="true">{{ tooManyCounterPicks }}</b-alert>
        <DraftCreationSettings
          :key="timesFilled"
          :model-value="drafts"
          :standard-games="leagueYearSettings.slots.standardGameSlots.length"
          :game-mode="presetInput.gameMode"
          :bids-only-before-next-scheduled-draft="leagueYearSettings.enableBids && leagueYearSettings.bidsOnlyBeforeNextScheduledDraft"
          :slots="isMultiDraft ? leagueYearSettings.slots : undefined"
          :offers-pickup="isMultiDraft && leagueYearSettings.enableBids"
          :uses-last-years-rules="sameRulesAsLastYear === 'Yes'"
          :start-problems="draftStartProblems"
          @update:model-value="updateDrafts"
          @remove-draft="untieFromRemovedDraft"
          @reset-slots="resetDraftSlots"
          @send-slot="sendSlot"></DraftCreationSettings>
        <section v-if="asksAboutBids" class="topic-break">
          <h2>Bidding Settings</h2>
          <div class="mb-3">
            <b-form-checkbox :model-value="leagueYearSettings.enableBids" @update:model-value="(checked) => setEnableBids(checked === true)">
              <span class="checkbox-label">Enable Bids</span>
              <p>Allow players to bid on pickup games after the first draft is complete. This also applies to counter picks if you have chosen more counter pick slots than you are set to draft.</p>
            </b-form-checkbox>
          </div>
          <div v-if="presetInput.gameMode === 'Multi Draft' && leagueYearSettings.enableBids" class="mb-3">
            <b-form-checkbox :model-value="leagueYearSettings.bidsOnlyBeforeNextScheduledDraft" @update:model-value="(checked) => setBidsOnlyBeforeNextScheduledDraft(checked === true)">
              <span class="checkbox-label">Only allow bids for games that release before the next scheduled draft</span>
              <p>
                When enabled, bids can only be placed on games whose maximum known release date falls before your next draft's scheduled date. This ensures the bidding system is used only for games
                that no one will have a chance to draft.
              </p>
            </b-form-checkbox>
          </div>
          <b-alert v-if="datesProblem" variant="warning" :model-value="true">{{ datesProblem }}</b-alert>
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
            >Your current settings leave some slots unfillable, because your number of drafted games (or counter picks) doesn't add up to the total roster size, and you have disabled bidding.</b-alert
          >
        </section>
      </validationGroup>
    </template>
    <template #inSeason>
      <validationGroup ref="inSeasonGroup" v-model:valid="stepValidity.inSeason" class="text-well">
        <leagueInSeasonSettings v-model="leagueYearSettings" :is-multi-draft="presetInput.gameMode === 'Multi Draft'" :show-bid-toggles="false"></leagueInSeasonSettings>
      </validationGroup>
    </template>
    <template #advanced>
      <validationGroup ref="advancedGroup" v-model:valid="stepValidity.advanced" class="text-well">
        <leagueAdvancedSettings :model-value="leagueYearSettings" :year="year" :game-mode="presetInput.gameMode" @update:model-value="updateAdvancedSettings"></leagueAdvancedSettings>
        <b-alert v-if="legacyNeedsAcknowledging" variant="warning" :model-value="true" class="mt-3 mb-0">
          <p>You've chosen at least one "legacy" option. You're allowed to choose these, but you should be really sure that this is what you want first.</p>
          <div class="button-row">
            <b-button id="keepLegacySettings" variant="secondary" @click="keepLegacySettings">I'm sure this is what I want.</b-button>
            <b-button id="useDefaultsForLegacySettings" variant="primary" @click="useDefaultsForLegacySettings">Show me what is recommended instead.</b-button>
          </div>
        </b-alert>
      </validationGroup>
    </template>
    <template #review>
      <div class="text-well">
        <leagueCreationReview :settings="settingsToCreate" :drafts="drafts" :game-mode="presetInput.gameMode">
          <slot name="review-intro"></slot>
        </leagueCreationReview>
        <slot name="other-options"></slot>
      </div>
      <slot name="review-alerts" :all-steps-valid="allStepsValid" :settings-problems="settingsProblems"></slot>
    </template>
    <template #last-step-actions>
      <b-button variant="primary" :disabled="!allStepsValid || creating" @click="runCreate">{{ createTitle }}</b-button>
    </template>
  </formStepper>
</template>

<script setup lang="ts" generic="P">
import { computed, nextTick, ref, toRaw, useTemplateRef, watch } from 'vue';
import { useRoute, useRouter } from 'vue-router';

import type { DraftSettingsRequest, LeagueSlotListsRequest, LeagueYearSettingsRequest } from '@/api/clients';
import { useAuthStore } from '@/store/authStore';
import { useConfirm } from '@/utilities/confirm';
import { getDraftStartProblems } from '@/utilities/draftStart';
import { buildDefaultLeagueCreationSteps, type LeagueCreationForm, type LeagueCreationPageRoute, type LeagueCreationStartingPoint, type SameRulesAnswer } from '@/utilities/leagueCreationForm';
import { buildOneShotDraft, computePreset, getDefaultDraftName, playerCountIsValid, type PresetInput, type PresetResult } from '@/utilities/leagueCreationPresets';
import { counterPicksProblem, draftDatesProblem, draftSettingsProblems, hasTooManyCounterPicks } from '@/utilities/leagueSettingsValidation';
import { followRemovedDraft } from '@/utilities/leagueSlots';
import { legacySettings, withDefaultsFor } from '@/utilities/legacySettings';
import { countRosterSplit } from '@/utilities/modelPublisher';
import { savedForm } from '@/utilities/savedForm';
import { alignSlotsAndDrafts, divideSlotsByNumbers, getSlotsToCreate, type SlotsAndDrafts } from '@/utilities/slotAssignments';
import { setDraftNumber } from '@/utilities/slotDrafts';
import { divideAsRecommended } from '@/utilities/slotPresets';
import { canOpenStep, isForwardMove, nextStepKey, restoredStepKey, stepKeyFromParam, stepParam, type StepperStep } from '@/utilities/stepper';
import { year2027CreationChangesNote } from '@/utilities/supportedYear';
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

// The steps of Create League, Create Conference, Renew League and Renew Conference: Basics applies a preset, or last year's
// rules when starting a new year, each step checks its own fields before moving on, the step is in the URL, and the
// form is saved as it goes. The page brings its own fields, kept in pageFields and saved with the rest, and the request
// that creates what it creates.
type StepKey = 'basics' | 'roster' | 'draft' | 'inSeason' | 'advanced';

const { pageRoute, startingPoint, savedFormName, formVersion, year, resumeQuestion, playerCountLabel, createTitle, create } = defineProps<{
  pageRoute: LeagueCreationPageRoute;
  // Last year's settings and drafts, when starting a new year. Basics then asks whether to start from them.
  startingPoint?: LeagueCreationStartingPoint;
  savedFormName: string;
  formVersion: number;
  year: number;
  resumeQuestion: string;
  playerCountLabel?: string;
  createTitle: string;
  // Sends the request. True when it was created, which clears what was saved.
  create: (settings: LeagueYearSettingsRequest, drafts: DraftSettingsRequest[]) => Promise<boolean>;
}>();

const pageFields = defineModel<P>('pageFields', { required: true });

defineSlots<{
  // At the top of Basics, except while it asks whether to resume.
  'basics-alert'?(): unknown;
  // Above the preset questions, across the step.
  'basics-full-width'?(): unknown;
  // Beside the number of players.
  basics?(): unknown;
  'multi-draft-note'?(): unknown;
  'review-intro'?(): unknown;
  'other-options'?(): unknown;
  'review-alerts'?(props: { allStepsValid: boolean; settingsProblems: string[] }): unknown;
}>();

const route = useRoute();
const router = useRouter();
const confirm = useConfirm();

const userID = useAuthStore().userInfo?.userID;
const saved = userID ? savedForm<LeagueCreationForm<P>>(savedFormName, { version: formVersion, year, userID }) : null;

const defaults = buildDefaultLeagueCreationSteps(year, startingPoint);
const sameRulesAsLastYear = ref<SameRulesAnswer | null>(defaults.sameRulesAsLastYear);
const sameRulesOptions: OptionCard<SameRulesAnswer>[] = [
  { value: 'Yes', title: 'The same rules the league used last year.', icon: 'repeat' },
  { value: 'No', title: 'Take me through the options from a fresh start.', icon: 'sliders' }
];
// The option cards hold a value, so an unanswered question is the empty string there.
const sameRulesChoice = computed<SameRulesAnswer | ''>({
  get: () => sameRulesAsLastYear.value ?? '',
  set: (value) => {
    sameRulesAsLastYear.value = value || null;
  }
});
const presetInput = ref<PresetInput>(defaults.presetInput);
const appliedSameRulesAsLastYear = ref<SameRulesAnswer | null>(defaults.appliedSameRulesAsLastYear);
const appliedPreset = ref<PresetInput | null>(defaults.appliedPreset);
const leagueYearSettings = ref<LeagueYearSettingsRequest>(defaults.leagueYearSettings);
const drafts = ref<DraftSettingsRequest[]>(defaults.drafts);
// Counts each time Basics, or the saved form, fills in the later steps.
const timesFilled = ref(0);
const visitedSteps = ref<string[]>(defaults.visitedSteps);
const legacySettingsAcknowledged = ref(defaults.legacySettingsAcknowledged);

const currentStep = ref('basics');
const stepValidity = ref<Record<StepKey, boolean>>({ basics: false, roster: true, draft: true, inSeason: true, advanced: true });
const resumePending = ref(false);
const creating = ref(false);

const groups = {
  basics: useTemplateRef<StepGroup>('basicsGroup'),
  roster: useTemplateRef<StepGroup>('rosterGroup'),
  draft: useTemplateRef<StepGroup>('draftGroup'),
  inSeason: useTemplateRef<StepGroup>('inSeasonGroup'),
  advanced: useTemplateRef<StepGroup>('advancedGroup')
};
interface StepGroup {
  validate(): Promise<{ valid: boolean }>;
}

function presetAnswersMatch(first: PresetInput, second: PresetInput): boolean {
  const sameDrafts = first.gameMode !== 'Multi Draft' || first.numberOfDrafts === second.numberOfDrafts;
  return first.playerCount === second.playerCount && first.gameMode === second.gameMode && first.experienceLevel === second.experienceLevel && sameDrafts;
}

const hidesSlotEditor = computed(() => sameRulesAsLastYear.value !== 'Yes' && presetInput.value.experienceLevel === 'Beginner');
const datesProblem = computed(() => draftDatesProblem(leagueYearSettings.value, presetInput.value.gameMode, drafts.value));
const rosterSplit = computed(() => countRosterSplit(leagueYearSettings.value, drafts.value));
// Without bids, a multi-draft league can only fill its roster in the drafts.
const pickupsNeedBids = computed(() => {
  const anyPickups = rosterSplit.value.pickupGames > 0 || rosterSplit.value.pickupCounterPicks > 0;
  return presetInput.value.gameMode === 'Multi Draft' && !leagueYearSettings.value.enableBids && anyPickups;
});
// A league with one draft normally has bids, so it's only asked when last year's rules had none.
const asksAboutBids = computed(() => {
  const lastYearHadNoBids = sameRulesAsLastYear.value === 'Yes' && startingPoint?.settings.enableBids === false;
  return presetInput.value.gameMode === 'Multi Draft' || (presetInput.value.gameMode === 'Standard' && lastYearHadNoBids);
});
const isMultiDraft = computed(() => presetInput.value.gameMode === 'Multi Draft');
const settingsToCreate = computed<LeagueYearSettingsRequest>(() => ({ ...leagueYearSettings.value, slots: getSlotsToCreate(leagueYearSettings.value.slots) }));
const someDraftIsInvalid = computed(() => isMultiDraft.value && drafts.value.some((draft) => (draft.gamesToDraft === 0 && draft.counterPicksToDraft === 0) || hasTooManyCounterPicks(draft)));
const tooManyCounterPicks = computed(() => counterPicksProblem(drafts.value, leagueYearSettings.value.slots.counterPickSlots.length));
const settingsProblems = computed(() => [
  ...draftSettingsProblems(leagueYearSettings.value, presetInput.value.gameMode, drafts.value),
  ...(tooManyCounterPicks.value ? [tooManyCounterPicks.value] : [])
]);
const draftStartProblems = computed(() => getDraftStartProblems(leagueYearSettings.value.slots, drafts.value));
const draftsAreValid = computed(() => settingsProblems.value.length === 0 && !someDraftIsInvalid.value && !pickupsNeedBids.value && draftStartProblems.value.every((problem) => !problem));
// Under last year's rules, the preset answers aren't asked, so they can't have changed.
const presetChanged = computed(() => !!appliedPreset.value && sameRulesAsLastYear.value !== 'Yes' && !presetAnswersMatch(appliedPreset.value, presetInput.value));
// Switching between last year's rules and a fresh start refills the later steps without asking, since that's what the
// choice is for.
const sameRulesChanged = computed(() => !!appliedPreset.value && sameRulesAsLastYear.value !== appliedSameRulesAsLastYear.value);
const basicsChanged = computed(() => sameRulesChanged.value || presetChanged.value);
// Whenever a legacy setting is on, Advanced Settings asks whether to keep it or go back to the default, and holds Next
// until one is chosen. Choosing a legacy option there asks again.
const currentLegacySettings = computed(() => legacySettings(leagueYearSettings.value, presetInput.value.gameMode));
const legacyNeedsAcknowledging = computed(() => currentLegacySettings.value.length > 0 && !legacySettingsAcknowledged.value);

const steps = computed<StepperStep[]>(() => [
  { key: 'basics', title: 'Basics', valid: stepValidity.value.basics && !basicsChanged.value },
  { key: 'roster', title: 'Roster', valid: stepValidity.value.roster },
  { key: 'draft', title: 'Draft', valid: stepValidity.value.draft && draftsAreValid.value },
  { key: 'inSeason', title: 'In-Season', valid: stepValidity.value.inSeason, disabled: presetInput.value.gameMode === 'One Shot' },
  { key: 'advanced', title: 'Advanced Settings', valid: stepValidity.value.advanced && !legacyNeedsAcknowledging.value },
  { key: 'review', title: 'Review + Create', valid: true }
]);
const allStepsValid = computed(() => steps.value.every((step) => step.disabled || step.valid));

const form = computed<LeagueCreationForm<P>>(() => ({
  sameRulesAsLastYear: sameRulesAsLastYear.value,
  presetInput: presetInput.value,
  appliedSameRulesAsLastYear: appliedSameRulesAsLastYear.value,
  appliedPreset: appliedPreset.value,
  leagueYearSettings: leagueYearSettings.value,
  drafts: drafts.value,
  visitedSteps: visitedSteps.value,
  legacySettingsAcknowledged: legacySettingsAcknowledged.value,
  pageFields: pageFields.value
}));

// A One Shot league's single draft drafts the whole roster, so it follows the roster.
watch(leagueYearSettings, (settings) => {
  if (presetInput.value.gameMode === 'One Shot') {
    drafts.value = [buildOneShotDraft(settings.slots.standardGameSlots.length, settings.slots.counterPickSlots.length, drafts.value[0])];
  }
});

// Nothing is saved while the manager hasn't yet chosen whether to resume, so the saved form is still there to resume.
watch(
  form,
  (value) => {
    if (!resumePending.value) {
      saved?.save(value);
    }
  },
  { deep: true }
);

watch(
  () => route.query.step,
  (param) => {
    if (route.name === pageRoute.name) {
      followUrl(param);
    }
  }
);

function updateAdvancedSettings(settings: LeagueYearSettingsRequest): void {
  const legacyChosen = legacySettings(settings, presetInput.value.gameMode).some((setting) => settings[setting] !== leagueYearSettings.value[setting]);
  if (legacyChosen) {
    legacySettingsAcknowledged.value = false;
  }
  leagueYearSettings.value = settings;
}

function useDefaultsForLegacySettings(): void {
  leagueYearSettings.value = withDefaultsFor(leagueYearSettings.value, currentLegacySettings.value, year);
}

function keepLegacySettings(): void {
  legacySettingsAcknowledged.value = true;
}

// With several drafts, the slots and the drafts' numbers each follow the other, so they only change together. In the other
// modes, changing the settings too would fill in a One Shot league's draft again.
function setSlotsAndDrafts(changed: Partial<SlotsAndDrafts>, enableBids = leagueYearSettings.value.enableBids): void {
  const aligned = alignSlotsAndDrafts({ slots: leagueYearSettings.value.slots, drafts: drafts.value, ...changed }, enableBids);
  drafts.value = aligned.drafts;
  leagueYearSettings.value = { ...leagueYearSettings.value, enableBids, slots: aligned.slots };
}

function updateRoster(settings: LeagueYearSettingsRequest): void {
  leagueYearSettings.value = settings;
  if (isMultiDraft.value) {
    setSlotsAndDrafts({});
  }
}

function updateDrafts(changed: DraftSettingsRequest[]): void {
  if (isMultiDraft.value) {
    setSlotsAndDrafts({ drafts: changed });
  } else {
    drafts.value = changed;
  }
}

function untieFromRemovedDraft(removedDraftNumber: number): void {
  setSlotsAndDrafts({ slots: followRemovedDraft(leagueYearSettings.value.slots, removedDraftNumber) });
}

function sendSlot(listName: keyof LeagueSlotListsRequest, index: number, draftNumber: number): void {
  const { slots } = leagueYearSettings.value;
  setSlotsAndDrafts({ slots: { ...slots, [listName]: slots[listName].with(index, setDraftNumber(slots[listName][index], draftNumber)) } });
}

function resetDraftSlots(): void {
  setSlotsAndDrafts({ slots: divideAsRecommended(leagueYearSettings.value.slots, drafts.value.length) });
}

function setEnableBids(enableBids: boolean): void {
  if (isMultiDraft.value) {
    setSlotsAndDrafts({}, enableBids);
  } else {
    leagueYearSettings.value = { ...leagueYearSettings.value, enableBids };
  }
}

function setBidsOnlyBeforeNextScheduledDraft(bidsOnlyBeforeNextScheduledDraft: boolean): void {
  leagueYearSettings.value = { ...leagueYearSettings.value, bidsOnlyBeforeNextScheduledDraft };
}

function applyForm(restored: LeagueCreationForm<P>): void {
  sameRulesAsLastYear.value = restored.sameRulesAsLastYear;
  presetInput.value = restored.presetInput;
  appliedSameRulesAsLastYear.value = restored.appliedSameRulesAsLastYear;
  appliedPreset.value = restored.appliedPreset;
  leagueYearSettings.value = restored.leagueYearSettings;
  drafts.value = restored.drafts;
  if (isMultiDraft.value) {
    setSlotsAndDrafts(divideSlotsByNumbers({ slots: restored.leagueYearSettings.slots, drafts: restored.drafts }));
  }
  timesFilled.value++;
  visitedSteps.value = restored.visitedSteps;
  legacySettingsAcknowledged.value = restored.legacySettingsAcknowledged;
  pageFields.value = restored.pageFields;
}

function resumeSavedForm(): void {
  const restored = saved?.load();
  resumePending.value = false;
  if (!restored) {
    return;
  }
  applyForm(restored);
  currentStep.value = restoredStepKey(steps.value, null, new Set(visitedSteps.value));
  putStepInUrl('push');
}

function startOver(): void {
  saved?.clear();
  resumePending.value = false;
}

function putStepInUrl(mode: 'push' | 'replace'): void {
  const step = currentStep.value === 'basics' ? undefined : stepParam(currentStep.value);
  if (route.query.step === step) {
    return;
  }
  const location = { ...pageRoute, query: step ? { step } : {} };
  if (mode === 'push') {
    router.push(location);
  } else {
    router.replace(location);
  }
}

async function goToNextStep(): Promise<void> {
  if (resumePending.value) {
    startOver();
  }
  const nextKey = nextStepKey(steps.value, currentStep.value);
  if (nextKey) {
    await requestStep(nextKey);
  }
}

// Next, Back and the header ask for a step here; it opens if the rules allow and goes in the URL's history.
async function requestStep(key: string): Promise<void> {
  if (await openStep(key)) {
    putStepInUrl('push');
  }
}

// Back and Forward change the URL first, so a move the rules refuse puts the URL back on the current step.
async function followUrl(param: unknown): Promise<void> {
  const key = stepKeyFromParam(steps.value, param) ?? 'basics';
  if (!(await openStep(key))) {
    putStepInUrl('replace');
  }
}

async function openStep(key: string): Promise<boolean> {
  if (key === currentStep.value) {
    return true;
  }
  if (isForwardMove(steps.value, currentStep.value, key)) {
    if (!(await checkCurrentStep())) {
      return false;
    }
    // The step's validity comes back from its validation group after a render.
    await nextTick();
  }
  if (!canOpenStep(steps.value, currentStep.value, key, new Set(visitedSteps.value))) {
    return false;
  }
  currentStep.value = key;
  return true;
}

// What Next checks before leaving a step, which every move forward checks too.
async function checkCurrentStep(): Promise<boolean> {
  const stepKey = currentStep.value as StepKey | 'review';
  if (stepKey === 'review') {
    return true;
  }
  const group = groups[stepKey].value;
  if (!group) {
    return false;
  }
  const { valid } = await group.validate();
  if (!valid || (stepKey === 'draft' && !draftsAreValid.value)) {
    return false;
  }
  return stepKey !== 'basics' || (await applyBasics());
}

// Basics fills in every later step, from last year's rules or from the preset, so it is applied the first time Basics
// is left, and again only when its answers have changed and the manager agrees to lose what they set since.
async function applyBasics(): Promise<boolean> {
  const filled = stepsFromBasics();
  if (!filled) {
    return false;
  }
  if (appliedPreset.value && !basicsChanged.value) {
    return true;
  }
  if (appliedPreset.value && !sameRulesChanged.value && !(await confirmPresetChange())) {
    return false;
  }

  leagueYearSettings.value = filled.settings;
  drafts.value = filled.drafts;
  timesFilled.value++;
  // Last year's rules come with last year's game mode, which decides what the later steps show.
  if (startingPoint && sameRulesAsLastYear.value === 'Yes') {
    const numberOfDrafts = startingPoint.gameMode === 'Multi Draft' ? startingPoint.drafts.length : presetInput.value.numberOfDrafts;
    presetInput.value = { ...presetInput.value, gameMode: startingPoint.gameMode, numberOfDrafts };
  }
  if (isMultiDraft.value) {
    setSlotsAndDrafts(divideSlotsByNumbers({ slots: filled.settings.slots, drafts: filled.drafts }));
  }
  appliedSameRulesAsLastYear.value = sameRulesAsLastYear.value;
  appliedPreset.value = { ...presetInput.value };
  legacySettingsAcknowledged.value = false;
  return true;
}

// What Basics' answers fill the later steps with, or null while they're incomplete.
function stepsFromBasics(): PresetResult | null {
  if (startingPoint && sameRulesAsLastYear.value === 'Yes') {
    return { settings: structuredClone(toRaw(startingPoint.settings)), drafts: structuredClone(toRaw(startingPoint.drafts)) };
  }
  if (startingPoint && !sameRulesAsLastYear.value) {
    return null;
  }
  const { gameMode, experienceLevel, playerCount, numberOfDrafts } = presetInput.value;
  if (!playerCountIsValid(playerCount)) {
    return null;
  }
  return computePreset(gameMode, experienceLevel, playerCount, year, numberOfDrafts);
}

function confirmPresetChange(): Promise<boolean> {
  return confirm("Changing your preset will revert any options you've chosen on later steps to the default for your new preset.", {
    title: 'Are you sure?',
    okTitle: 'Change Preset',
    cancelTitle: 'Cancel'
  });
}

async function runCreate(): Promise<void> {
  if (!allStepsValid.value || creating.value) {
    return;
  }
  creating.value = true;
  try {
    if (await create(settingsToCreate.value, drafts.value)) {
      saved?.clear();
    }
  } finally {
    creating.value = false;
  }
}

// A refresh, or Back into the page, has a step in the URL and restores what was saved without asking. Arriving without
// one, the manager chooses on Basics.
const restored = saved?.load();
if (restored && route.query.step !== undefined) {
  applyForm(restored);
  currentStep.value = restoredStepKey(steps.value, stepKeyFromParam(steps.value, route.query.step), new Set(visitedSteps.value));
} else if (restored) {
  resumePending.value = true;
}
putStepInUrl('replace');
</script>

<style scoped>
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
</style>
