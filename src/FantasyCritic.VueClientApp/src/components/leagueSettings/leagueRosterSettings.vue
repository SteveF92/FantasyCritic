<template>
  <div>
    <div class="form-columns">
      <div class="mb-3">
        <label for="standardGames" class="form-label">Total Number of Games</label>
        <p v-if="!oneShotLeague">
          This is the total number of games that each player will have on their roster. Not all of these games will be drafted, you will choose how many to draft vs how many should be picked up after
          the draft on the next step.
        </p>
        <p v-else>This is the total number of games that each player will have on their roster. Since you have chosen a "One Shot" league, this is also the amount of games to be drafted.</p>

        <ValidationField v-slot="{ errors }" :model-value="standardGames" name="Total Number of Games" rules="required|min_value:1|max_value:50|integer">
          <input id="standardGames" v-model.lazy="standardGames" name="Total Number of Games" type="number" class="form-control number-input" aria-describedby="standardGames-error" />
          <span id="standardGames-error" class="text-danger">{{ errors[0] }}</span>
        </ValidationField>
      </div>

      <div class="mb-3">
        <label for="counterPicks" class="form-label">Total Number of Counter Picks</label>
        <p>
          Counter picks are essentially bets against a game. After everyone has drafted their roster of games, the players will draft their counter picks. A counter pick is a game from someone else’s
          roster, but instead of getting points for it, you <em>lose</em> points for it. The goal is to choose a game from someone else’s team that you think will be bad, or one that you think won't
          even release.
        </p>

        <p>
          It <em>is</em> possible to gain points from a counter pick, but only when the game scores below a 70. If the game loses points for the original player that chose it, then the counter picker
          will gain points. You can see more examples on the <a href="/faq#scoring" target="_blank">FAQ page.</a>
        </p>

        <ValidationField
          v-slot="{ errors }"
          :model-value="counterPicks"
          name="Number of Counter picks"
          :rules="`required|min_value:0|max_value:${counterPicksLimit(modelValue.slots.standardGameSlots.length)}|integer`">
          <input id="counterPicks" v-model.lazy="counterPicks" name="Number of Counter picks" type="number" class="form-control number-input" aria-describedby="counterPicks-error" />
          <span id="counterPicks-error" class="text-danger">{{ errors[0] }}</span>
        </ValidationField>
      </div>
    </div>

    <section class="topic-break">
      <h2>Eligibility Settings</h2>
      <explainerBox>
        <p>
          These options let you choose what games are available in your league. These settings can be overridden on a game by game basis, and I recommend you lean towards being more restrictive, and
          allow specific exemptions if your entire league decides on one. The default options are the recommended settings.
        </p>
        <p>Check the box next to a tag to allow it in your league, uncheck it to ban it.</p>
      </explainerBox>
      <leagueTagSelector v-model="tags"></leagueTagSelector>
    </section>

    <section class="topic-break">
      <h2>Game Slots</h2>
      <explainerBox>
        <p>TODO this whole section needs to be revisited. We need to explain the new options, and we'll put preset examples around here too.</p>
        <p>You can use this setting to have certain slots in every player's lineup require certain tags, overriding the rules chosen above.</p>
        <p>
          For example, you can choose to ban 'Expansion Packs' above, but here, specify that one slot
          <em>must</em>
          be an expansion pack. Then, every player must have exactly one 'Expansion Pack'.
        </p>

        <p>Slot order is only about appearance. There is nothing that says that your first draft pick must go into the top slot, for example.</p>
      </explainerBox>
      <!-- The editor has a form only for the selected slot, so they are all checked here. A slot at fault says so in its row. -->
      <ValidationField :model-value="slots" name="Game Slots" :rules="() => allSlotDatesAreValid(slots, modelValue.year)">
        <leagueSlotEditor v-model="slots" :year="modelValue.year" :drafts="drafts" :one-shot-league="oneShotLeague"></leagueSlotEditor>
      </ValidationField>
    </section>
  </div>
</template>
<script lang="ts">
import { defineComponent, type PropType } from 'vue';

import type { LeagueYearSettingsRequest } from '@/api/clients';
import type { SlotDraft } from '@/types/vueTypes';
import type { GameMode } from '@/utilities/leagueCreationPresets';
import { counterPicksLimit } from '@/utilities/leagueSettingsValidation';
import { allSlotDatesAreValid, resizeSlots } from '@/utilities/leagueSlots';
import { modelValueFields } from '@/utilities/modelValueFields';
import ExplainerBox from '@/components/generic/explainerBox.vue';
import LeagueSlotEditor from '@/components/leagueSettings/leagueSlotEditor.vue';
import LeagueTagSelector from '@/components/leagueSettings/leagueTagSelector.vue';

type CountInput = number | '';

interface LeagueRosterSettingsData {
  // What was typed, so the field can show why a count wasn't applied to the slots.
  standardGamesInput: CountInput;
  counterPicksInput: CountInput;
}

const settingsField = modelValueFields<LeagueYearSettingsRequest>();

function isCountWithin(value: CountInput, min: number, max: number): value is number {
  return Number.isInteger(value) && Number(value) >= min && Number(value) <= max;
}

export default defineComponent({
  components: {
    ExplainerBox,
    LeagueSlotEditor,
    LeagueTagSelector
  },
  props: {
    modelValue: { type: Object as PropType<LeagueYearSettingsRequest>, required: true },
    gameMode: { type: String as PropType<GameMode>, default: 'Standard' },
    // Only the ones that already exist, since a slot is tied to a draft by its ID.
    drafts: { type: Array as PropType<SlotDraft[]>, default: () => [] }
  },
  emits: {
    'update:modelValue': (_value: LeagueYearSettingsRequest) => true
  },
  data(): LeagueRosterSettingsData {
    return {
      standardGamesInput: this.modelValue.slots.standardGameSlots.length,
      counterPicksInput: this.modelValue.slots.counterPickSlots.length
    };
  },
  computed: {
    oneShotLeague(): boolean {
      return this.gameMode === 'One Shot';
    },
    tags: settingsField('tags'),
    slots: settingsField('slots'),
    standardGames: {
      get(): CountInput {
        return this.standardGamesInput;
      },
      set(value: CountInput): void {
        this.standardGamesInput = value;
        if (isCountWithin(value, 1, 50)) {
          this.slots = { ...this.slots, standardGameSlots: resizeSlots(this.slots.standardGameSlots, value) };
        }
      }
    },
    counterPicks: {
      get(): CountInput {
        return this.counterPicksInput;
      },
      set(value: CountInput): void {
        this.counterPicksInput = value;
        if (isCountWithin(value, 0, counterPicksLimit(this.slots.standardGameSlots.length))) {
          this.slots = { ...this.slots, counterPickSlots: resizeSlots(this.slots.counterPickSlots, value) };
        }
      }
    }
  },
  watch: {
    'modelValue.slots.standardGameSlots'(slots: LeagueYearSettingsRequest['slots']['standardGameSlots']): void {
      this.standardGamesInput = slots.length;
    },
    'modelValue.slots.counterPickSlots'(slots: LeagueYearSettingsRequest['slots']['counterPickSlots']): void {
      this.counterPicksInput = slots.length;
    }
  },
  methods: {
    allSlotDatesAreValid,
    counterPicksLimit,
    updateModelValue(changes: Partial<LeagueYearSettingsRequest>): void {
      this.$emit('update:modelValue', { ...this.modelValue, ...changes });
    }
  }
});
</script>
<style scoped>
label {
  font-size: 18px;
}
</style>
