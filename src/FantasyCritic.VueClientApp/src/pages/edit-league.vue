<template>
  <header class="page-header">
    <div>
      <h1>Edit League</h1>
      <router-link :to="{ name: 'league', params: { leagueid: leagueid, year: year } }"><span aria-hidden="true">←</span> Back to League</router-link>
    </div>
  </header>
  <b-alert v-if="load.errorInfo" variant="danger" :model-value="true">{{ load.errorInfo }}</b-alert>

  <div v-if="leagueYear && !isManager" class="alert alert-danger">Only league managers can edit the league settings.</div>
  <div v-else-if="leagueYear" class="edit-league">
    <div v-if="hasSidebar" class="section-sidebar">
      <sectionNav v-if="form" :heading="yearHeading" :sections="yearSections" :current="currentSection"></sectionNav>
      <sectionNav aria-label="General League Options" :sections="[generalSection]" :current="currentSection"></sectionNav>
    </div>
    <!-- A finished year has only one section, so nothing to choose. -->
    <sectionDropdown v-else-if="form" :groups="[{ heading: yearHeading, sections: yearSections }, { sections: [generalSection] }]" :current="currentSection"></sectionDropdown>
    <!-- Every section stays mounted, so the hidden ones keep their fields and validation. New settings from the server
         start them all again. -->
    <form v-if="form" v-show="currentSection !== 'general'" :key="timesLoaded" @submit.prevent>
      <div ref="sections" class="text-well" tabindex="-1" :inert="saving">
        <validationGroup v-show="currentSection === 'roster'" v-model:valid="sectionValidity.roster">
          <div class="mb-3">
            <leagueYearNameField v-model="form.leagueYearName"></leagueYearNameField>
          </div>
          <leagueRosterSettings v-model="form.leagueYearSettings" :game-mode="gameMode" :drafts="leagueYear.drafts"></leagueRosterSettings>
        </validationGroup>
        <validationGroup v-show="currentSection === 'draft'" v-model:valid="sectionValidity.draft">
          <h2>Draft Settings</h2>
          <div v-if="isMultiDraft" class="alert alert-info mb-0">
            This league has multiple drafts.
            <router-link :to="{ name: 'manageDrafts', params: { leagueid: leagueid, year: year } }">Visit the Manage Drafts page</router-link>
            to configure draft settings (games to draft, counter picks, etc.).
          </div>
          <div v-if="isMultiDraft" class="mt-3">
            <draftStartWarnings :problems="draftStartProblems" :drafts="leagueYear.drafts"></draftStartWarnings>
          </div>
          <DraftCreationSettings
            v-else-if="form.firstDraft"
            v-model="firstDraftAsList"
            :standard-games="form.leagueYearSettings.slots.standardGameSlots.length"
            game-mode="Standard"
            edit-mode
            :date-held="getDateHeld(leagueYear.drafts[0])"
            :start-problems="draftStartProblems"
            :bids-only-before-next-scheduled-draft="form.leagueYearSettings.enableBids && form.leagueYearSettings.bidsOnlyBeforeNextScheduledDraft"></DraftCreationSettings>
        </validationGroup>
        <validationGroup v-show="currentSection === 'inSeason'" v-model:valid="sectionValidity.inSeason">
          <leagueInSeasonSettings v-model="form.leagueYearSettings" :is-multi-draft="isMultiDraft" edit-mode :saved-bid-settings="leagueYear.settings"></leagueInSeasonSettings>
        </validationGroup>
        <validationGroup v-show="currentSection === 'advanced'" v-model:valid="sectionValidity.advanced">
          <leagueAdvancedSettings v-model="form.leagueYearSettings" :year="year" :game-mode="gameMode"></leagueAdvancedSettings>
        </validationGroup>
      </div>

      <saveBar v-if="changedYearSections.length > 0 || !yearIsValid" id="saveBar">
        <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true">{{ submit.errorInfo }}</b-alert>
        <div v-if="!yearIsValid" class="alert alert-warning">
          <p :class="{ 'mb-0': settingsProblems.length === 0 }">Some of your settings are invalid.</p>
          <ul v-if="settingsProblems.length > 0" class="mb-0">
            <li v-for="problem in settingsProblems" :key="problem">{{ problem }}</li>
          </ul>
        </div>
        <!-- The dates are on Roster, and the Draft section already shows these. -->
        <draftStartWarnings v-if="currentSection !== 'draft'" :problems="draftStartProblems" :drafts="leagueYear.drafts"></draftStartWarnings>
        <b-button class="w-100" variant="primary" :disabled="!yearIsValid || saving" @click="saveYear">Confirm Settings</b-button>
      </saveBar>
    </form>
    <!-- Saved on its own, so neither form's save touches the other's edits. -->
    <generalLeagueOptions v-show="currentSection === 'general'" v-model:changed="generalHasChanges" :league="leagueYear.league" @saved="updateLeague"></generalLeagueOptions>
  </div>
  <loadingSpinner v-else-if="load.isBusy" />
</template>
<script lang="ts">
import { defineComponent } from 'vue';
import type { RouteLocationNormalized, RouteLocationRaw } from 'vue-router';

import {
  leagueClient,
  leagueManagerClient,
  type DraftSettingsRequest,
  type EditLeagueYearRequest,
  type LeagueDraftViewModel,
  type LeagueYearSettingsRequest,
  type LeagueYearSettingsResponse,
  type LeagueYearViewModel
} from '@/api/clients';
import { useConfirm } from '@/utilities/confirm';
import { mostOpenStandardSlots } from '@/utilities/draftSlots';
import { getDateHeld, getDraftStartProblems, getFilledSlots, type DraftStartProblem } from '@/utilities/draftStart';
import { changedSections, isOneShot, type EditLeagueYearForm, type YearSectionKey } from '@/utilities/editLeagueForm';
import type { GameMode } from '@/utilities/leagueCreationPresets';
import { draftDatesProblem, draftSettingsProblems } from '@/utilities/leagueSettingsValidation';
import { slotRequestFromViewModel } from '@/utilities/leagueSlots';
import { confirmLeavingOneShot } from '@/utilities/leavingOneShot';
import { stepParam } from '@/utilities/stepper';
import { makeToast } from '@/utilities/toast';
import LoadingSpinner from '@/components/generic/loadingSpinner.vue';
import SaveBar from '@/components/generic/saveBar.vue';
import SectionDropdown from '@/components/generic/sectionDropdown.vue';
import SectionNav, { type NavSection } from '@/components/generic/sectionNav.vue';
import ValidationGroup from '@/components/generic/validationGroup.vue';
import DraftCreationSettings from '@/components/leagueSettings/DraftCreationSettings.vue';
import DraftStartWarnings from '@/components/leagueSettings/draftStartWarnings.vue';
import GeneralLeagueOptionsForm, { type GeneralLeagueOptions } from '@/components/leagueSettings/generalLeagueOptions.vue';
import LeagueAdvancedSettings from '@/components/leagueSettings/leagueAdvancedSettings.vue';
import LeagueInSeasonSettings from '@/components/leagueSettings/leagueInSeasonSettings.vue';
import LeagueRosterSettings from '@/components/leagueSettings/leagueRosterSettings.vue';
import LeagueYearNameField from '@/components/leagueSettings/leagueYearNameField.vue';
import { useMediaQuery } from '@/composables/useMediaQuery';
import { useRequest } from '@/composables/useRequest';
import { parseNumberParam } from '@/router';

definePage({
  name: 'editLeague',
  path: '/edit-league/:leagueid/:year',
  meta: {
    title: 'Edit League'
  },
  props: (route: RouteLocationNormalized<'editLeague'>) => {
    const parsedYear = parseNumberParam(route.params.year);

    return {
      leagueid: route.params.leagueid,
      year: parsedYear
    };
  }
});

function settingsRequestFromResponse(settings: LeagueYearSettingsResponse, drafts: LeagueDraftViewModel[]): LeagueYearSettingsRequest {
  return {
    year: settings.year,
    leagueYearName: settings.leagueYearName,
    slots: {
      standardGameSlots: settings.slots.standardGameSlots.map((slot) => slotRequestFromViewModel(slot, drafts)),
      counterPickSlots: settings.slots.counterPickSlots.map((slot) => slotRequestFromViewModel(slot, drafts))
    },
    unrestrictedReleaseStatusDroppableGames: settings.unrestrictedReleaseStatusDroppableGames,
    willNotReleaseDroppableGames: settings.willNotReleaseDroppableGames,
    willReleaseDroppableGames: settings.willReleaseDroppableGames,
    unlimitedUnrestrictedReleaseStatusDroppableGames: settings.unlimitedUnrestrictedReleaseStatusDroppableGames,
    unlimitedWillNotReleaseDroppableGames: settings.unlimitedWillNotReleaseDroppableGames,
    unlimitedWillReleaseDroppableGames: settings.unlimitedWillReleaseDroppableGames,
    dropOnlyDraftGames: settings.dropOnlyDraftGames,
    grantSuperDrops: settings.grantSuperDrops,
    counterPicksBlockDrops: settings.counterPicksBlockDrops,
    allowMoveIntoIneligible: settings.allowMoveIntoIneligible,
    minimumBidAmount: settings.minimumBidAmount,
    enableBids: settings.enableBids,
    bidsOnlyBeforeNextScheduledDraft: settings.bidsOnlyBeforeNextScheduledDraft,
    pickupSystem: settings.pickupSystem,
    scoringSystem: settings.scoringSystem,
    tradingSystem: settings.tradingSystem,
    tiebreakSystem: settings.tiebreakSystem,
    releaseSystem: settings.releaseSystem,
    ineligibleGameSystem: settings.ineligibleGameSystem,
    counterPickDeadline: settings.counterPickDeadline,
    mightReleaseDroppableDate: settings.mightReleaseDroppableDate,
    tags: { banned: [...settings.tags.banned], required: [...settings.tags.required] }
  };
}

function firstDraftFromLeagueYear(leagueYear: LeagueYearViewModel): DraftSettingsRequest | null {
  if (leagueYear.drafts.length !== 1) {
    return null;
  }
  const [draft] = leagueYear.drafts;
  return {
    name: draft.name,
    scheduledDate: draft.scheduledDate ?? undefined,
    gamesToDraft: draft.gamesToDraft,
    counterPicksToDraft: draft.counterPicksToDraft,
    counterPicksMustBeFromThisDraft: draft.counterPicksMustBeFromThisDraft,
    standardGameDraftOrderMode: draft.standardGameDraftOrderMode,
    counterPickDraftOrderMode: draft.counterPickDraftOrderMode
  };
}

function formFromLeagueYear(leagueYear: LeagueYearViewModel): EditLeagueYearForm {
  return {
    leagueYearName: leagueYear.settings.leagueYearName ?? '',
    leagueYearSettings: settingsRequestFromResponse(leagueYear.settings, leagueYear.drafts),
    firstDraft: firstDraftFromLeagueYear(leagueYear)
  };
}

interface EditLeagueData {
  leagueYear: LeagueYearViewModel | null;
  // Null for a finished year, whose settings can't change.
  form: EditLeagueYearForm | null;
  // Counts each time the form is filled from the server.
  timesLoaded: number;
  sectionValidity: Record<YearSectionKey, boolean>;
  // From the save until the saved settings are loaded again.
  saving: boolean;
  generalHasChanges: boolean;
}

export default defineComponent({
  setup() {
    return {
      confirm: useConfirm(),
      load: useRequest(),
      submit: useRequest(),
      // The width the styles below put it at.
      hasSidebar: useMediaQuery('(min-width: 992px)')
    };
  },
  components: {
    DraftCreationSettings,
    DraftStartWarnings,
    GeneralLeagueOptions: GeneralLeagueOptionsForm,
    LeagueAdvancedSettings,
    LeagueInSeasonSettings,
    LeagueRosterSettings,
    LeagueYearNameField,
    LoadingSpinner,
    SaveBar,
    SectionDropdown,
    SectionNav,
    ValidationGroup
  },
  props: {
    leagueid: { type: String, required: true },
    year: { type: Number, required: true }
  },
  data(): EditLeagueData {
    return {
      leagueYear: null,
      form: null,
      timesLoaded: 0,
      sectionValidity: { roster: true, draft: true, inSeason: true, advanced: true },
      saving: false,
      generalHasChanges: false
    };
  },
  computed: {
    isManager(): boolean {
      return this.leagueYear?.league.isManager ?? false;
    },
    isMultiDraft(): boolean {
      return (this.leagueYear?.drafts.length ?? 0) >= 2;
    },
    // The mode as the form now has it, so the sections follow its edits.
    gameMode(): GameMode {
      if (this.isMultiDraft) {
        return 'Multi Draft';
      }
      return this.form && isOneShot(this.form) ? 'One Shot' : 'Standard';
    },
    leavesOneShot(): boolean {
      return !!this.leagueYear?.settings.oneShotMode && this.gameMode !== 'One Shot';
    },
    firstDraftAsList: {
      get(): DraftSettingsRequest[] {
        return this.form?.firstDraft ? [this.form.firstDraft] : [];
      },
      set(drafts: DraftSettingsRequest[]) {
        if (this.form) {
          this.form.firstDraft = drafts[0] ?? null;
        }
      }
    },
    settingsProblems(): string[] {
      if (!this.form || !this.leagueYear) {
        return [];
      }
      // Several drafts are edited on Manage Drafts, which warns when they need more slots. The slots are added here, so having
      // too few can't stop a save.
      if (this.isMultiDraft) {
        const datesProblem = draftDatesProblem(this.form.leagueYearSettings, this.gameMode, this.leagueYear.drafts);
        return datesProblem ? [datesProblem] : [];
      }
      const addedSlots = this.form.leagueYearSettings.slots.standardGameSlots.length - this.leagueYear.settings.slots.standardGameSlots.length;
      return draftSettingsProblems(this.form.leagueYearSettings, this.gameMode, this.firstDraftAsList, mostOpenStandardSlots(this.leagueYear) + addedSlots);
    },
    // Only warned about, since a draft can have its date changed after its slots, or the other way around.
    draftStartProblems(): (DraftStartProblem | null)[] {
      if (!this.form || !this.leagueYear) {
        return [];
      }
      const { drafts } = this.leagueYear;
      const draftsAsEdited = this.form.firstDraft ? [{ ...drafts[0], ...this.form.firstDraft }] : drafts;
      return getDraftStartProblems(this.form.leagueYearSettings.slots, draftsAsEdited, getFilledSlots(this.leagueYear));
    },
    yearIsValid(): boolean {
      return Object.values(this.sectionValidity).every((valid) => valid) && this.settingsProblems.length === 0;
    },
    changedYearSections(): YearSectionKey[] {
      return this.form && this.leagueYear ? changedSections(formFromLeagueYear(this.leagueYear), this.form) : [];
    },
    yearHeading(): string {
      return `Settings for ${this.year}`;
    },
    yearSections(): NavSection[] {
      const sections: { key: YearSectionKey; title: string }[] = [
        { key: 'roster', title: 'Roster' },
        { key: 'draft', title: 'Draft' },
        { key: 'inSeason', title: 'In-Season' },
        { key: 'advanced', title: 'Advanced Settings' }
      ];
      return sections.map(({ key, title }) => ({
        key,
        title,
        to: this.sectionRoute(key),
        changed: this.changedYearSections.includes(key),
        problem: !this.sectionValidity[key] || (key === 'draft' && this.settingsProblems.length > 0)
      }));
    },
    generalSection(): NavSection {
      return { key: 'general', title: 'General League Options', to: this.sectionRoute('general'), changed: this.generalHasChanges, problem: false };
    },
    currentSection(): string {
      const sections = this.form ? [...this.yearSections, this.generalSection] : [this.generalSection];
      return (sections.find((section) => stepParam(section.key) === this.$route.query.section) ?? sections[0]).key;
    }
  },
  watch: {
    leagueid() {
      this.startOver();
    },
    year() {
      this.startOver();
    }
  },
  async created() {
    await this.fetchLeagueYear();
  },
  methods: {
    getDateHeld,
    sectionRoute(key: YearSectionKey | 'general'): RouteLocationRaw {
      return { name: 'editLeague', params: { leagueid: this.leagueid, year: this.year }, query: key === 'roster' ? {} : { section: stepParam(key) } };
    },
    async startOver(): Promise<void> {
      this.leagueYear = null;
      this.form = null;
      this.saving = false;
      this.generalHasChanges = false;
      this.submit.reset();
      await this.fetchLeagueYear();
    },
    async fetchLeagueYear(): Promise<boolean> {
      const result = await this.load.makeRequest(() => leagueClient.getLeagueYear(this.leagueid, this.year, undefined), 'Something went wrong when loading the league.');
      if (result.ok) {
        this.leagueYear = result.value;
        this.form = result.value.supportedYear.finished ? null : formFromLeagueYear(result.value);
        this.timesLoaded++;
      }
      return result.ok;
    },
    updateLeague(options: GeneralLeagueOptions): void {
      if (this.leagueYear) {
        Object.assign(this.leagueYear.league, options);
      }
    },
    async saveYear(): Promise<void> {
      if (!this.yearIsValid || this.saving || (this.leavesOneShot && !(await confirmLeavingOneShot(this.confirm, 'Confirm Settings'))) || !this.form) {
        return;
      }

      const request: EditLeagueYearRequest = {
        leagueID: this.leagueid,
        year: this.year,
        leagueYearName: this.form.leagueYearName.trim() || undefined,
        leagueYearSettings: this.form.leagueYearSettings,
        firstDraft: this.form.firstDraft ?? undefined
      };
      this.saving = true;
      const result = await this.submit.makeRequest(() => leagueManagerClient.editLeagueYearSettings(request), 'Something went wrong when saving the settings.');
      if (!result.ok) {
        this.saving = false;
        return;
      }

      makeToast(`League settings for ${this.year} have been changed.`, 'success');
      // The new slots have their IDs only now, and saving again without them would replace those slots.
      const reloaded = await this.fetchLeagueYear();
      this.saving = false;
      if (!reloaded) {
        // Another league or year being loaded overtakes this one without an error.
        if (this.load.errorInfo) {
          this.form = null;
        }
        return;
      }
      await this.$nextTick();
      (this.$refs.sections as HTMLElement | undefined)?.focus({ preventScroll: true });
    }
  }
});
</script>
<style scoped>
.edit-league {
  display: grid;
  gap: 1rem;
}

.edit-league > form {
  min-width: 0;
}

.text-well:focus {
  outline: none;
}

/* Tabbing to a control scrolls it clear of the save bar. */
.edit-league :deep(.text-well :is(a, button, input, select, textarea)) {
  scroll-margin-bottom: 11rem;
}

.section-sidebar {
  display: grid;
  gap: 1rem;
}

/* Sets the league's own options apart from the year's. A finished year has only the league's, so no line. */
.section-sidebar > nav + nav {
  padding-top: 1rem;
  border-top: 1px solid var(--bs-white);
}

@media (min-width: 992px) {
  .edit-league {
    grid-template-columns: 15rem minmax(0, 1fr);
    column-gap: 1.5rem;
  }

  .section-sidebar {
    position: sticky;
    top: calc(var(--top-nav-height, 0px) + 1rem);
    align-self: start;
  }
}
</style>
