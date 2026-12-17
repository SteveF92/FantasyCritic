<template>
  <div>
    <b-alert v-if="totalGamesToDraft > standardGames" variant="warning" :model-value="true">
      Total games to draft across all drafts ({{ totalGamesToDraft }}) exceeds the total number of games ({{ standardGames }}). Please adjust the numbers below.
    </b-alert>

    <div
      v-for="(draft, index) in modelValue"
      :key="index"
      class="draft-section"
      :role="modelValue.length > 1 ? 'group' : undefined"
      :aria-label="modelValue.length > 1 ? `Draft ${index + 1}` : undefined">
      <div v-if="modelValue.length > 1" class="mb-3">
        <label :for="`draftName-${index}`" class="form-label">Draft Name</label>
        <input :id="`draftName-${index}`" type="text" :value="draft.name" @input="updateDraftName(index, $event)" @change="restoreBlankDraftName(index)" class="form-control" />
      </div>

      <div class="mb-3">
        <label :for="`scheduledDate-${index}`" class="form-label">
          Scheduled Date
          <span v-show="isScheduledDateOptional(index)">(Optional)</span>
        </label>
        <input :id="`scheduledDate-${index}`" type="date" :value="draft.scheduledDate" @input="updateDraftScheduledDate(index, $event)" class="form-control" />
      </div>

      <div v-if="gameMode !== 'One Shot'" class="mb-3">
        <label :for="`gamesToDraft-${index}`" class="form-label">Games to Draft</label>
        <ValidationField v-slot="{ errors }" :model-value="numberOrEmpty(draft.gamesToDraft)" :name="`gamesToDraft-${index}`" label="Games to Draft" rules="required|min_value:1|max_value:50|integer">
          <input
            :id="`gamesToDraft-${index}`"
            type="number"
            :value="numberOrEmpty(draft.gamesToDraft)"
            @input="updateDraftGamesToDraft(index, $event)"
            class="form-control"
            :aria-describedby="`gamesToDraft-${index}-error`" />
          <span :id="`gamesToDraft-${index}-error`" class="text-danger">{{ errors[0] }}</span>
        </ValidationField>
      </div>

      <div v-if="gameMode !== 'One Shot'" class="mb-3">
        <label :for="`counterPicksToDraft-${index}`" class="form-label">Counter Picks to Draft</label>
        <ValidationField
          v-slot="{ errors }"
          :model-value="numberOrEmpty(draft.counterPicksToDraft)"
          :name="`counterPicksToDraft-${index}`"
          label="Counter Picks to Draft"
          :rules="`required|min_value:0|max_value:${counterPicksToDraftLimit(draft)}|integer`">
          <input
            :id="`counterPicksToDraft-${index}`"
            type="number"
            :value="numberOrEmpty(draft.counterPicksToDraft)"
            @input="updateDraftCounterPicksToDraft(index, $event)"
            class="form-control"
            :aria-describedby="`counterPicksToDraft-${index}-error`" />
          <span :id="`counterPicksToDraft-${index}-error`" class="text-danger">{{ errors[0] }}</span>
        </ValidationField>
      </div>

      <div class="mb-3">
        <label :for="`standardGameDraftOrderMode-${index}`" class="form-label">Draft Style for Standard Games</label>
        <b-form-select
          :id="`standardGameDraftOrderMode-${index}`"
          :model-value="draft.standardGameDraftOrderMode"
          :options="draftOrderModeOptions"
          @update:model-value="(mode) => updateDraft(index, { standardGameDraftOrderMode: String(mode) })"></b-form-select>
      </div>

      <div v-if="draft.counterPicksToDraft > 0" class="mb-3">
        <label :for="`counterPickDraftOrderMode-${index}`" class="form-label">Draft Style for Counter Picks</label>
        <b-form-select
          :id="`counterPickDraftOrderMode-${index}`"
          :model-value="draft.counterPickDraftOrderMode"
          :options="draftOrderModeOptions"
          :aria-describedby="linearIsRecommended(draft) ? `counterPickDraftOrderMode-${index}-hint` : undefined"
          @update:model-value="(mode) => updateDraft(index, { counterPickDraftOrderMode: String(mode) })"></b-form-select>
        <p v-if="linearIsRecommended(draft)" :id="`counterPickDraftOrderMode-${index}-hint`">
          When drafting an even number of counter picks, we recommend the "linear" draft style for your counter picks specifically. With snake, the person who drafted standard games last also ends up
          with the final counter pick, which is often very punishing.
        </p>
      </div>

      <div v-if="gameMode === 'Multi Draft' && draft.counterPicksToDraft > 0" class="mb-3">
        <b-form-checkbox :model-value="draft.counterPicksMustBeFromThisDraft" @update:model-value="(checked) => updateDraftCounterPicksMustBeFromThisDraft(index, checked === true)">
          <span class="checkbox-label">Require counter picks to be made on games taken during this draft.</span>
          <p>
            If checked, all of the counter picks included in this draft must be of the standard games taken in this draft. If you don't enable this, players will be able to counter pick a game that
            was drafted in a previous draft. It's recommended that you keep this enabled.
          </p>
        </b-form-checkbox>
      </div>

      <div v-if="canRemoveDraft(index)">
        <b-button size="sm" variant="outline-danger" @click="removeDraft(index)">Remove Draft {{ index + 1 }}</b-button>
      </div>
    </div>

    <div v-if="showAddButton">
      <b-button variant="outline-secondary" @click="addDraft">+ Add Another Draft</b-button>
    </div>
  </div>
</template>

<script lang="ts">
import { defineComponent, type PropType } from 'vue';

import type { DraftSettingsRequest } from '@/api/clients';
import { getDefaultDraft, getDefaultDraftName, type GameMode } from '@/utilities/leagueCreationPresets';
import { counterPicksToDraftLimit } from '@/utilities/leagueSettingsValidation';

export default defineComponent({
  name: 'DraftCreationSettings',
  props: {
    modelValue: { type: Array as PropType<DraftSettingsRequest[]>, required: true },
    standardGames: { type: Number, default: 0 },
    gameMode: { type: String as PropType<GameMode>, default: 'Standard' },
    editMode: { type: Boolean, default: false },
    bidsOnlyBeforeNextScheduledDraft: { type: Boolean, default: false }
  },
  emits: {
    'update:modelValue': (_value: DraftSettingsRequest[]) => true
  },
  setup() {
    const draftOrderModeOptions: { value: string; text: string }[] = [
      { value: 'Snake', text: 'Snake' },
      { value: 'Linear', text: 'Linear' }
    ];
    return { draftOrderModeOptions };
  },
  computed: {
    computedModelValue: {
      get(): DraftSettingsRequest[] {
        return this.modelValue;
      },
      set(newValue: DraftSettingsRequest[]): void {
        this.$emit('update:modelValue', newValue);
      }
    },
    totalGamesToDraft(): number {
      return this.modelValue.reduce((sum, d) => sum + (d.gamesToDraft || 0), 0);
    },
    showAddButton(): boolean {
      return this.gameMode === 'Multi Draft' && !this.editMode;
    }
  },
  methods: {
    counterPicksToDraftLimit,
    linearIsRecommended(draft: DraftSettingsRequest): boolean {
      return draft.counterPicksToDraft > 0 && draft.counterPicksToDraft % 2 === 0 && draft.counterPickDraftOrderMode !== 'Linear';
    },
    updateDraft(indexToUpdate: number, changes: Partial<DraftSettingsRequest>): void {
      this.computedModelValue = this.computedModelValue.map((draft, index) => (index === indexToUpdate ? { ...draft, ...changes } : draft));
    },
    updateDraftName(indexToUpdate: number, event: Event): void {
      const name = (event.target as HTMLInputElement).value;
      this.computedModelValue = this.computedModelValue.map((draft, index) => (index === indexToUpdate ? { ...draft, name } : draft));
    },
    restoreBlankDraftName(indexToUpdate: number): void {
      this.computedModelValue = this.computedModelValue.map((draft, index) => (index === indexToUpdate && !draft.name?.trim() ? { ...draft, name: getDefaultDraftName(index) } : draft));
    },
    updateDraftScheduledDate(indexToUpdate: number, event: Event): void {
      const scheduledDate = (event.target as HTMLInputElement).value || undefined;
      this.computedModelValue = this.computedModelValue.map((draft, index) => (index === indexToUpdate ? { ...draft, scheduledDate } : draft));
    },
    updateDraftGamesToDraft(indexToUpdate: number, event: Event): void {
      const gamesToDraft = (event.target as HTMLInputElement).valueAsNumber;
      this.computedModelValue = this.computedModelValue.map((draft, index) => (index === indexToUpdate ? { ...draft, gamesToDraft } : draft));
    },
    updateDraftCounterPicksToDraft(indexToUpdate: number, event: Event): void {
      const counterPicksToDraft = (event.target as HTMLInputElement).valueAsNumber;
      this.computedModelValue = this.computedModelValue.map((draft, index) => (index === indexToUpdate ? { ...draft, counterPicksToDraft } : draft));
    },
    updateDraftCounterPicksMustBeFromThisDraft(indexToUpdate: number, counterPicksMustBeFromThisDraft: boolean): void {
      this.computedModelValue = this.computedModelValue.map((draft, index) => (index === indexToUpdate ? { ...draft, counterPicksMustBeFromThisDraft } : draft));
    },
    numberOrEmpty(value: number): number | undefined {
      return Number.isNaN(value) ? undefined : value;
    },
    isScheduledDateOptional(index: number): boolean {
      if (this.gameMode !== 'Multi Draft' || !this.bidsOnlyBeforeNextScheduledDraft) {
        return true;
      }
      return index === 0;
    },
    canRemoveDraft(index: number): boolean {
      // Only drafts beyond the first can be removed, and only if at least 2 remain (minimum for multi-draft)
      return !this.editMode && index > 0 && this.computedModelValue.length > 2;
    },
    addDraft(): void {
      const newDraft = getDefaultDraft(this.computedModelValue.length, this.standardGames, this.totalGamesToDraft);
      this.computedModelValue = [...this.computedModelValue, newDraft];
    },
    removeDraft(indexToRemove: number): void {
      this.computedModelValue = this.computedModelValue.filter((_, index) => index !== indexToRemove);
    }
  }
});
</script>

<style scoped>
.draft-section + .draft-section {
  margin-top: 0.5rem;
  padding-top: 1.5rem;
  border-top: 3px solid rgba(255, 255, 255, 0.35);
}
</style>
