<template>
  <div class="form-columns">
    <div v-if="$slots.default" class="mb-3">
      <slot></slot>
    </div>
    <div class="mb-3">
      <label for="intendedNumberOfPlayers" class="form-label">{{ playerCountLabel }}</label>
      <ValidationField v-slot="{ errors }" :model-value="playerCount" name="Intended Number of Players" rules="required|min_value:2|max_value:20|integer">
        <input
          id="intendedNumberOfPlayers"
          v-model.number="playerCount"
          name="Intended Number of Players"
          type="number"
          class="form-control number-input"
          aria-describedby="intendedNumberOfPlayers-error intendedNumberOfPlayers-hint" />
        <span id="intendedNumberOfPlayers-error" class="text-danger">{{ errors[0] }}</span>
      </ValidationField>
      <p id="intendedNumberOfPlayers-hint">You aren't locked into this number of people. This is just to recommend how many games to have per person.</p>
    </div>
  </div>

  <div class="form-columns">
    <div>
      <optionCards v-model="gameMode" :options="gameModeOptions" label="Game Mode"></optionCards>
      <div v-if="gameMode === 'Multi Draft'" class="mb-3">
        <label for="numberOfDrafts" class="form-label">How many drafts do you want to hold?</label>
        <ValidationField v-slot="{ errors }" :model-value="numberOfDrafts" name="Number of Drafts" rules="required|min_value:2|max_value:10|integer">
          <input
            id="numberOfDrafts"
            v-model.number="numberOfDrafts"
            name="Number of Drafts"
            type="number"
            class="form-control number-input"
            aria-describedby="numberOfDrafts-error numberOfDrafts-hint" />
          <span id="numberOfDrafts-error" class="text-danger">{{ errors[0] }}</span>
        </ValidationField>
        <p id="numberOfDrafts-hint">You aren't locked into this number, you can add more on later pages or during the year.</p>
      </div>
    </div>

    <optionCards v-model="experienceLevel" :options="experienceLevelOptions" label="Experience Level">
      <p class="mb-0">
        Controls the recommended number of games per player and a few other settings. If your group is new to Fantasy Critic, consider Beginner. If you've been playing Fantasy Critic for years,
        consider Advanced.
      </p>
    </optionCards>
  </div>
</template>

<script lang="ts">
import { defineComponent, type PropType } from 'vue';

import type { ExperienceLevel, GameMode, PresetInput } from '@/utilities/leagueCreationPresets';
import { modelValueFields } from '@/utilities/modelValueFields';
import OptionCards, { type OptionCard } from '@/components/generic/optionCards.vue';

const presetField = modelValueFields<PresetInput>();

export default defineComponent({
  name: 'LeagueCreationPresets',
  components: {
    OptionCards
  },
  setup() {
    const gameModeOptions: OptionCard<GameMode>[] = [
      {
        value: 'Standard',
        title: 'Classic',
        icon: ['fab', 'fort-awesome'],
        description: 'The classic Fantasy Critic experience with one draft, then you bid for games throughout the rest of the year.'
      },
      {
        value: 'Multi Draft',
        title: 'Multi Draft',
        icon: 'list-ol',
        description: 'Run two or more drafts at different points in the year. You can choose whether or not to enable bids in between drafts.'
      },
      { value: 'One Shot', title: 'One Shot', icon: '1', description: 'One draft, which is final. No drops, bids, or trades. Great for a low-commitment league.' }
    ];
    const experienceLevelOptions: OptionCard<ExperienceLevel>[] = [
      { value: 'Beginner', title: 'Beginner', icon: 'chess-pawn' },
      { value: 'Standard', title: 'Standard', icon: 'chess-knight' },
      { value: 'Advanced', title: 'Advanced', icon: 'chess-king' }
    ];

    return { gameModeOptions, experienceLevelOptions };
  },
  props: {
    modelValue: { type: Object as PropType<PresetInput>, required: true },
    playerCountLabel: {
      type: String,
      default: 'How many players do you think will be in this league?'
    }
  },
  emits: {
    'update:modelValue': (_value: PresetInput) => true
  },
  computed: {
    gameMode: presetField('gameMode'),
    experienceLevel: presetField('experienceLevel'),
    playerCount: presetField('playerCount'),
    numberOfDrafts: presetField('numberOfDrafts')
  },
  methods: {
    updateModelValue(changes: Partial<PresetInput>): void {
      this.$emit('update:modelValue', { ...this.modelValue, ...changes });
    }
  }
});
</script>
