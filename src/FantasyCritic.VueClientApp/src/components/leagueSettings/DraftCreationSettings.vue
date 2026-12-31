<template>
  <div>
    <b-alert v-if="tooManyGames" variant="warning" :model-value="true">
      Total games to draft across all drafts ({{ totalGamesToDraft(modelValue) }}) exceeds the total number of games ({{ standardGames }}). Please adjust the numbers below.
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

      <draftFields
        :model-value="draft"
        :styles-unlocked="unlockedDraftStyles[index]"
        :id-suffix="`${index}`"
        :first-draft="index === 0"
        :date-required="!isScheduledDateOptional(index)"
        :fixed-counts="gameMode === 'One Shot'"
        :explain-styles="index === 0"
        @update:model-value="(changed) => updateDraft(index, changed)"
        @update:styles-unlocked="(unlocked) => (unlockedDraftStyles[index] = unlocked)"></draftFields>

      <div v-if="canRemoveDraft(index)">
        <b-button size="sm" variant="outline-danger" :disabled="hasTiedSlots(index)" :aria-describedby="hasTiedSlots(index) ? `draftHasSlots-${index}` : undefined" @click="removeDraft(index)">
          Remove Draft {{ index + 1 }}
        </b-button>
        <p v-if="hasTiedSlots(index)" :id="`draftHasSlots-${index}`" class="mt-2 mb-0">
          This draft has slots tied to it, so it cannot be removed. On the Roster step, either delete the linked slots, or untie them from this draft, and then you'll be able to delete this draft.
        </p>
      </div>
    </div>

    <div v-if="showAddButton">
      <b-button variant="outline-secondary" @click="addDraft">+ Add Another Draft</b-button>
    </div>
  </div>
</template>

<script lang="ts">
import { defineComponent, toRaw, type PropType } from 'vue';

import type { DraftSettingsRequest } from '@/api/clients';
import { getDefaultDraft, getDefaultDraftName, usesDefaultDraftOrderModes, type GameMode } from '@/utilities/leagueCreationPresets';
import { tooManyGamesToDraft, totalGamesToDraft } from '@/utilities/leagueSettingsValidation';
import DraftFields from '@/components/leagueSettings/draftFields.vue';

interface DraftCreationSettingsData {
  // One per draft. While a draft's styles are locked, they follow its number of counter picks.
  unlockedDraftStyles: boolean[];
  lastSentDrafts: DraftSettingsRequest[];
}

function hasOwnDraftStyles(draft: DraftSettingsRequest): boolean {
  return !usesDefaultDraftOrderModes(draft);
}

export default defineComponent({
  name: 'DraftCreationSettings',
  components: {
    DraftFields
  },
  props: {
    modelValue: { type: Array as PropType<DraftSettingsRequest[]>, required: true },
    standardGames: { type: Number, default: 0 },
    gameMode: { type: String as PropType<GameMode>, default: 'Standard' },
    editMode: { type: Boolean, default: false },
    bidsOnlyBeforeNextScheduledDraft: { type: Boolean, default: false },
    // The drafts that slots are locked until, which have to be untied before their draft can go.
    tiedDraftNumbers: { type: Array as PropType<number[]>, default: () => [] }
  },
  emits: {
    'update:modelValue': (_value: DraftSettingsRequest[]) => true,
    removeDraft: (_draftNumber: number) => true
  },
  data(): DraftCreationSettingsData {
    return {
      unlockedDraftStyles: this.modelValue.map(hasOwnDraftStyles),
      lastSentDrafts: []
    };
  },
  computed: {
    computedModelValue: {
      get(): DraftSettingsRequest[] {
        return this.modelValue;
      },
      set(newValue: DraftSettingsRequest[]): void {
        this.lastSentDrafts = newValue;
        this.$emit('update:modelValue', newValue);
      }
    },
    tooManyGames(): boolean {
      return tooManyGamesToDraft(this.modelValue, this.standardGames);
    },
    showAddButton(): boolean {
      return this.gameMode === 'Multi Draft' && !this.editMode;
    }
  },
  watch: {
    // New drafts from the page, such as a changed preset's, start locked again.
    modelValue(drafts: DraftSettingsRequest[]): void {
      const sentFromHere = drafts.length === this.lastSentDrafts.length && drafts.every((draft, index) => toRaw(draft) === toRaw(this.lastSentDrafts[index]));
      if (!sentFromHere) {
        this.unlockedDraftStyles = drafts.map(hasOwnDraftStyles);
      }
    }
  },
  methods: {
    totalGamesToDraft,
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
    hasTiedSlots(index: number): boolean {
      return this.tiedDraftNumbers.includes(index + 1);
    },
    addDraft(): void {
      const newDraft = getDefaultDraft(this.computedModelValue.length, this.standardGames, totalGamesToDraft(this.computedModelValue));
      this.computedModelValue = [...this.computedModelValue, newDraft];
    },
    removeDraft(indexToRemove: number): void {
      this.unlockedDraftStyles = this.unlockedDraftStyles.filter((_, index) => index !== indexToRemove);
      this.computedModelValue = this.computedModelValue.filter((_, index) => index !== indexToRemove);
      this.$emit('removeDraft', indexToRemove + 1);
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
