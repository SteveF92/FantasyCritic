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
    <div class="section-sidebar">
      <div class="section-groups">
        <sectionNav v-if="form" :heading="`Settings for ${year}`" :sections="yearSections" :current="currentSection"></sectionNav>
        <sectionNav aria-label="General League Options" :sections="[generalSection]" :current="currentSection"></sectionNav>
      </div>
    </div>
    <!-- Every section stays mounted, so the hidden ones keep their fields and validation. New settings from the server
         start them all again. -->
    <form v-if="form" v-show="currentSection !== 'general'" :key="timesLoaded" @submit.prevent>
      <div ref="sections" class="text-well" tabindex="-1" :inert="saving">
        <validationGroup v-show="currentSection === 'roster'" v-model:valid="sectionValidity.roster">
          <div class="mb-3">
            <leagueYearNameField v-model="form.leagueYearName"></leagueYearNameField>
          </div>
          <leagueRosterSettings v-model="form.leagueYearSettings" :game-mode="gameMode"></leagueRosterSettings>
        </validationGroup>
        <template v-if="!oneShotMode">
          <validationGroup v-show="currentSection === 'draft'" v-model:valid="sectionValidity.draft">
            <h2>Draft Settings</h2>
            <div v-if="isMultiDraft" class="alert alert-info mb-0">
              This league has multiple drafts.
              <router-link :to="{ name: 'manageDrafts', params: { leagueid: leagueid, year: year } }">Visit the Manage Drafts page</router-link>
              to configure draft settings (games to draft, counter picks, etc.).
            </div>
            <DraftCreationSettings
              v-else-if="form.firstDraft"
              v-model="firstDraftAsList"
              :standard-games="form.leagueYearSettings.slots.standardGameSlots.length"
              game-mode="Standard"
              edit-mode
              :bids-only-before-next-scheduled-draft="form.leagueYearSettings.enableBids && form.leagueYearSettings.bidsOnlyBeforeNextScheduledDraft"></DraftCreationSettings>
          </validationGroup>
          <validationGroup v-show="currentSection === 'inSeason'" v-model:valid="sectionValidity.inSeason">
            <leagueInSeasonSettings
              v-model="form.leagueYearSettings"
              :game-mode="gameMode"
              :is-multi-draft="isMultiDraft"
              :loaded-without-bids="!leagueYear.settings.enableBids"></leagueInSeasonSettings>
          </validationGroup>
        </template>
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
  type LeagueYearSettingsRequest,
  type LeagueYearSettingsResponse,
  type LeagueYearViewModel
} from '@/api/clients';
import { changedSections, type EditLeagueYearForm, type YearSectionKey } from '@/utilities/editLeagueForm';
import { buildOneShotDraft, type GameMode } from '@/utilities/leagueCreationPresets';
import { draftSettingsProblems } from '@/utilities/leagueSettingsValidation';
import { slotRequestFromViewModel } from '@/utilities/leagueSlots';
import { stepParam } from '@/utilities/stepper';
import { makeToast } from '@/utilities/toast';
import LoadingSpinner from '@/components/generic/loadingSpinner.vue';
import SaveBar from '@/components/generic/saveBar.vue';
import SectionNav, { type NavSection } from '@/components/generic/sectionNav.vue';
import ValidationGroup from '@/components/generic/validationGroup.vue';
import DraftCreationSettings from '@/components/leagueSettings/DraftCreationSettings.vue';
import GeneralLeagueOptionsForm, { type GeneralLeagueOptions } from '@/components/leagueSettings/generalLeagueOptions.vue';
import LeagueAdvancedSettings from '@/components/leagueSettings/leagueAdvancedSettings.vue';
import LeagueInSeasonSettings from '@/components/leagueSettings/leagueInSeasonSettings.vue';
import LeagueRosterSettings from '@/components/leagueSettings/leagueRosterSettings.vue';
import LeagueYearNameField from '@/components/leagueSettings/leagueYearNameField.vue';
import { useRequest } from '@/composables/useRequest';
import { useUnsavedChanges } from '@/composables/useUnsavedChanges';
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

function settingsRequestFromResponse(settings: LeagueYearSettingsResponse): LeagueYearSettingsRequest {
  return {
    year: settings.year,
    leagueYearName: settings.leagueYearName,
    slots: {
      standardGameSlots: settings.slots.standardGameSlots.map(slotRequestFromViewModel),
      counterPickSlots: settings.slots.counterPickSlots.map(slotRequestFromViewModel)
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
  const { slots } = leagueYear.settings;
  const [draft] = leagueYear.drafts;
  const firstDraft = {
    name: draft.name,
    scheduledDate: draft.scheduledDate ?? undefined,
    gamesToDraft: draft.gamesToDraft,
    counterPicksToDraft: draft.counterPicksToDraft,
    counterPicksMustBeFromThisDraft: draft.counterPicksMustBeFromThisDraft,
    standardGameDraftOrderMode: draft.standardGameDraftOrderMode,
    counterPickDraftOrderMode: draft.counterPickDraftOrderMode
  };
  return leagueYear.settings.oneShotMode ? buildOneShotDraft(slots.standardGameSlots.length, slots.counterPickSlots.length, firstDraft) : firstDraft;
}

function formFromLeagueYear(leagueYear: LeagueYearViewModel): EditLeagueYearForm {
  return {
    leagueYearName: leagueYear.settings.leagueYearName ?? '',
    leagueYearSettings: settingsRequestFromResponse(leagueYear.settings),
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
    return { unsavedChanges: useUnsavedChanges('STEVEWRITES', 'STEVEWRITES'), load: useRequest(), submit: useRequest() };
  },
  components: {
    DraftCreationSettings,
    GeneralLeagueOptions: GeneralLeagueOptionsForm,
    LeagueAdvancedSettings,
    LeagueInSeasonSettings,
    LeagueRosterSettings,
    LeagueYearNameField,
    LoadingSpinner,
    SaveBar,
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
    oneShotMode(): boolean {
      return this.leagueYear?.settings.oneShotMode ?? false;
    },
    isMultiDraft(): boolean {
      return (this.leagueYear?.drafts.length ?? 0) >= 2;
    },
    gameMode(): GameMode {
      return this.oneShotMode ? 'One Shot' : this.isMultiDraft ? 'Multi Draft' : 'Standard';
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
      const drafts = this.form.firstDraft ? [this.form.firstDraft] : this.leagueYear.drafts;
      return draftSettingsProblems(this.form.leagueYearSettings, this.gameMode, drafts);
    },
    yearIsValid(): boolean {
      return Object.values(this.sectionValidity).every((valid) => valid) && this.settingsProblems.length === 0;
    },
    changedYearSections(): YearSectionKey[] {
      return this.form && this.leagueYear ? changedSections(formFromLeagueYear(this.leagueYear), this.form) : [];
    },
    hasUnsavedChanges(): boolean {
      return this.changedYearSections.length > 0 || this.generalHasChanges;
    },
    yearSections(): NavSection[] {
      const sections: { key: YearSectionKey; title: string }[] = [
        { key: 'roster', title: 'Roster' },
        { key: 'draft', title: 'Draft' },
        { key: 'inSeason', title: 'In-Season' },
        { key: 'advanced', title: 'Advanced Settings' }
      ];
      return sections
        .filter(({ key }) => !this.oneShotMode || (key !== 'draft' && key !== 'inSeason'))
        .map(({ key, title }) => ({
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
    // A One Shot league's draft takes its whole roster.
    'form.leagueYearSettings.slots'(slots: LeagueYearSettingsRequest['slots'] | undefined) {
      if (this.oneShotMode && this.form && slots) {
        this.form.firstDraft = buildOneShotDraft(slots.standardGameSlots.length, slots.counterPickSlots.length, this.form.firstDraft ?? undefined);
      }
    },
    hasUnsavedChanges: {
      flush: 'sync',
      handler(hasUnsavedChanges: boolean) {
        this.unsavedChanges = hasUnsavedChanges;
      }
    },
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
      if (!this.form || !this.yearIsValid || this.saving) {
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

      makeToast('STEVEWRITES', 'success');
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
  container-type: inline-size;
}

.section-groups {
  display: grid;
  gap: 1rem;
}

/* Sets the league's own options apart from the year's. A finished year has only the league's, so no line. */
.section-groups > nav + nav {
  padding-top: 1rem;
  border-top: 1px solid var(--bs-white);
}

/* Room for every pill in one row, which the sidebar and a phone don't have. The markers can still make them too wide, and
   then the league's pill wraps, leaving its line outside the edge, where it's clipped. */
@container (min-width: 42.5rem) {
  .section-groups {
    display: flex;
    flex-wrap: wrap;
    align-items: flex-end;
    gap: 0.5rem 2rem;
    clip-path: inset(-0.5rem);
  }

  .section-groups > nav + nav {
    position: relative;
    padding-top: 0;
    border-top: 0;
  }

  .section-groups > nav + nav::before {
    content: '';
    position: absolute;
    top: 0;
    bottom: 0;
    left: -1rem;
    border-left: 1px solid var(--bs-white);
  }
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
