<template>
  <b-alert v-if="load.errorInfo" variant="danger" :model-value="true">{{ load.errorInfo }}</b-alert>
  <b-alert v-if="successMessage" variant="success" :model-value="true" dismissible @close="successMessage = null">{{ successMessage }}</b-alert>

  <div v-if="leagueYear">
    <header class="page-header">
      <div>
        <h1>Manage Drafts — {{ leagueYear.settings.leagueYearName || leagueYear.league.leagueName }} {{ year }}</h1>
        <router-link :to="{ name: 'league', params: { leagueid: leagueid, year: year } }"><span aria-hidden="true">←</span> Back to League</router-link>
      </div>
    </header>

    <div v-if="!isManager" class="alert alert-danger">You do not have permission to manage drafts for this league.</div>

    <template v-else>
      <div v-for="draft in leagueYear.drafts" :key="draft.draftID" class="mb-3">
        <div class="text-well">
          <div class="draft-card-header">
            <h2>Draft {{ draft.draftNumber }}: {{ draft.name }}</h2>
            <b-badge :variant="statusVariant(draft)">{{ statusLabel(draft) }}</b-badge>
          </div>

          <div v-if="unfilledSlots && draft.draftID === nextDraft?.draftID" id="unfilledSlotsReminder" class="alert alert-warning mt-2 mb-0">
            STEVEWRITES {{ unfilledSlots.openSlots }} {{ unfilledSlots.gamesLeftToDraft }}
          </div>

          <div v-if="editingDraftId !== draft.draftID" class="mt-2">
            <dl class="label-value-list mb-0">
              <div>
                <dt>{{ draftDateLabel(draft) }}:</dt>
                <dd>{{ draft.playStarted ? draftStartedDisplay(draft) : draft.scheduledDate || '—' }}</dd>
              </div>
              <div>
                <dt>Games to Draft:</dt>
                <dd>{{ draft.gamesToDraft }}</dd>
              </div>
              <div>
                <dt>Counter Picks to Draft:</dt>
                <dd>{{ draft.counterPicksToDraft }}</dd>
              </div>
              <div>
                <dt>Draft Style for Standard Games:</dt>
                <dd>{{ draft.standardGameDraftOrderMode }}</dd>
              </div>
              <div v-if="draft.counterPicksToDraft > 0">
                <dt>Draft Style for Counter Picks:</dt>
                <dd>{{ draft.counterPickDraftOrderMode }}</dd>
              </div>
              <div v-if="draft.draftNumber > 1 && draft.counterPicksToDraft > 0">
                <dt>Counter Picks From This Draft Only:</dt>
                <dd>{{ draft.counterPicksMustBeFromThisDraft ? 'Yes' : 'No' }}</dd>
              </div>
            </dl>
            <div v-if="!yearFinished" class="button-row mt-2">
              <b-button v-if="editingDraftId === null" size="sm" variant="info" @click="startEdit(draft)">Edit</b-button>
              <b-button
                v-if="editingDraftId === null && deletingDraftId === null && draft.draftNumber > 1 && draft.playStatus === 'NotStartedDraft'"
                size="sm"
                variant="danger"
                class="ms-2"
                @click="confirmDelete(draft)">
                Delete
              </b-button>

              <div v-if="deletingDraftId === draft.draftID" class="alert alert-warning mt-2">
                <b-alert v-if="remove.errorInfo" variant="danger" :model-value="true">{{ remove.errorInfo }}</b-alert>
                <p>
                  Are you sure you want to delete
                  <strong>{{ draft.name }}</strong
                  >? This cannot be undone.
                </p>
                <div class="button-row">
                  <b-button size="sm" variant="danger" :disabled="remove.isBusy" @click="submitDelete(draft)">Confirm Delete</b-button>
                  <b-button size="sm" variant="secondary" :disabled="remove.isBusy" @click="cancelDelete()">Cancel</b-button>
                </div>
              </div>
            </div>
          </div>

          <ValidationForm v-else v-slot="{ meta }" as="">
            <form class="mt-2" @submit.prevent="submitEdit(draft, meta.valid)">
              <b-alert v-if="edit.errorInfo" variant="danger" :model-value="true">{{ edit.errorInfo }}</b-alert>
              <b-alert v-if="editTooManyGames" variant="warning" :model-value="true">{{ editTooManyGames }}</b-alert>
              <div class="mb-3">
                <label class="form-label" for="editDraftName">Draft Name</label>
                <ValidationField v-slot="{ errors }" :model-value="editForm.name" name="Draft Name" rules="required">
                  <input id="editDraftName" v-model="editForm.name" type="text" class="form-control" aria-describedby="editDraftName-error" />
                  <span id="editDraftName-error" class="text-danger">{{ errors[0] }}</span>
                </ValidationField>
              </div>
              <draftFields
                v-model:styles-unlocked="editStylesUnlocked"
                :model-value="editForm"
                id-suffix="edit"
                :first-draft="draft.draftNumber === 1"
                :date-required="draft.draftNumber > 1 && laterDraftsNeedDates"
                allow-no-games
                :started="draft.playStarted"
                @update:model-value="(changed) => Object.assign(editForm, changed)"></draftFields>
              <div v-for="problem in editDraftProblems" :key="problem" class="alert alert-warning">{{ problem }}</div>
              <div class="button-row">
                <b-button type="submit" size="sm" variant="primary" :disabled="!meta.valid || editDraftProblems.length > 0 || edit.isBusy">Save</b-button>
                <b-button size="sm" variant="secondary" :disabled="edit.isBusy" @click="cancelEdit()">Cancel</b-button>
              </div>
            </form>
          </ValidationForm>
        </div>
      </div>

      <section v-if="!yearFinished && !activeDraft" class="topic-break">
        <h2>Add Another Draft</h2>
        <b-alert v-if="create.errorInfo" variant="danger" :model-value="true">{{ create.errorInfo }}</b-alert>
        <ValidationForm v-slot="{ meta, resetForm }" as="">
          <form @submit.prevent>
            <div class="text-well">
              <b-alert v-if="newTooManyGames" variant="warning" :model-value="true">{{ newTooManyGames }}</b-alert>
              <div class="mb-3">
                <label class="form-label" for="newDraftName">Draft Name</label>
                <ValidationField v-slot="{ errors }" :model-value="newDraft.name" name="Draft Name" rules="required">
                  <input id="newDraftName" v-model="newDraft.name" type="text" class="form-control" placeholder="e.g. Summer Draft" aria-describedby="newDraftName-error" />
                  <span id="newDraftName-error" class="text-danger">{{ errors[0] }}</span>
                </ValidationField>
              </div>
              <draftFields
                v-model:styles-unlocked="newStylesUnlocked"
                :model-value="newDraft"
                id-suffix="new"
                :first-draft="false"
                :date-required="laterDraftsNeedDates"
                allow-no-games
                explain-styles
                @update:model-value="(changed) => Object.assign(newDraft, changed)"></draftFields>
              <div class="mb-3">
                <label class="form-label" for="newDraftAdditionalStandardGames">Additional Standard Games</label>
                <div id="newDraftAdditionalStandardGames-hint" class="alert alert-info">
                  If you want, you can expand the total roster size to make room for this draft's picks. If you already have all the slots you want set up, you can leave this at 0.
                </div>
                <ValidationField v-slot="{ errors }" :model-value="additionalStandardGames" name="Additional Standard Games" rules="required|min_value:0|integer">
                  <input
                    id="newDraftAdditionalStandardGames"
                    v-model.number="additionalStandardGames"
                    type="number"
                    min="0"
                    class="form-control"
                    aria-describedby="newDraftAdditionalStandardGames-hint newDraftAdditionalStandardGames-error" />
                  <span id="newDraftAdditionalStandardGames-error" class="text-danger">{{ errors[0] }}</span>
                </ValidationField>
              </div>
              <div class="mb-3">
                <label class="form-label" for="newDraftAdditionalCounterPicks">Additional Counter Picks</label>
                <ValidationField
                  v-slot="{ errors }"
                  :model-value="additionalCounterPicks"
                  name="Additional Counter Picks"
                  :rules="`required|min_value:0|max_value:${additionalCounterPicksLimit(currentSlotCounts, additionalStandardGames)}|integer`">
                  <input
                    id="newDraftAdditionalCounterPicks"
                    v-model.number="additionalCounterPicks"
                    type="number"
                    min="0"
                    class="form-control"
                    aria-describedby="newDraftAdditionalCounterPicks-error" />
                  <span id="newDraftAdditionalCounterPicks-error" class="text-danger">{{ errors[0] }}</span>
                </ValidationField>
              </div>
              <div v-for="problem in newDraftProblems" :key="problem" class="alert alert-warning">{{ problem }}</div>
              <div class="text-end">
                <b-button variant="success" :disabled="!meta.valid || newDraftProblems.length > 0 || create.isBusy" @click="submitNewDraft(meta.valid, resetForm)"> Add Draft </b-button>
              </div>
            </div>
          </form>
        </ValidationForm>
      </section>
      <div v-else-if="!yearFinished" class="alert alert-info topic-break">You cannot add a draft while one is in progress.</div>
    </template>
  </div>

  <loadingSpinner v-else class="mt-4" />
</template>
<script lang="ts">
import { defineComponent } from 'vue';
import type { RouteLocationNormalized } from 'vue-router';
import type { ColorVariant } from 'bootstrap-vue-next';
import { DateTime } from 'luxon';

import {
  leagueClient,
  leagueManagerClient,
  type CreateLeagueDraftRequest,
  type DeleteLeagueDraftRequest,
  type DraftSettingsRequest,
  type EditLeagueDraftRequest,
  type LeagueDraftViewModel,
  type LeagueYearViewModel
} from '@/api/clients';
import { useConfirm } from '@/utilities/confirm';
import { mostOpenStandardSlots, slotsLeftUnfilled, type UnfilledSlots } from '@/utilities/draftSlots';
import { usesDefaultDraftOrderModes } from '@/utilities/leagueCreationPresets';
import { additionalCounterPicksLimit, bidsStopAtNextDraft, draftDatesProblem, emptyDraftProblem, tooManyGamesToDraftWarning } from '@/utilities/leagueSettingsValidation';
import { newSlotRequest } from '@/utilities/leagueSlots';
import { confirmLeavingOneShot } from '@/utilities/leavingOneShot';
import LoadingSpinner from '@/components/generic/loadingSpinner.vue';
import DraftFields from '@/components/leagueSettings/draftFields.vue';
import { useRequest } from '@/composables/useRequest';
import { parseNumberParam } from '@/router';

definePage({
  name: 'manageDrafts',
  path: '/manage-drafts/:leagueid/:year',
  meta: {
    title: 'Manage Drafts'
  },
  props: (route: RouteLocationNormalized<'manageDrafts'>) => {
    const parsedYear = parseNumberParam(route.params.year);

    return {
      leagueid: route.params.leagueid,
      year: parsedYear
    };
  }
});

const DRAFT_STATUS_LABELS: Record<string, string> = {
  NotStartedDraft: 'Not Started',
  Drafting: 'In Progress',
  DraftPaused: 'Paused',
  DraftFinal: 'Completed'
};

const DRAFT_STATUS_VARIANTS: Record<string, ColorVariant> = {
  NotStartedDraft: 'secondary',
  Drafting: 'success',
  DraftPaused: 'warning',
  DraftFinal: 'info'
};

type DraftForm = DraftSettingsRequest & { name: string };

function emptyDraftForm(): DraftForm {
  return {
    name: '',
    scheduledDate: undefined,
    gamesToDraft: 1,
    counterPicksToDraft: 0,
    counterPicksMustBeFromThisDraft: true,
    standardGameDraftOrderMode: 'Snake',
    counterPickDraftOrderMode: 'Snake'
  };
}

interface ManageDraftsData {
  leagueYear: LeagueYearViewModel | null;
  editingDraftId: string | null;
  editForm: DraftForm;
  editStylesUnlocked: boolean;
  deletingDraftId: string | null;
  newDraft: DraftForm;
  newStylesUnlocked: boolean;
  additionalStandardGames: number;
  additionalCounterPicks: number;
  successMessage: string | null;
}

export default defineComponent({
  setup() {
    return { confirm: useConfirm(), load: useRequest(), edit: useRequest(), remove: useRequest(), create: useRequest() };
  },
  components: {
    DraftFields,
    LoadingSpinner
  },
  props: {
    leagueid: { type: String, required: true },
    year: { type: Number, required: true }
  },
  data(): ManageDraftsData {
    return {
      leagueYear: null,
      editingDraftId: null,
      editForm: emptyDraftForm(),
      editStylesUnlocked: false,
      deletingDraftId: null,
      newDraft: emptyDraftForm(),
      newStylesUnlocked: false,
      additionalStandardGames: 0,
      additionalCounterPicks: 0,
      successMessage: null
    };
  },
  computed: {
    isManager(): boolean {
      return this.leagueYear?.league?.isManager ?? false;
    },
    activeDraft(): LeagueDraftViewModel | null {
      return this.leagueYear?.drafts?.find((d) => d.draftIsActive || d.draftIsPaused) ?? null;
    },
    yearFinished(): boolean {
      return this.leagueYear?.supportedYear.finished ?? false;
    },
    currentSlotCounts(): { standardGames: number; counterPicks: number } {
      const slots = this.leagueYear?.settings.slots;
      return { standardGames: slots?.standardGameSlots.length ?? 0, counterPicks: slots?.counterPickSlots.length ?? 0 };
    },
    openSlots(): number {
      return this.leagueYear ? mostOpenStandardSlots(this.leagueYear) : 0;
    },
    unfilledSlots(): UnfilledSlots | null {
      return this.leagueYear && slotsLeftUnfilled(this.leagueYear);
    },
    nextDraft(): LeagueDraftViewModel | null {
      return this.leagueYear?.drafts.find((draft) => !draft.playStarted) ?? null;
    },
    laterDraftsNeedDates(): boolean {
      return !!this.leagueYear && bidsStopAtNextDraft(this.leagueYear.settings);
    },
    editingDraft(): LeagueDraftViewModel | null {
      return this.leagueYear?.drafts.find((draft) => draft.draftID === this.editingDraftId) ?? null;
    },
    editDraftProblems(): string[] {
      // Only a started draft's name can change.
      if (!this.editingDraft || this.editingDraft.playStarted) {
        return [];
      }
      return this.draftProblems(this.editForm, this.editingDraft.draftNumber > 1);
    },
    newDraftProblems(): string[] {
      return this.draftProblems(this.newDraft, true);
    },
    isOneShot(): boolean {
      return this.leagueYear?.settings.oneShotMode ?? false;
    },
    // A One Shot league's only draft fills the whole roster.
    editLeavesOneShot(): boolean {
      const { standardGames, counterPicks } = this.currentSlotCounts;
      return this.isOneShot && (this.editForm.gamesToDraft !== standardGames || this.editForm.counterPicksToDraft !== counterPicks);
    },
    editTooManyGames(): string | null {
      if (!this.leagueYear || !this.editingDraft || this.editingDraft.playStarted) {
        return null;
      }
      const drafts = this.leagueYear.drafts.map((draft) => (draft.draftID === this.editingDraftId ? this.editForm : draft));
      return tooManyGamesToDraftWarning(drafts, this.currentSlotCounts.standardGames, this.openSlots);
    },
    newTooManyGames(): string | null {
      // Not on an untouched form, whose one game would already be too many for a roster that's all drafted.
      if (!this.leagueYear || !this.newDraft.name.trim()) {
        return null;
      }
      const addedSlots = this.additionalStandardGames || 0;
      return tooManyGamesToDraftWarning([...this.leagueYear.drafts, this.newDraft], this.currentSlotCounts.standardGames + addedSlots, this.openSlots + addedSlots);
    }
  },
  async created() {
    await this.fetchLeagueYear();
  },
  methods: {
    additionalCounterPicksLimit,
    draftProblems(draft: DraftForm, isLaterDraft: boolean): string[] {
      const datesProblem = this.leagueYear && isLaterDraft ? draftDatesProblem(this.leagueYear.settings, 'Multi Draft', [this.leagueYear.drafts[0], draft]) : null;
      return [emptyDraftProblem(draft), datesProblem].filter((problem) => problem !== null);
    },
    async fetchLeagueYear(): Promise<void> {
      const result = await this.load.makeRequest(() => leagueClient.getLeagueYear(this.leagueid, this.year, undefined), 'Failed to load league data.');
      if (result.ok) {
        this.leagueYear = result.value;
      }
    },
    draftDateLabel(draft: LeagueDraftViewModel): string {
      return draft.playStarted ? 'Date Held' : 'Scheduled Date';
    },
    draftStartedDisplay(draft: LeagueDraftViewModel): string {
      if (!draft.draftStartedTimestamp) {
        return '—';
      }
      return DateTime.fromISO(draft.draftStartedTimestamp).toFormat('MMMM dd, yyyy');
    },
    statusLabel(draft: LeagueDraftViewModel): string {
      return DRAFT_STATUS_LABELS[draft.playStatus] ?? draft.playStatus;
    },
    statusVariant(draft: LeagueDraftViewModel): ColorVariant {
      return DRAFT_STATUS_VARIANTS[draft.playStatus] ?? 'secondary';
    },
    startEdit(draft: LeagueDraftViewModel): void {
      this.editingDraftId = draft.draftID;
      this.editForm = {
        name: draft.name,
        scheduledDate: draft.scheduledDate,
        gamesToDraft: draft.gamesToDraft,
        counterPicksToDraft: draft.counterPicksToDraft,
        counterPicksMustBeFromThisDraft: draft.counterPicksMustBeFromThisDraft,
        standardGameDraftOrderMode: draft.standardGameDraftOrderMode,
        counterPickDraftOrderMode: draft.counterPickDraftOrderMode
      };
      this.editStylesUnlocked = !usesDefaultDraftOrderModes(this.editForm);
      this.deletingDraftId = null;
      this.edit.reset();
    },
    cancelEdit(): void {
      this.editingDraftId = null;
      this.edit.reset();
    },
    async submitEdit(draft: LeagueDraftViewModel, formValid: boolean): Promise<void> {
      if (!formValid || this.editDraftProblems.length > 0) {
        return;
      }

      if (this.editLeavesOneShot && !(await confirmLeavingOneShot(this.confirm, 'Save'))) {
        return;
      }

      const request: EditLeagueDraftRequest = {
        draftID: draft.draftID,
        leagueID: this.leagueid,
        year: this.year,
        ...this.editForm,
        name: this.editForm.name.trim()
      };
      const result = await this.edit.makeRequest(() => leagueManagerClient.editLeagueDraft(request), 'An error occurred saving the draft.');
      if (result.ok) {
        this.editingDraftId = null;
        await this.fetchLeagueYear();
      }
    },
    confirmDelete(draft: LeagueDraftViewModel): void {
      this.deletingDraftId = draft.draftID;
      this.editingDraftId = null;
      this.remove.reset();
    },
    cancelDelete(): void {
      this.deletingDraftId = null;
      this.remove.reset();
    },
    async submitDelete(draft: LeagueDraftViewModel): Promise<void> {
      const request: DeleteLeagueDraftRequest = {
        draftID: draft.draftID,
        leagueID: this.leagueid,
        year: this.year
      };
      const result = await this.remove.makeRequest(() => leagueManagerClient.deleteLeagueDraft(request), 'An error occurred deleting the draft.');
      if (result.ok) {
        this.deletingDraftId = null;
        await this.fetchLeagueYear();
      }
    },
    resetNewDraftForm(): void {
      this.newDraft = emptyDraftForm();
      this.newStylesUnlocked = false;
      this.additionalStandardGames = 0;
      this.additionalCounterPicks = 0;
    },
    async submitNewDraft(formValid: boolean, resetForm: () => void): Promise<void> {
      if (!formValid || this.newDraftProblems.length > 0) {
        return;
      }

      if (this.isOneShot && !(await confirmLeavingOneShot(this.confirm, 'Add Draft'))) {
        return;
      }

      this.successMessage = null;
      const draftName = this.newDraft.name.trim();
      const request: CreateLeagueDraftRequest = {
        leagueID: this.leagueid,
        year: this.year,
        ...this.newDraft,
        name: draftName,
        additionalSlots: {
          standardGameSlots: Array.from({ length: this.additionalStandardGames }, () => newSlotRequest()),
          counterPickSlots: Array.from({ length: this.additionalCounterPicks }, () => newSlotRequest())
        }
      };

      const result = await this.create.makeRequest(() => leagueManagerClient.createLeagueDraft(request), 'An error occurred adding the draft.');
      if (!result.ok) {
        return;
      }

      this.resetNewDraftForm();
      resetForm();
      await this.fetchLeagueYear();
      this.successMessage = `Draft "${draftName}" was added.`;
      this.$nextTick(() => {
        window.scrollTo({ top: 0, behavior: 'smooth' });
      });
    }
  }
});
</script>
<style scoped>
.draft-card-header {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 0.5rem;
}

.draft-card-header h2 {
  margin: 0;
  font-size: 25px;
}
</style>
