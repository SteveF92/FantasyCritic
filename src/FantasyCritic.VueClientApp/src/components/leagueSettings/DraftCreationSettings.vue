<template>
  <div>
    <b-alert v-if="tooManyGames" variant="warning" :model-value="true">
      Total games to draft across all drafts ({{ totalGamesToDraft(modelValue) }}) exceeds the total number of games ({{ standardGames }}). Please adjust the numbers below.
    </b-alert>

    <explainerBox v-if="listsSlots" ref="slotsExplainer" class="slots-explainer" tabindex="-1">
      <p>Your league uses slots with special requirements, so you need to divide those up between the drafts.</p>
      <p v-if="usesLastYearsRules">
        We've started off with what your league used last year, but you can use the buttons on each slot to rearrange what is drafted when.
        <template v-if="!slotsAreRecommended">You can also use the button below to use the recommended settings.</template>
      </p>
      <p v-else>We've started off with the basic recommendations, but you can use the buttons on each slot to rearrange what is drafted when.</p>
      <b-button v-if="!slotsAreRecommended" variant="secondary" @click="resetSlots">Reset Draft Slots to Recommended</b-button>
    </explainerBox>

    <div
      v-for="(draft, index) in modelValue"
      :key="index"
      class="draft-section"
      :role="modelValue.length > 1 ? 'group' : undefined"
      :aria-label="modelValue.length > 1 ? `Draft ${index + 1}` : undefined">
      <b-alert v-if="listsSlots && getEmptyDraftProblem(index)" variant="warning" class="draft-problem" :model-value="true">{{ getEmptyDraftProblem(index) }}</b-alert>
      <b-alert v-else-if="listsSlots && hasTooManyCounterPicks(draft)" variant="warning" class="draft-problem" :model-value="true">
        Draft '{{ draftNames[index] }}': can't have more drafted counter picks than drafted games if they must come from this draft.
      </b-alert>
      <draftStartWarning v-if="startProblems[index]" :problem="startProblems[index]" :draft-name="modelValue.length > 1 ? draftNames[index] : undefined"></draftStartWarning>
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
        :date-held="dateHeld"
        :fixed-counts="gameMode === 'One Shot'"
        :counts-from-slots="listsSlots"
        :explain-styles="index === 0"
        :can-follow-first-draft="index > 0"
        @update:model-value="(changed) => updateDraft(index, changed)"
        @update:styles-unlocked="(unlocked) => setStylesUnlocked(index, unlocked)">
        <template v-if="getSlots(index + 1).length > 0" #slots>
          <draftSlotList :slots="getSlots(index + 1)" :draft-number="index + 1" :draft-names="draftNames" :offers-pickup="offersPickup" @send="sendSlot"></draftSlotList>
        </template>
      </draftFields>

      <div v-if="canRemoveDraft(index)">
        <b-button size="sm" variant="outline-danger" @click="removeDraft(index)">Remove Draft {{ index + 1 }}</b-button>
      </div>
    </div>

    <div v-if="offersPickup && getSlots(pickupDraftNumber).length > 0" class="draft-section pickup-section" role="group" aria-label="Pickup Games">
      <h3>Pickup Games</h3>
      <draftSlotList :slots="getSlots(pickupDraftNumber)" :draft-number="pickupDraftNumber" :draft-names="draftNames" offers-pickup @send="sendSlot"></draftSlotList>
    </div>

    <div v-if="showAddButton">
      <b-button variant="outline-secondary" @click="addDraft">+ Add Another Draft</b-button>
    </div>
  </div>
</template>

<script lang="ts">
import { defineComponent, type ComponentPublicInstance, type PropType } from 'vue';

import type { DraftSettingsRequest, LeagueSlotListsRequest } from '@/api/clients';
import type { DraftStartProblem } from '@/utilities/draftStart';
import { getDefaultDraft, getDefaultDraftName, usesDefaultDraftOrderModes, withStylesOfFirstDraft, type GameMode } from '@/utilities/leagueCreationPresets';
import { emptyDraftProblem, hasTooManyCounterPicks, tooManyGamesToDraft, totalGamesToDraft } from '@/utilities/leagueSettingsValidation';
import { getDefaultSlotNames } from '@/utilities/leagueSlots';
import { slotsDecideNumbers } from '@/utilities/slotAssignments';
import { getDraftNumber, pickupDraftNumber } from '@/utilities/slotDrafts';
import { compareSpecialness } from '@/utilities/slotOrder';
import { isDividedAsRecommended } from '@/utilities/slotPresets';
import ExplainerBox from '@/components/generic/explainerBox.vue';
import DraftFields from '@/components/leagueSettings/draftFields.vue';
import DraftSlotList, { type DraftSlot } from '@/components/leagueSettings/draftSlotList.vue';
import DraftStartWarning from '@/components/leagueSettings/draftStartWarning.vue';

interface DraftCreationSettingsData {
  // One per draft. While they are locked, the first draft's styles follow its number of counter picks, and a later draft's
  // follow the first draft's.
  unlockedDraftStyles: boolean[];
  lastSentSlot: Pick<DraftSlot, 'listName' | 'index'> | undefined;
}

function hasOwnDraftStyles(draft: DraftSettingsRequest, index: number, [firstDraft]: DraftSettingsRequest[]): boolean {
  return index === 0 ? !usesDefaultDraftOrderModes(draft) : withStylesOfFirstDraft(draft, firstDraft) !== draft;
}

export default defineComponent({
  name: 'DraftCreationSettings',
  components: {
    DraftFields,
    DraftSlotList,
    DraftStartWarning,
    ExplainerBox
  },
  setup() {
    return { pickupDraftNumber };
  },
  props: {
    modelValue: { type: Array as PropType<DraftSettingsRequest[]>, required: true },
    standardGames: { type: Number, default: 0 },
    gameMode: { type: String as PropType<GameMode>, default: 'Standard' },
    editMode: { type: Boolean, default: false },
    // For an existing league's only draft, once it has started.
    dateHeld: { type: String, default: undefined },
    bidsOnlyBeforeNextScheduledDraft: { type: Boolean, default: false },
    // For a league with several drafts, to choose which of its slots go with each. Slots that are all alike are only counted.
    slots: { type: Object as PropType<LeagueSlotListsRequest>, default: undefined },
    // Without bids, only the drafts fill slots.
    offersPickup: { type: Boolean },
    // For a new year that started from last year's rules, whose drafts had their own numbers of games.
    usesLastYearsRules: { type: Boolean },
    // What would stop each draft from starting on its date.
    startProblems: { type: Array as PropType<(DraftStartProblem | null)[]>, default: () => [] }
  },
  emits: {
    'update:modelValue': (_value: DraftSettingsRequest[]) => true,
    removeDraft: (_draftNumber: number) => true,
    resetSlots: () => true,
    sendSlot: (_listName: keyof LeagueSlotListsRequest, _index: number, _draftNumber: number) => true
  },
  data(): DraftCreationSettingsData {
    return {
      unlockedDraftStyles: this.modelValue.map(hasOwnDraftStyles),
      lastSentSlot: undefined
    };
  },
  computed: {
    computedModelValue: {
      get(): DraftSettingsRequest[] {
        return this.modelValue;
      },
      set(newValue: DraftSettingsRequest[]): void {
        this.$emit('update:modelValue', this.followFirstDraft(newValue));
      }
    },
    draftNames(): string[] {
      return this.modelValue.map((draft, index) => draft.name?.trim() || getDefaultDraftName(index));
    },
    // Whether the slots are given to the drafts one by one.
    listsSlots(): boolean {
      return !!this.slots && slotsDecideNumbers(this.slots);
    },
    slotsAreRecommended(): boolean {
      return !!this.slots && isDividedAsRecommended(this.slots, this.modelValue.length);
    },
    tooManyGames(): boolean {
      return tooManyGamesToDraft(this.modelValue, this.standardGames);
    },
    showAddButton(): boolean {
      return this.gameMode === 'Multi Draft' && !this.editMode;
    }
  },
  watch: {
    // A slot that goes with another draft can change the numbers of counter picks, and with them the styles.
    modelValue(drafts: DraftSettingsRequest[]): void {
      if (this.followFirstDraft(drafts).some((draft, index) => draft !== drafts[index])) {
        this.computedModelValue = drafts;
      }
    }
  },
  methods: {
    hasTooManyCounterPicks,
    totalGamesToDraft,
    followFirstDraft(drafts: DraftSettingsRequest[]): DraftSettingsRequest[] {
      return drafts.map((draft, index) => (index === 0 || this.unlockedDraftStyles[index] ? draft : withStylesOfFirstDraft(draft, drafts[0])));
    },
    setStylesUnlocked(index: number, unlocked: boolean): void {
      this.unlockedDraftStyles[index] = unlocked;
      if (!unlocked) {
        this.computedModelValue = this.modelValue;
      }
    },
    getEmptyDraftProblem(index: number): string | null {
      return emptyDraftProblem({ ...this.modelValue[index], name: this.draftNames[index] });
    },
    // Always from the least to the most special, whatever order the Roster step has them in.
    getSlots(draftNumber: number): DraftSlot[] {
      if (!this.slots || !this.listsSlots) {
        return [];
      }
      const lists = this.slots;
      return (['standardGameSlots', 'counterPickSlots'] as const).flatMap((listName) => {
        const slots = lists[listName];
        const defaultNames = getDefaultSlotNames(slots, listName === 'counterPickSlots');
        return slots
          .map((slot, index) => {
            const moved = this.lastSentSlot?.listName === listName && this.lastSentSlot.index === index;
            return { listName, index, slot, name: slot.slotName || defaultNames[index], moved };
          })
          .filter(({ slot }) => getDraftNumber(slot) === draftNumber)
          .toSorted((first, second) => compareSpecialness(first.slot, second.slot));
      });
    },
    sendSlot({ listName, index }: DraftSlot, draftNumber: number): void {
      this.lastSentSlot = { listName, index };
      this.$emit('sendSlot', listName, index, draftNumber);
    },
    async resetSlots(): Promise<void> {
      this.lastSentSlot = undefined;
      this.$emit('resetSlots');
      // The button goes away.
      await this.$nextTick();
      (this.$refs.slotsExplainer as ComponentPublicInstance | undefined)?.$el.focus({ preventScroll: true });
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
      const newDraft = getDefaultDraft(this.computedModelValue.length, this.standardGames, totalGamesToDraft(this.computedModelValue));
      this.unlockedDraftStyles.push(false);
      this.computedModelValue = [...this.computedModelValue, newDraft];
    },
    removeDraft(indexToRemove: number): void {
      this.unlockedDraftStyles = this.unlockedDraftStyles.filter((_, index) => index !== indexToRemove);
      // First, while the slots still go by the numbers that the drafts had.
      this.$emit('removeDraft', indexToRemove + 1);
      this.computedModelValue = this.computedModelValue.filter((_, index) => index !== indexToRemove);
    }
  }
});
</script>

<style scoped>
.slots-explainer:focus {
  outline: none;
}

.draft-section + .draft-section {
  margin-top: 0.5rem;
  padding-top: 1.5rem;
  border-top: 3px solid rgba(255, 255, 255, 0.35);
}
</style>
