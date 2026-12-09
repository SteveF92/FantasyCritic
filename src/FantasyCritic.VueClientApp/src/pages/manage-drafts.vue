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
        <b-card>
          <div class="draft-card-header">
            <h2>Draft {{ draft.draftNumber }}: {{ draft.name }}</h2>
            <b-badge :variant="statusVariant(draft)">{{ statusLabel(draft) }}</b-badge>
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
              <div v-if="leagueYear.drafts.length > 1 && draft.counterPicksToDraft > 0">
                <dt>Counter Picks From This Draft Only:</dt>
                <dd>{{ draft.counterPicksMustBeFromThisDraft ? 'Yes' : 'No' }}</dd>
              </div>
            </dl>
            <div class="button-row mt-2">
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
              <div class="mb-3">
                <label class="form-label" for="editDraftName">Draft Name</label>
                <ValidationField v-slot="{ errors }" :model-value="editForm.name" name="Draft Name" rules="required">
                  <input id="editDraftName" v-model="editForm.name" type="text" class="form-control" aria-describedby="editDraftName-error" />
                  <span id="editDraftName-error" class="text-danger">{{ errors[0] }}</span>
                </ValidationField>
              </div>
              <div class="mb-3">
                <label class="form-label" for="editDraftScheduledDate">Scheduled Date (optional)</label>
                <input id="editDraftScheduledDate" v-model="editForm.scheduledDate" type="date" class="form-control" />
              </div>
              <div class="mb-3">
                <label class="form-label" for="editDraftGamesToDraft">Games to Draft</label>
                <ValidationField v-slot="{ errors }" :model-value="editForm.gamesToDraft" name="Games to Draft" rules="required|min_value:0|max_value:50|integer">
                  <input
                    id="editDraftGamesToDraft"
                    v-model.number="editForm.gamesToDraft"
                    type="number"
                    class="form-control"
                    :disabled="draft.playStatus !== 'NotStartedDraft'"
                    aria-describedby="editDraftGamesToDraft-error editDraftStarted-hint" />
                  <span id="editDraftGamesToDraft-error" class="text-danger">{{ errors[0] }}</span>
                </ValidationField>
                <small v-if="draft.playStatus !== 'NotStartedDraft'" id="editDraftStarted-hint" class="text-body-secondary">Cannot change after draft has started.</small>
              </div>
              <div class="mb-3">
                <label class="form-label" for="editDraftCounterPicksToDraft">Counter Picks to Draft</label>
                <ValidationField
                  v-slot="{ errors }"
                  :model-value="editForm.counterPicksToDraft"
                  name="Counter Picks to Draft"
                  :rules="`required|min_value:0|max_value:${counterPicksToDraftLimit(editForm)}|integer`">
                  <input
                    id="editDraftCounterPicksToDraft"
                    v-model.number="editForm.counterPicksToDraft"
                    type="number"
                    class="form-control"
                    :disabled="draft.playStatus !== 'NotStartedDraft'"
                    aria-describedby="editDraftCounterPicksToDraft-error" />
                  <span id="editDraftCounterPicksToDraft-error" class="text-danger">{{ errors[0] }}</span>
                </ValidationField>
              </div>
              <div v-if="leagueYear.drafts.length > 1 && editForm.counterPicksToDraft > 0" class="mb-3">
                <b-form-checkbox v-model="editForm.counterPicksMustBeFromThisDraft" :disabled="draft.playStatus !== 'NotStartedDraft'">
                  <span class="checkbox-label">Require counter picks to be made on games taken during this draft.</span>
                  <p>
                    If checked, all of the counter picks included in this draft must be of the standard games taken in this draft. If you don't enable this, players will be able to counter pick a game
                    that was drafted in a previous draft. It's recommended that you keep this enabled.
                  </p>
                </b-form-checkbox>
              </div>
              <div v-if="editDraftProblem" class="alert alert-warning">{{ editDraftProblem }}</div>
              <div class="button-row">
                <b-button type="submit" size="sm" variant="primary" :disabled="!meta.valid || !!editDraftProblem || edit.isBusy">Save</b-button>
                <b-button size="sm" variant="secondary" :disabled="edit.isBusy" @click="cancelEdit()">Cancel</b-button>
              </div>
            </form>
          </ValidationForm>
        </b-card>
      </div>

      <section v-if="!activeDraft" class="topic-break">
        <h2>Add Another Draft</h2>
        <b-alert v-if="create.errorInfo" variant="danger" :model-value="true">{{ create.errorInfo }}</b-alert>
        <ValidationForm v-slot="{ meta, resetForm }" as="">
          <form @submit.prevent>
            <b-card>
              <div class="mb-3">
                <label class="form-label" for="newDraftName">Draft Name</label>
                <ValidationField v-slot="{ errors }" :model-value="newDraft.name" name="Draft Name" rules="required">
                  <input id="newDraftName" v-model="newDraft.name" type="text" class="form-control" placeholder="e.g. Summer Draft" aria-describedby="newDraftName-error" />
                  <span id="newDraftName-error" class="text-danger">{{ errors[0] }}</span>
                </ValidationField>
              </div>
              <div class="mb-3">
                <label class="form-label" for="newDraftScheduledDate">Scheduled Date (optional)</label>
                <input id="newDraftScheduledDate" v-model="newDraft.scheduledDate" type="date" class="form-control" />
              </div>
              <div class="mb-3">
                <label class="form-label" for="newDraftGamesToDraft">Games to Draft</label>
                <ValidationField v-slot="{ errors }" :model-value="newDraft.gamesToDraft" name="Games to Draft" rules="required|min_value:0|max_value:50|integer">
                  <input id="newDraftGamesToDraft" v-model.number="newDraft.gamesToDraft" type="number" min="0" class="form-control" aria-describedby="newDraftGamesToDraft-error" />
                  <span id="newDraftGamesToDraft-error" class="text-danger">{{ errors[0] }}</span>
                </ValidationField>
              </div>
              <div class="mb-3">
                <label class="form-label" for="newDraftCounterPicksToDraft">Counter Picks to Draft</label>
                <ValidationField
                  v-slot="{ errors }"
                  :model-value="newDraft.counterPicksToDraft"
                  name="Counter Picks to Draft"
                  :rules="`required|min_value:0|max_value:${counterPicksToDraftLimit(newDraft)}|integer`">
                  <input
                    id="newDraftCounterPicksToDraft"
                    v-model.number="newDraft.counterPicksToDraft"
                    type="number"
                    min="0"
                    class="form-control"
                    aria-describedby="newDraftCounterPicksToDraft-error" />
                  <span id="newDraftCounterPicksToDraft-error" class="text-danger">{{ errors[0] }}</span>
                </ValidationField>
              </div>
              <div v-if="newDraft.counterPicksToDraft > 0" class="mb-3">
                <b-form-checkbox v-model="newDraft.counterPicksMustBeFromThisDraft">
                  <span class="checkbox-label">Require counter picks to be made on games taken during this draft.</span>
                  <p>
                    If checked, all of the counter picks included in this draft must be of the standard games taken in this draft. If you don't enable this, players will be able to counter pick a game
                    that was drafted in a previous draft. It's recommended that you keep this enabled.
                  </p>
                </b-form-checkbox>
              </div>
              <div class="mb-3">
                <label class="form-label" for="newDraftAdditionalStandardGames">Additional Standard Games</label>
                <div id="newDraftAdditionalStandardGames-hint" class="alert alert-info">
                  If you want, you can expand the total roster size to make room for this draft's picks. If you already have all the slots you want set up, you can leave this at 0.
                </div>
                <ValidationField v-slot="{ errors }" :model-value="newDraft.additionalStandardGames" name="Additional Standard Games" rules="required|min_value:0|integer">
                  <input
                    id="newDraftAdditionalStandardGames"
                    v-model.number="newDraft.additionalStandardGames"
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
                  :model-value="newDraft.additionalCounterPicks"
                  name="Additional Counter Picks"
                  :rules="`required|min_value:0|max_value:${additionalCounterPicksLimit(leagueYear.settings, newDraft.additionalStandardGames)}|integer`">
                  <input
                    id="newDraftAdditionalCounterPicks"
                    v-model.number="newDraft.additionalCounterPicks"
                    type="number"
                    min="0"
                    class="form-control"
                    aria-describedby="newDraftAdditionalCounterPicks-error" />
                  <span id="newDraftAdditionalCounterPicks-error" class="text-danger">{{ errors[0] }}</span>
                </ValidationField>
              </div>
              <div class="mb-3" role="group" aria-labelledby="newSpecialSlots-label">
                <span id="newSpecialSlots-label" class="form-label d-inline-block fw-bold">New Special Slots (optional)</span>
                <specialGameSlotSelector v-model="newDraft.newSpecialGameSlots"></specialGameSlotSelector>
                <b-alert :model-value="true" variant="warning" v-if="specialSlotsExceedStandardGames" class="mt-2">
                  You are adding {{ newSpecialSlotCount }} special slot{{ newSpecialSlotCount !== 1 ? 's' : '' }} but only {{ newDraft.additionalStandardGames }} additional standard game{{
                    newDraft.additionalStandardGames !== 1 ? 's' : ''
                  }}. You must add at least as many 'Additional Standard Games' as new special slots, otherwise the new special slots would convert existing standard slots into special slots.
                </b-alert>
              </div>
              <div v-for="problem in newDraftProblems" :key="problem" class="alert alert-warning">{{ problem }}</div>
              <div class="text-end">
                <b-button variant="success" :disabled="!meta.valid || newDraftProblems.length > 0 || specialSlotsExceedStandardGames || create.isBusy" @click="submitNewDraft(meta.valid, resetForm)">
                  Add Draft
                </b-button>
              </div>
            </b-card>
          </form>
        </ValidationForm>
      </section>
      <div v-else class="alert alert-info topic-break">You cannot add a draft while one is in progress.</div>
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
  type EditLeagueDraftRequest,
  type LeagueDraftViewModel,
  type LeagueYearViewModel,
  type SpecialGameSlotViewModel
} from '@/api/clients';
import { additionalCounterPicksLimit, counterPicksToDraftLimit, emptyDraftProblem, untaggedSpecialSlotProblem } from '@/utilities/leagueSettingsValidation';
import LoadingSpinner from '@/components/generic/loadingSpinner.vue';
import SpecialGameSlotSelector from '@/components/leagueSettings/specialGameSlotSelector.vue';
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

interface EditDraftForm {
  name: string;
  scheduledDate: string | null;
  gamesToDraft: number;
  counterPicksToDraft: number;
  counterPicksMustBeFromThisDraft: boolean;
}

interface NewDraftForm extends EditDraftForm {
  additionalStandardGames: number;
  additionalCounterPicks: number;
  newSpecialGameSlots: SpecialGameSlotViewModel[];
}

interface ManageDraftsData {
  leagueYear: LeagueYearViewModel | null;
  editingDraftId: string | null;
  editForm: EditDraftForm;
  deletingDraftId: string | null;
  newDraft: NewDraftForm;
  successMessage: string | null;
}

export default defineComponent({
  setup() {
    return { load: useRequest(), edit: useRequest(), remove: useRequest(), create: useRequest() };
  },
  components: {
    SpecialGameSlotSelector,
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
      editForm: {
        name: '',
        scheduledDate: null,
        gamesToDraft: 1,
        counterPicksToDraft: 0,
        counterPicksMustBeFromThisDraft: true
      },
      deletingDraftId: null,
      newDraft: {
        name: '',
        scheduledDate: null,
        gamesToDraft: 1,
        counterPicksToDraft: 0,
        counterPicksMustBeFromThisDraft: true,
        additionalStandardGames: 0,
        additionalCounterPicks: 0,
        newSpecialGameSlots: []
      },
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
    newSpecialSlotCount(): number {
      return this.newDraft.newSpecialGameSlots?.length ?? 0;
    },
    specialSlotsExceedStandardGames(): boolean {
      return this.newSpecialSlotCount > this.newDraft.additionalStandardGames;
    },
    editDraftProblem(): string | null {
      return emptyDraftProblem(this.editForm);
    },
    newDraftProblems(): string[] {
      return [emptyDraftProblem(this.newDraft), untaggedSpecialSlotProblem(this.newDraft.newSpecialGameSlots)].filter((problem): problem is string => problem !== null);
    }
  },
  async created() {
    await this.fetchLeagueYear();
  },
  methods: {
    additionalCounterPicksLimit,
    counterPicksToDraftLimit,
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
        scheduledDate: draft.scheduledDate ?? null,
        gamesToDraft: draft.gamesToDraft,
        counterPicksToDraft: draft.counterPicksToDraft,
        counterPicksMustBeFromThisDraft: draft.counterPicksMustBeFromThisDraft ?? true
      };
      this.deletingDraftId = null;
      this.edit.reset();
    },
    cancelEdit(): void {
      this.editingDraftId = null;
      this.edit.reset();
    },
    async submitEdit(draft: LeagueDraftViewModel, formValid: boolean): Promise<void> {
      if (!formValid || this.editDraftProblem) {
        return;
      }

      const request: EditLeagueDraftRequest = {
        draftID: draft.draftID,
        leagueID: this.leagueid,
        year: this.year,
        name: this.editForm.name.trim(),
        scheduledDate: this.editForm.scheduledDate || undefined,
        gamesToDraft: this.editForm.gamesToDraft,
        counterPicksToDraft: this.editForm.counterPicksToDraft,
        counterPicksMustBeFromThisDraft: this.editForm.counterPicksMustBeFromThisDraft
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
      this.newDraft = {
        name: '',
        scheduledDate: null,
        gamesToDraft: 1,
        counterPicksToDraft: 0,
        counterPicksMustBeFromThisDraft: true,
        additionalStandardGames: 0,
        additionalCounterPicks: 0,
        newSpecialGameSlots: []
      };
    },
    async submitNewDraft(formValid: boolean, resetForm: () => void): Promise<void> {
      if (!formValid || this.newDraftProblems.length > 0 || this.specialSlotsExceedStandardGames) {
        return;
      }

      this.successMessage = null;
      const draftName = this.newDraft.name.trim();
      const request: CreateLeagueDraftRequest = {
        leagueID: this.leagueid,
        year: this.year,
        name: draftName,
        scheduledDate: this.newDraft.scheduledDate || undefined,
        gamesToDraft: this.newDraft.gamesToDraft,
        counterPicksToDraft: this.newDraft.counterPicksToDraft,
        additionalStandardGames: this.newDraft.additionalStandardGames,
        additionalCounterPicks: this.newDraft.additionalCounterPicks,
        newSpecialGameSlots: this.newDraft.newSpecialGameSlots,
        counterPicksMustBeFromThisDraft: this.newDraft.counterPicksMustBeFromThisDraft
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
