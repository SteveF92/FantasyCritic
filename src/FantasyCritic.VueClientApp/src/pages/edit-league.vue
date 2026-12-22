<template>
  <header class="page-header">
    <div>
      <h1>Edit League Year Settings</h1>
      <router-link :to="{ name: 'league', params: { leagueid: leagueid, year: year } }"><span aria-hidden="true">←</span> Back to League</router-link>
    </div>
  </header>
  <b-alert v-if="load.errorInfo" variant="danger" :model-value="true">{{ load.errorInfo }}</b-alert>
  <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true">{{ submit.errorInfo }}</b-alert>

  <div v-if="leagueYear && !isManager" class="alert alert-danger">Only league managers can edit the league settings.</div>
  <form v-else-if="leagueYearSettings && leagueYear" @submit.prevent>
    <div class="text-well league-options">
      <div class="mb-3">
        <label for="leagueYearName" class="form-label">League Year Name (Optional)</label>
        <input
          id="leagueYearName"
          v-model="leagueYearName"
          name="League Year Name"
          type="text"
          class="form-control"
          placeholder="Leave blank to use the league name"
          aria-describedby="leagueYearName-hint" />
        <p id="leagueYearName-hint">If set, this name will be displayed instead of the league name for this specific year only.</p>
      </div>
      <leagueRosterSettings v-model="leagueYearSettings" :game-mode="gameMode"></leagueRosterSettings>
      <section v-if="isMultiDraft" class="topic-break">
        <h2>Draft Settings</h2>
        <div class="alert alert-info">
          This league has multiple drafts.
          <router-link :to="{ name: 'manageDrafts', params: { leagueid: leagueid, year: year } }">Visit the Manage Drafts page</router-link>
          to configure draft settings (games to draft, counter picks, etc.).
        </div>
      </section>
      <section v-else-if="firstDraft && !oneShotMode" class="topic-break">
        <h2>Draft Settings</h2>
        <DraftCreationSettings
          v-model="firstDraftAsList"
          :standard-games="leagueYearSettings.slots.standardGameSlots.length"
          game-mode="Standard"
          edit-mode
          :bids-only-before-next-scheduled-draft="leagueYearSettings.enableBids && leagueYearSettings.bidsOnlyBeforeNextScheduledDraft"></DraftCreationSettings>
      </section>
      <leagueInSeasonSettings
        v-model="leagueYearSettings"
        class="topic-break"
        :game-mode="gameMode"
        :is-multi-draft="isMultiDraft"
        :loaded-without-bids="!leagueYear.settings.enableBids"></leagueInSeasonSettings>
      <leagueAdvancedSettings v-model="leagueYearSettings" class="topic-break" :year="year" :game-mode="gameMode"></leagueAdvancedSettings>
    </div>

    <div v-if="settingsProblems.length > 0" class="alert alert-warning">
      <p>Some of your settings are invalid.</p>
      <ul class="mb-0">
        <li v-for="problem in settingsProblems" :key="problem">{{ problem }}</li>
      </ul>
    </div>
    <div v-else-if="!formMeta.valid" class="alert alert-warning">Some of your settings are invalid.</div>

    <div class="mb-3">
      <b-button class="col-10 offset-1" variant="primary" :disabled="!leagueYearIsValid || submit.isBusy" @click="postRequest">Confirm Settings</b-button>
    </div>
  </form>
  <loadingSpinner v-else-if="load.isBusy" />
</template>
<script lang="ts">
import { defineComponent } from 'vue';
import type { RouteLocationNormalized } from 'vue-router';

import {
  leagueClient,
  leagueManagerClient,
  type DraftSettingsRequest,
  type EditLeagueYearRequest,
  type LeagueYearSettingsRequest,
  type LeagueYearSettingsResponse,
  type LeagueYearViewModel
} from '@/api/clients';
import { buildOneShotDraft, type GameMode } from '@/utilities/leagueCreationPresets';
import { draftSettingsProblems } from '@/utilities/leagueSettingsValidation';
import { slotRequestFromViewModel } from '@/utilities/leagueSlots';
import LoadingSpinner from '@/components/generic/loadingSpinner.vue';
import DraftCreationSettings from '@/components/leagueSettings/DraftCreationSettings.vue';
import LeagueAdvancedSettings from '@/components/leagueSettings/leagueAdvancedSettings.vue';
import LeagueInSeasonSettings from '@/components/leagueSettings/leagueInSeasonSettings.vue';
import LeagueRosterSettings from '@/components/leagueSettings/leagueRosterSettings.vue';
import { useRequest } from '@/composables/useRequest';
import { parseNumberParam } from '@/router';
import { useValidationForm } from '@/validation';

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

interface EditLeagueData {
  leagueYearSettings: LeagueYearSettingsRequest | null;
  leagueYearName: string | null;
  leagueYear: LeagueYearViewModel | null;
  firstDraft: DraftSettingsRequest | null;
}

export default defineComponent({
  setup() {
    const { meta: formMeta } = useValidationForm();
    return { load: useRequest(), submit: useRequest(), formMeta };
  },
  components: {
    LoadingSpinner,
    LeagueRosterSettings,
    LeagueInSeasonSettings,
    LeagueAdvancedSettings,
    DraftCreationSettings
  },
  props: {
    leagueid: { type: String, required: true },
    year: { type: Number, required: true }
  },
  data(): EditLeagueData {
    return {
      leagueYearSettings: null,
      leagueYearName: null,
      leagueYear: null,
      firstDraft: null
    };
  },
  computed: {
    settingsProblems(): string[] {
      if (!this.leagueYearSettings || !this.leagueYear) {
        return [];
      }

      const drafts = !this.isMultiDraft && this.firstDraft ? [this.firstDraft] : this.leagueYear.drafts;
      return draftSettingsProblems(this.leagueYearSettings, this.gameMode, drafts);
    },
    leagueYearIsValid(): boolean {
      return !!this.leagueYearSettings && this.formMeta.valid && this.settingsProblems.length === 0;
    },
    isManager(): boolean {
      return this.leagueYear?.league.isManager ?? false;
    },
    oneShotMode(): boolean {
      return this.leagueYear?.settings.oneShotMode ?? false;
    },
    gameMode(): GameMode {
      return this.oneShotMode ? 'One Shot' : this.isMultiDraft ? 'Multi Draft' : 'Standard';
    },
    firstDraftAsList: {
      get(): DraftSettingsRequest[] {
        return this.firstDraft ? [this.firstDraft] : [];
      },
      set(val: DraftSettingsRequest[]) {
        this.firstDraft = val[0] ?? null;
      }
    },
    isMultiDraft(): boolean {
      return (this.leagueYear?.drafts?.length ?? 0) >= 2;
    }
  },
  watch: {
    leagueYearSettings: {
      deep: true,
      handler() {
        this.syncOneShotDraft();
      }
    },
    oneShotMode() {
      this.syncOneShotDraft();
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
    async startOver(): Promise<void> {
      this.leagueYear = null;
      this.leagueYearSettings = null;
      this.leagueYearName = null;
      this.firstDraft = null;
      this.submit.reset();
      await this.fetchLeagueYear();
    },
    syncOneShotDraft(): void {
      if (!this.oneShotMode || !this.leagueYearSettings) {
        return;
      }
      this.firstDraft = buildOneShotDraft(this.leagueYearSettings.slots.standardGameSlots.length, this.leagueYearSettings.slots.counterPickSlots.length, this.firstDraft ?? undefined);
    },
    async fetchLeagueYear(): Promise<void> {
      const result = await this.load.makeRequest(() => leagueClient.getLeagueYear(this.leagueid, this.year, undefined), 'Something went wrong when loading the league.');
      if (!result.ok) {
        return;
      }

      const leagueYear = result.value;
      this.leagueYear = leagueYear;
      this.leagueYearSettings = settingsRequestFromResponse(leagueYear.settings);
      this.leagueYearName = leagueYear.settings.leagueYearName ?? null;
      if (!this.isMultiDraft && leagueYear.drafts && leagueYear.drafts.length > 0) {
        const d = leagueYear.drafts[0];
        this.firstDraft = {
          name: d.name,
          scheduledDate: d.scheduledDate ?? undefined,
          gamesToDraft: d.gamesToDraft,
          counterPicksToDraft: d.counterPicksToDraft,
          counterPicksMustBeFromThisDraft: d.counterPicksMustBeFromThisDraft,
          standardGameDraftOrderMode: d.standardGameDraftOrderMode,
          counterPickDraftOrderMode: d.counterPickDraftOrderMode
        };
      }
      this.syncOneShotDraft();
    },
    async postRequest(): Promise<void> {
      if (!this.leagueYear || !this.leagueYearSettings) {
        throw new Error('League Year settings not initialized');
      }
      if (!this.leagueYearIsValid) {
        return;
      }

      let firstDraft: DraftSettingsRequest | undefined;
      if (!this.isMultiDraft) {
        if (!this.firstDraft) {
          throw new Error('Draft settings are not properly configured.');
        }
        firstDraft = this.firstDraft;
      }

      const request: EditLeagueYearRequest = {
        leagueID: this.leagueid,
        year: this.year,
        leagueYearName: this.leagueYearName || undefined,
        leagueYearSettings: this.leagueYearSettings,
        firstDraft: firstDraft
      };
      const result = await this.submit.makeRequest(() => leagueManagerClient.editLeagueYearSettings(request), 'Something went wrong when saving the settings.');
      if (!result.ok) {
        window.scroll({
          top: 0,
          left: 0,
          behavior: 'smooth'
        });
        return;
      }

      this.$router.push({ name: 'league', params: { leagueid: this.leagueid, year: this.year } });
    }
  }
});
</script>
<style scoped>
.league-options {
  margin-bottom: 10px;
}
</style>
