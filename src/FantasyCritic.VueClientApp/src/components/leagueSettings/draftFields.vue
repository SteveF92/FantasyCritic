<template>
  <div>
    <p v-if="started" :id="startedHint" class="text-body-secondary">Cannot change after draft has started.</p>
    <div :class="{ 'beside-slots': $slots.slots }">
      <div class="form-columns draft-fields">
        <dl v-if="dateHeld" class="label-value-list">
          <div>
            <dt>Date Held:</dt>
            <dd>{{ dateHeld }}</dd>
          </div>
        </dl>
        <div v-else class="mb-3">
          <label :for="`scheduledDate-${idSuffix}`" class="form-label">
            Scheduled Date
            <span v-show="!dateRequired">(Optional)</span>
          </label>
          <input :id="`scheduledDate-${idSuffix}`" type="date" :value="modelValue.scheduledDate" @input="updateScheduledDate" class="form-control date-input" />
        </div>
        <dl v-if="countsFromSlots" class="label-value-list">
          <div>
            <dt>Games to Draft:</dt>
            <dd>{{ modelValue.gamesToDraft }}</dd>
          </div>
          <div>
            <dt>Counter Picks to Draft:</dt>
            <dd>{{ modelValue.counterPicksToDraft }}</dd>
          </div>
        </dl>
        <div v-else-if="!fixedCounts" class="mb-3">
          <label :for="`gamesToDraft-${idSuffix}`" class="form-label">Games to Draft</label>
          <ValidationField
            v-slot="{ errors }"
            :model-value="numberOrEmpty(modelValue.gamesToDraft)"
            :name="`gamesToDraft-${idSuffix}`"
            label="Games to Draft"
            :rules="`required|min_value:${allowNoGames ? 0 : 1}|max_value:50|integer`">
            <input
              :id="`gamesToDraft-${idSuffix}`"
              type="number"
              :value="numberOrEmpty(modelValue.gamesToDraft)"
              @input="updateGamesToDraft"
              :disabled="started"
              class="form-control number-input"
              :aria-describedby="`gamesToDraft-${idSuffix}-error`" />
            <span :id="`gamesToDraft-${idSuffix}-error`" class="text-danger">{{ errors[0] }}</span>
          </ValidationField>
        </div>
        <div v-if="!countsFromSlots && !fixedCounts" class="mb-3">
          <label :for="`counterPicksToDraft-${idSuffix}`" class="form-label">Counter Picks to Draft</label>
          <ValidationField
            v-slot="{ errors }"
            :model-value="numberOrEmpty(modelValue.counterPicksToDraft)"
            :name="`counterPicksToDraft-${idSuffix}`"
            label="Counter Picks to Draft"
            :rules="`required|min_value:0|max_value:${counterPicksToDraftLimit(modelValue)}|integer`">
            <input
              :id="`counterPicksToDraft-${idSuffix}`"
              type="number"
              :value="numberOrEmpty(modelValue.counterPicksToDraft)"
              @input="updateCounterPicksToDraft"
              :disabled="started"
              class="form-control number-input"
              :aria-describedby="`counterPicksToDraft-${idSuffix}-error`" />
            <span :id="`counterPicksToDraft-${idSuffix}-error`" class="text-danger">{{ errors[0] }}</span>
          </ValidationField>
        </div>
      </div>
      <slot name="slots"></slot>
    </div>

    <div class="draft-styles mb-3">
      <explainerBox v-if="explainStyles">
        <p>
          In "Snake" draft order, the draft picks start with the first publisher, go down the list until the last publisher, and then the order reverses for the second round. So the player on the end
          gets two picks in a row.
        </p>
        <p>In "Linear" draft order, each round of picks always starts back from the first publisher.</p>
        <p>
          In either setting, counter picks always start from the <em>last</em> publisher and work their way towards the first. In Snake, they wrap around just like for Standard Games, but the initial
          order is reversed.
        </p>
      </explainerBox>

      <!-- The first draft has no earlier draft's games to counter pick. -->
      <div v-if="!firstDraft && modelValue.counterPicksToDraft > 0" class="mb-3">
        <b-form-checkbox :model-value="modelValue.counterPicksMustBeFromThisDraft" @update:model-value="(checked) => update({ counterPicksMustBeFromThisDraft: checked === true })" :disabled="started">
          <span class="checkbox-label">Require counter picks to be made on games taken during this draft.</span>
          <p>
            If checked, all of the counter picks included in this draft must be of the standard games taken in this draft. If you don't enable this, players will be able to counter pick a game that
            was drafted in a previous draft. It's recommended that you keep this enabled.
          </p>
        </b-form-checkbox>
      </div>

      <b-form-checkbox v-if="canFollowFirstDraft" class="mb-3" :model-value="!stylesUnlocked" @update:model-value="(checked) => $emit('update:stylesUnlocked', checked !== true)">
        <span class="checkbox-label">Keep the same draft styles as the first draft</span>
      </b-form-checkbox>
      <div v-if="!canFollowFirstDraft || stylesUnlocked" class="form-columns draft-style-columns">
        <optionCards
          :model-value="modelValue.standardGameDraftOrderMode"
          :options="standardGameOrderOptions"
          label="Draft Style for Standard Games"
          :readonly="started || !stylesUnlocked"
          @update:model-value="(mode) => update({ standardGameDraftOrderMode: mode })"></optionCards>
        <optionCards
          v-if="modelValue.counterPicksToDraft > 0"
          :model-value="modelValue.counterPickDraftOrderMode"
          :options="counterPickOrderOptions"
          label="Draft Style for Counter Picks"
          :readonly="started || !stylesUnlocked"
          @update:model-value="(mode) => update({ counterPickDraftOrderMode: mode })">
          <template v-if="!started && linearIsRecommended(modelValue)" #default>
            <b-alert variant="info" class="mb-0" :model-value="true">
              When drafting an even number of counter picks, we recommend the "Linear" draft style for your counter picks specifically. With Snake, the person who drafted standard games last also ends
              up with the final counter pick, which is often very punishing.
            </b-alert>
            <b-alert v-if="modelValue.counterPicksToDraft > 2" variant="warning" class="mt-3" :model-value="true">
              That said, drafting an even number of counter picks greater than 2 really compounds the advantage of going first every counter pick round. We recommend you either use any odd number, or
              2 counter picks.
            </b-alert>
          </template>
        </optionCards>
      </div>
      <b-button v-if="!started && !stylesUnlocked && !canFollowFirstDraft" size="sm" variant="warning" @click="unlockStyles">
        <font-awesome-icon icon="pen" />
        Edit Draft Styles
      </b-button>
      <b-alert v-if="!started && (!canFollowFirstDraft || stylesUnlocked) && !usesDefaultDraftOrderModes(modelValue)" variant="warning" class="mb-0" :model-value="true">
        Your chosen draft order settings are not recommended. If you are sure you know what you are doing, you are free to choose them, but be aware you may have an unbalanced experience.
      </b-alert>
    </div>
  </div>
</template>

<script lang="ts">
import { defineComponent, type PropType } from 'vue';

import type { DraftSettingsRequest } from '@/api/clients';
import { getDefaultCounterPickDraftOrderMode, usesDefaultDraftOrderModes } from '@/utilities/leagueCreationPresets';
import { counterPicksToDraftLimit } from '@/utilities/leagueSettingsValidation';
import ExplainerBox from '@/components/generic/explainerBox.vue';
import OptionCards, { type OptionCard } from '@/components/generic/optionCards.vue';
import { linearDraftIcon, snakeDraftIcon } from '@/customIcons';

// One draft's settings, apart from its name, which each page asks for its own way.
export default defineComponent({
  components: {
    ExplainerBox,
    OptionCards
  },
  props: {
    modelValue: { type: Object as PropType<DraftSettingsRequest>, required: true },
    // While the styles are locked, the counter picks' style follows how many there are.
    stylesUnlocked: { type: Boolean, required: true },
    // For a later draft beside the first, which has the same styles until they are unlocked.
    canFollowFirstDraft: { type: Boolean },
    // Tells this draft's fields from another's on the same page.
    idSuffix: { type: String, required: true },
    // The first draft has no earlier draft's games to counter pick.
    firstDraft: { type: Boolean, required: true },
    dateRequired: { type: Boolean, required: true },
    // Shown in place of the scheduled date once the draft has started.
    dateHeld: { type: String, default: undefined },
    // A One Shot league drafts its whole roster.
    fixedCounts: { type: Boolean, default: false },
    // Where the draft has been given its slots, which are counted.
    countsFromSlots: { type: Boolean },
    // For a draft of only counter picks.
    allowNoGames: { type: Boolean, default: false },
    explainStyles: { type: Boolean, default: false },
    started: { type: Boolean, default: false }
  },
  emits: {
    'update:modelValue': (_value: DraftSettingsRequest) => true,
    'update:stylesUnlocked': (_value: boolean) => true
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
  computed: {
    startedHint(): string | undefined {
      return this.started ? `draftStarted-${this.idSuffix}-hint` : undefined;
    }
  },
  methods: {
    counterPicksToDraftLimit,
    usesDefaultDraftOrderModes,
    linearIsRecommended(draft: DraftSettingsRequest): boolean {
      return draft.counterPicksToDraft > 0 && getDefaultCounterPickDraftOrderMode(draft.counterPicksToDraft) === 'Linear';
    },
    numberOrEmpty(value: number): number | undefined {
      return Number.isNaN(value) ? undefined : value;
    },
    update(changes: Partial<DraftSettingsRequest>): void {
      this.$emit('update:modelValue', { ...this.modelValue, ...changes });
    },
    updateScheduledDate(event: Event): void {
      this.update({ scheduledDate: (event.target as HTMLInputElement).value || undefined });
    },
    updateGamesToDraft(event: Event): void {
      this.update({ gamesToDraft: (event.target as HTMLInputElement).valueAsNumber });
    },
    updateCounterPicksToDraft(event: Event): void {
      const counterPicksToDraft = (event.target as HTMLInputElement).valueAsNumber;
      this.update({
        counterPicksToDraft,
        ...(!this.stylesUnlocked && { counterPickDraftOrderMode: getDefaultCounterPickDraftOrderMode(counterPicksToDraft) })
      });
    },
    async unlockStyles(event: MouseEvent): Promise<void> {
      const draftStyles = (event.currentTarget as HTMLElement).closest('.draft-styles');
      this.$emit('update:stylesUnlocked', true);
      await this.$nextTick();
      draftStyles?.querySelector<HTMLInputElement>('input:checked')?.focus();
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

@media (min-width: 992px) {
  .beside-slots {
    display: grid;
    grid-template-columns: repeat(2, minmax(0, 1fr));
    column-gap: 3rem;
    align-items: start;
  }
}

.draft-style-columns {
  --form-column-min: 16.5rem;
  column-gap: 2rem;
}

.date-input {
  max-width: 12rem;
}
</style>
