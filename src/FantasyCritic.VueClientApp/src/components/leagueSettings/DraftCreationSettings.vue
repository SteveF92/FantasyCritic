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

      <div class="form-columns draft-fields">
        <div class="mb-3">
          <label :for="`scheduledDate-${index}`" class="form-label">
            Scheduled Date
            <span v-show="isScheduledDateOptional(index)">(Optional)</span>
          </label>
          <input :id="`scheduledDate-${index}`" type="date" :value="draft.scheduledDate" @input="updateDraftScheduledDate(index, $event)" class="form-control date-input" />
        </div>
        <div v-if="gameMode !== 'One Shot'" class="mb-3">
          <label :for="`gamesToDraft-${index}`" class="form-label">Games to Draft</label>
          <ValidationField
            v-slot="{ errors }"
            :model-value="numberOrEmpty(draft.gamesToDraft)"
            :name="`gamesToDraft-${index}`"
            label="Games to Draft"
            rules="required|min_value:1|max_value:50|integer">
            <input
              :id="`gamesToDraft-${index}`"
              type="number"
              :value="numberOrEmpty(draft.gamesToDraft)"
              @input="updateDraftGamesToDraft(index, $event)"
              class="form-control number-input"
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
              class="form-control number-input"
              :aria-describedby="`counterPicksToDraft-${index}-error`" />
            <span :id="`counterPicksToDraft-${index}-error`" class="text-danger">{{ errors[0] }}</span>
          </ValidationField>
        </div>
      </div>

      <div class="draft-styles mb-3">
        <explainerBox v-if="index === 0">
          <p>
            In "Snake" draft order, the draft picks start with the first publisher, go down the list until the last publisher, and then the order reverses for the second round. So the player on the
            end gets two picks in a row.
          </p>
          <p>In "Linear" draft order, each round of picks always starts back from the first publisher.</p>
          <p>
            In either setting, counter picks always start from the <em>last</em> publisher and work their way towards the first. In Snake, they wrap around just like for Standard Games, but the
            initial order is reversed.
          </p>
        </explainerBox>
        <div class="form-columns draft-style-columns">
          <optionCards
            :model-value="draft.standardGameDraftOrderMode"
            :options="standardGameOrderOptions"
            label="Draft Style for Standard Games"
            :readonly="!unlockedDraftStyles[index]"
            @update:model-value="(mode) => updateDraft(index, { standardGameDraftOrderMode: mode })"></optionCards>
          <optionCards
            v-if="draft.counterPicksToDraft > 0"
            :model-value="draft.counterPickDraftOrderMode"
            :options="counterPickOrderOptions"
            label="Draft Style for Counter Picks"
            :readonly="!unlockedDraftStyles[index]"
            @update:model-value="(mode) => updateDraft(index, { counterPickDraftOrderMode: mode })">
            <template v-if="linearIsRecommended(draft)" #default>
              <b-alert variant="info" class="mb-0" :model-value="true">
                When drafting an even number of counter picks, we recommend the "Linear" draft style for your counter picks specifically. With Snake, the person who drafted standard games last also
                ends up with the final counter pick, which is often very punishing.
              </b-alert>
            </template>
          </optionCards>
        </div>
        <b-button v-if="!unlockedDraftStyles[index]" size="sm" variant="warning" @click="unlockDraftStyles(index, $event)">
          <font-awesome-icon icon="pen" />
          Edit Draft Styles
        </b-button>
        <b-alert v-if="!usesDefaultDraftOrderModes(draft)" variant="warning" class="mb-0" :model-value="true">
          Your chosen draft order settings are not recommended. If you are sure you know what you are doing, you are free to choose them, but be aware you may have an unbalanced experience.
        </b-alert>
      </div>

      <!-- The first draft has no earlier draft's games to counter pick. -->
      <div v-if="gameMode === 'Multi Draft' && index > 0 && draft.counterPicksToDraft > 0" class="mb-3">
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
import { defineComponent, toRaw, type PropType } from 'vue';

import type { DraftSettingsRequest } from '@/api/clients';
import { getDefaultCounterPickDraftOrderMode, getDefaultDraft, getDefaultDraftName, usesDefaultDraftOrderModes, type GameMode } from '@/utilities/leagueCreationPresets';
import { counterPicksToDraftLimit } from '@/utilities/leagueSettingsValidation';
import ExplainerBox from '@/components/generic/explainerBox.vue';
import OptionCards, { type OptionCard } from '@/components/generic/optionCards.vue';
import { linearDraftIcon, snakeDraftIcon } from '@/customIcons';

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
    OptionCards,
    ExplainerBox
  },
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
    const standardGameOrderOptions: OptionCard<string>[] = [
      { value: 'Snake', title: 'Snake', icon: snakeDraftIcon },
      { value: 'Linear', title: 'Linear', icon: linearDraftIcon }
    ];
    // Counter picks start from the end of the draft order.
    const counterPickOrderOptions = standardGameOrderOptions.map((option) => ({ ...option, mirrorIcon: true }));
    return { standardGameOrderOptions, counterPickOrderOptions };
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
    totalGamesToDraft(): number {
      return this.modelValue.reduce((sum, d) => sum + (d.gamesToDraft || 0), 0);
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
    counterPicksToDraftLimit,
    usesDefaultDraftOrderModes,
    linearIsRecommended(draft: DraftSettingsRequest): boolean {
      return draft.counterPicksToDraft > 0 && getDefaultCounterPickDraftOrderMode(draft.counterPicksToDraft) === 'Linear';
    },
    async unlockDraftStyles(index: number, event: MouseEvent): Promise<void> {
      const draftStyles = (event.currentTarget as HTMLElement).closest('.draft-styles');
      this.unlockedDraftStyles[index] = true;
      await this.$nextTick();
      draftStyles?.querySelector<HTMLInputElement>('input:checked')?.focus();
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
      const draftStyleIsLocked = !this.unlockedDraftStyles[indexToUpdate];
      this.updateDraft(indexToUpdate, {
        counterPicksToDraft,
        ...(draftStyleIsLocked && { counterPickDraftOrderMode: getDefaultCounterPickDraftOrderMode(counterPicksToDraft) })
      });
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
      this.unlockedDraftStyles = this.unlockedDraftStyles.filter((_, index) => index !== indexToRemove);
      this.computedModelValue = this.computedModelValue.filter((_, index) => index !== indexToRemove);
    }
  }
});
</script>

<style scoped>
/* Both are wide enough for each label on one line. */
.draft-fields {
  --form-column-min: 14.5rem;
  column-gap: 2rem;
}

.draft-style-columns {
  --form-column-min: 16.5rem;
  column-gap: 2rem;
}

.date-input {
  max-width: 12rem;
}

.draft-section + .draft-section {
  margin-top: 0.5rem;
  padding-top: 1.5rem;
  border-top: 3px solid rgba(255, 255, 255, 0.35);
}
</style>
