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
      <b-alert v-if="draftGaps" id="unfilledSlotsReminder" :model-value="true" variant="warning">
        <p>
          Your league does not allow bids, which means that drafts are the only way for players to obtain games. The drafts you have created so far do not add up to enough games for your players to
          fill their rosters. Here are the specific numbers:
        </p>

        <table class="table table-bordered table-striped card-table">
          <thead>
            <tr class="bg-primary">
              <th scope="col">Type</th>
              <th scope="col">Roster Slots</th>
              <th scope="col"># drafted so far</th>
              <th scope="col"># to be drafted</th>
              <th scope="col">Gap</th>
              <th v-if="dropsAffectUnfilledNumbers" scope="col">Gap (accounting for drops)</th>
            </tr>
          </thead>
          <tbody>
            <tr v-for="row in draftGapRows" :key="row.type">
              <td class="card-table-title">{{ row.type }}</td>
              <td data-label="Roster Slots">{{ row.rosterSlots }}</td>
              <td data-label="# drafted so far">{{ row.drafted }}</td>
              <td data-label="# to be drafted" :class="{ 'skips-players': row.publishersToSkip.length > 0 }">
                <span>
                  {{ row.toBeDrafted }}
                  <b-popover v-if="row.publishersToSkip.length > 0" placement="top" teleport-to="body">
                    <template #target>
                      <button type="button" class="link-button">
                        <font-awesome-icon icon="info-circle" />
                        <span class="visually-hidden"><skippedPicksMessage :counter-pick="row.counterPick" :publisher-names="row.publishersToSkip" /></span>
                      </button>
                    </template>
                    <skippedPicksMessage :counter-pick="row.counterPick" :publisher-names="row.publishersToSkip" />
                  </b-popover>
                </span>
              </td>
              <td data-label="Gap">
                {{ row.gap }}
              </td>
              <td v-if="dropsAffectUnfilledNumbers" data-label="Gap (accounting for drops)">{{ row.gapWithDrops }}</td>
            </tr>
          </tbody>
        </table>

        <p v-if="hasDraftsNotStarted">
          With these numbers in mind, it is recommended that before the end of the year, you either create more drafts or increase the number of games to be drafted in the drafts you haven't started
          yet. Specifically, your players need to be able to fill:
        </p>
        <p v-else>With these numbers in mind, it is recommended that before the end of the year, you create enough drafts for your players to fill:</p>
        <ul>
          <li v-for="row in draftGapRows.filter((gapRow) => gapRow.gapWithDrops > 0)" :key="row.type">
            <strong>{{ row.gapWithDrops }}</strong> more {{ row.gapWithDrops === 1 ? row.singular : row.type }}
          </li>
        </ul>
      </b-alert>

      <div v-for="(draft, index) in leagueYear.drafts" :key="draft.draftID" class="mb-3">
        <div class="text-well">
          <div class="draft-card-header">
            <h2>Draft {{ draft.draftNumber }}: {{ draft.name }}</h2>
            <b-badge :variant="statusVariant(draft)">{{ statusLabel(draft) }}</b-badge>
          </div>

          <draftStartWarning
            v-if="draftStartProblems[index]"
            class="mt-2"
            :problem="draftStartProblems[index]"
            :draft-name="leagueYear.drafts.length > 1 ? draftsWithEdit[index].name : undefined"></draftStartWarning>
          <div v-if="editingDraftId !== draft.draftID" class="mt-2">
            <div v-if="skippedByDraft[index].length > 0" :id="`skippedPlayers-${draft.draftNumber}`" class="alert alert-info">
              <p v-for="skipped in skippedByDraft[index]" :key="String(skipped.counterPick)">
                <skippedPicksMessage :counter-pick="skipped.counterPick" :publisher-names="skipped.publisherNames" in-this-draft />
              </p>
            </div>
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
                :disabled="hasTiedSlots(draft)"
                :aria-describedby="hasTiedSlots(draft) ? `draftHasSlots-${draft.draftNumber}` : undefined"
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
            <p v-if="!yearFinished && hasTiedSlots(draft)" :id="`draftHasSlots-${draft.draftNumber}`" class="mt-2 mb-0">
              This draft has slots tied to it, so it cannot be removed. On the
              <router-link :to="{ name: 'editLeague', params: { leagueid: leagueid, year: year } }">Change League Options</router-link> page, either delete the linked slots, or untie them from this
              draft, and then you'll be able to delete this draft.
            </p>
          </div>

          <ValidationForm v-else v-slot="{ meta }" as="">
            <form class="mt-2" @submit.prevent="submitEdit(draft, meta.valid)">
              <b-alert v-if="edit.errorInfo" variant="danger" :model-value="true">{{ edit.errorInfo }}</b-alert>
              <b-alert v-if="editTooManyGames" variant="warning" :model-value="true">
                Total games to draft across all drafts ({{ totalGamesToDraft(draftsWithEdit) }}) exceeds the total number of games ({{ currentSlotCounts.standardGames }}). Please adjust the numbers
                below. If you need to add more slots, you can do so on the
                <router-link :to="{ name: 'editLeague', params: { leagueid: leagueid, year: year } }">Change League Options</router-link> page.
              </b-alert>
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
        <b-button v-if="!showNewDraftForm" variant="primary" @click="startCreateNewDraft()">
          <font-awesome-icon icon="plus-circle" />
          Add Another Draft</b-button
        >
        <template v-else>
          <h2>Add Another Draft</h2>
          <b-alert v-if="create.errorInfo" variant="danger" :model-value="true">{{ create.errorInfo }}</b-alert>
          <ValidationForm v-slot="{ meta, resetForm }" as="">
            <form @submit.prevent>
              <div class="text-well">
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

                <b-alert :variant="newTooManyGames ? 'warning' : 'info'" :model-value="true">
                  <p v-if="newTooManyGames">
                    Total games to draft across all drafts ({{ totalGamesToDraft(draftsWithNew) }}) exceeds the total number of games ({{ currentSlotCounts.standardGames }}).
                  </p>
                  <p>
                    If you want to add additional slots to be used in this draft, you will need to add them by going to the
                    <router-link :to="{ name: 'editLeague', params: { leagueid: leagueid, year: year } }">Change League Options</router-link> page.
                  </p>
                  <p>
                    It's a bit of a hassle, but the best order of operations is to <template v-if="newTooManyGames">ignore this warning and</template> create the new draft here with the number of
                    games/counter picks you want to draft, then go to the league options page and add more slots, and link them to the draft you just created if you so choose.
                  </p>
                </b-alert>

                <div v-for="problem in newDraftProblems" :key="problem" class="alert alert-warning">{{ problem }}</div>
                <div class="button-row justify-content-end">
                  <b-button variant="secondary" :disabled="create.isBusy" @click="cancelNewDraft()">Cancel</b-button>
                  <b-button variant="success" :disabled="!meta.valid || newDraftProblems.length > 0 || create.isBusy" @click="submitNewDraft(meta.valid, resetForm)"> Add Draft </b-button>
                </div>
              </div>
            </form>
          </ValidationForm>
        </template>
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
import { gapsLeftByDrafts, mostOpenStandardSlots, picksSkippedByDraft, type DraftGap, type DraftGaps, type SkippedPicks } from '@/utilities/draftSlots';
import { getDraftStartProblems, getFilledSlots, type DraftStartProblem } from '@/utilities/draftStart';
import { usesDefaultDraftOrderModes } from '@/utilities/leagueCreationPresets';
import { bidsStopAtNextDraft, draftDatesProblem, emptyDraftProblem, tooManyGamesToDraft, totalGamesToDraft } from '@/utilities/leagueSettingsValidation';
import { slotRequestFromViewModel } from '@/utilities/leagueSlots';
import { confirmLeavingOneShot } from '@/utilities/leavingOneShot';
import LoadingSpinner from '@/components/generic/loadingSpinner.vue';
import DraftFields from '@/components/leagueSettings/draftFields.vue';
import DraftStartWarning from '@/components/leagueSettings/draftStartWarning.vue';
import SkippedPicksMessage from '@/components/leagueSettings/skippedPicksMessage.vue';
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

interface DraftGapRow extends DraftGap {
  type: string;
  singular: string;
  counterPick: boolean;
}

interface ManageDraftsData {
  leagueYear: LeagueYearViewModel | null;
  editingDraftId: string | null;
  editForm: DraftForm;
  editStylesUnlocked: boolean;
  deletingDraftId: string | null;
  showNewDraftForm: boolean;
  newDraft: DraftForm;
  newStylesUnlocked: boolean;
  successMessage: string | null;
}

export default defineComponent({
  setup() {
    return { confirm: useConfirm(), load: useRequest(), edit: useRequest(), remove: useRequest(), create: useRequest() };
  },
  components: {
    DraftFields,
    DraftStartWarning,
    LoadingSpinner,
    SkippedPicksMessage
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
      showNewDraftForm: false,
      newDraft: emptyDraftForm(),
      newStylesUnlocked: false,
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
    draftGaps(): DraftGaps | null {
      return this.leagueYear && gapsLeftByDrafts(this.leagueYear);
    },
    draftGapRows(): DraftGapRow[] {
      if (!this.draftGaps) {
        return [];
      }
      return [
        { type: 'Standard Games', singular: 'Standard Game', counterPick: false, ...this.draftGaps.standardGames },
        { type: 'Counter Picks', singular: 'Counter Pick', counterPick: true, ...this.draftGaps.counterPicks }
      ];
    },
    skippedByDraft(): SkippedPicks[][] {
      return this.leagueYear ? picksSkippedByDraft(this.leagueYear) : [];
    },
    dropsAffectUnfilledNumbers(): boolean {
      return this.draftGapRows.some((row) => row.gapWithDrops !== row.gap);
    },
    hasDraftsNotStarted(): boolean {
      return this.leagueYear?.drafts.some((draft) => !draft.playStarted) ?? false;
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
    draftsWithEdit(): (LeagueDraftViewModel | DraftForm)[] {
      return this.leagueYear?.drafts.map((draft) => (draft.draftID === this.editingDraftId ? this.editForm : draft)) ?? [];
    },
    draftStartProblems(): (DraftStartProblem | null)[] {
      if (!this.leagueYear || this.yearFinished) {
        return [];
      }
      const { drafts, settings } = this.leagueYear;
      const slots = {
        standardGameSlots: settings.slots.standardGameSlots.map((slot) => slotRequestFromViewModel(slot, drafts)),
        counterPickSlots: settings.slots.counterPickSlots.map((slot) => slotRequestFromViewModel(slot, drafts))
      };
      const draftsAsEdited = drafts.map((draft, index) => ({ ...draft, ...this.draftsWithEdit[index] }));
      return getDraftStartProblems(slots, draftsAsEdited, getFilledSlots(this.leagueYear));
    },
    editTooManyGames(): boolean {
      return !!this.editingDraft && !this.editingDraft.playStarted && tooManyGamesToDraft(this.draftsWithEdit, this.currentSlotCounts.standardGames, this.openSlots);
    },
    draftsWithNew(): (LeagueDraftViewModel | DraftForm)[] {
      return [...(this.leagueYear?.drafts ?? []), this.newDraft];
    },
    newTooManyGames(): boolean {
      // Not on an untouched form, whose one game would already be too many for a roster that's all drafted.
      return !!this.newDraft.name.trim() && tooManyGamesToDraft(this.draftsWithNew, this.currentSlotCounts.standardGames, this.openSlots);
    }
  },
  async created() {
    await this.fetchLeagueYear();
  },
  methods: {
    totalGamesToDraft,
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
    // Until its slots are untied, deleting the draft would open them up without a word.
    hasTiedSlots(draft: LeagueDraftViewModel): boolean {
      const slots = this.leagueYear?.settings.slots;
      const isTied = [...(slots?.standardGameSlots ?? []), ...(slots?.counterPickSlots ?? [])].some((slot) => slot.opensStartingWithDraftID === draft.draftID);
      return isTied && draft.playStatus === 'NotStartedDraft';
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
      this.showNewDraftForm = false;
      this.newDraft = emptyDraftForm();
      this.newStylesUnlocked = false;
    },
    startCreateNewDraft(): void {
      this.showNewDraftForm = true;
    },
    cancelNewDraft(): void {
      this.resetNewDraftForm();
      this.create.reset();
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
        name: draftName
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

.alert > p:last-child {
  margin-bottom: 0;
}

.draft-card-header h2 {
  margin: 0;
  font-size: 25px;
}

.card-table > tbody > tr > .skips-players {
  background-color: var(--bs-info);
  color: black;
  box-shadow: none;
}

.skips-players .link-button {
  color: inherit;
}
</style>
