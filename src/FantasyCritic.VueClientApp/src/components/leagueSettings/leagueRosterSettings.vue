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

        <ValidationField
          v-slot="{ errors }"
          :model-value="standardGames"
          name="Total Number of Games"
          :rules="`required|min_value:${lowestCounts.standardGames}|max_value:${maxStandardGames}|integer`">
          <input id="standardGames" v-model.lazy="standardGames" name="Total Number of Games" type="number" class="form-control number-input" aria-describedby="standardGames-error" />
          <span id="standardGames-error" class="text-danger">
            {{ errors[0]
            }}<span v-if="wouldRemoveSavedSlots(standardGamesInput, lowestCounts.standardGames)"
              >, as any less would remove pre-existing slots. If you want to do this, use the slot editor below.</span
            >
          </span>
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
          :rules="`required|min_value:${lowestCounts.counterPicks}|max_value:${counterPicksLimit(modelValue.slots.standardGameSlots.length)}|integer`">
          <input id="counterPicks" v-model.lazy="counterPicks" name="Number of Counter picks" type="number" class="form-control number-input" aria-describedby="counterPicks-error" />
          <span id="counterPicks-error" class="text-danger">
            {{ errors[0]
            }}<span v-if="wouldRemoveSavedSlots(counterPicksInput, lowestCounts.counterPicks)">, as any less would remove pre-existing slots. If you want to do this, use the slot editor below.</span>
          </span>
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

    <section v-if="!hideSlotEditor" class="topic-break">
      <h2>Game Slots</h2>
      <explainerBox>
        <p>You can use these options to deeply customize the rules for your league, on a game by game basis. Some examples:</p>
        <ul>
          <li>
            Require that games in a slot must have certain tags. For example, you can choose to ban 'Expansion Packs' above, but here, specify that one slot
            <em>must</em>
            be an expansion pack. Then, every player must have exactly one 'Expansion Pack'.
          </li>
          <li>
            Require that a slot cannot have certain tags. This is particularly useful for counter picks. You can, for example, ban counter picking unannounced games or yearly installments, if your
            league allows those.
          </li>
          <li v-if="drafts.length >= 2">Lock a slot until a specific draft.</li>
          <li v-if="offersFillDates">
            Enforce that a slot must be filled before or after a certain date. This can be useful to make sure people have to stay engaged throughout the year, rather than filling their whole roster
            at the start or end of the year.
          </li>
          <li>
            Enforce that a game must be released within a certain date range. You could use this to enforce that every player must have a certain number of games releasing per quarter, for example.
          </li>
          <li>Define your own entirely custom scoring rules, to be managed on a per-game basis.</li>
        </ul>

        <p v-if="offersFillDates">
          You can use just about any of these options together to create interesting combinations. For example, maybe you want to require that a slot must be filled by the end of March, but it must
          release in Q4, requiring players to place their bets early. Or, you could require an unannounced game, turn on custom scoring, and grant points if the game gets announced, not released.
        </p>
        <p v-else>
          You can use just about any of these options together to create interesting combinations. For example, you could require an unannounced game, turn on custom scoring, and grant points if the
          game gets announced, not released.
        </p>
        <p>
          Slot order is only about appearance. There is nothing that says that your first draft pick must go into the top slot, for example. That said, if you are going to use the time based slots,
          it's probably clearer for your players if you keep them in a reasonable order.
        </p>
      </explainerBox>

      <explainerBox>
        <p>
          This is a fancy-pants new editor and I'm still working on the best user experience here. There's a lot of options to play with.
          <template v-if="showPresets">The presets below are a good place to start.</template>
        </p>
        <p>
          If you need to add more slots matching an existing slot, use "Duplicate Slot". If you want to copy the settings of one slot onto another one, without changing the number of slots, use the
          "Copy to..." buttons.
        </p>
      </explainerBox>
      <slotPresets v-if="showPresets" :key="timesFilled" v-model="slots" :year="modelValue.year" :several-drafts="severalDrafts" :offers-fill-dates="offersFillDates"></slotPresets>
      <!-- The editor has a form only for the selected slot, so they are all checked here. A slot at fault says so in its row. -->
      <ValidationField :model-value="slots" name="Game Slots" :rules="() => allSlotsAreValid(slots, modelValue.year)">
        <leagueSlotEditor ref="slotEditor" v-model="slots" :year="modelValue.year" :drafts="drafts" :hide-fill-dates="!offersFillDates"></leagueSlotEditor>
      </ValidationField>
    </section>
  </div>
</template>
<script lang="ts">
import { defineComponent, type PropType } from 'vue';

import type { LeagueSlotListsRequest, LeagueYearSettingsRequest } from '@/api/clients';
import type { SlotDraft } from '@/types/vueTypes';
import type { GameMode } from '@/utilities/leagueCreationPresets';
import { counterPicksLimit, maxStandardGames } from '@/utilities/leagueSettingsValidation';
import { allSlotsAreValid, hasOwnRules, isSaved, resizeSlots } from '@/utilities/leagueSlots';
import { modelValueFields } from '@/utilities/modelValueFields';
import { keepPresets } from '@/utilities/slotPresets';
import ExplainerBox from '@/components/generic/explainerBox.vue';
import LeagueSlotEditor from '@/components/leagueSettings/leagueSlotEditor.vue';
import LeagueTagSelector from '@/components/leagueSettings/leagueTagSelector.vue';
import SlotPresets from '@/components/leagueSettings/slotPresets.vue';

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
  setup() {
    return { maxStandardGames };
  },
  components: {
    ExplainerBox,
    LeagueSlotEditor,
    LeagueTagSelector,
    SlotPresets
  },
  props: {
    modelValue: { type: Object as PropType<LeagueYearSettingsRequest>, required: true },
    gameMode: { type: String as PropType<GameMode>, default: 'Standard' },
    // Left out where slots are given to the drafts on another step.
    drafts: { type: Array as PropType<SlotDraft[]>, default: () => [] },
    // For a new league that should be kept simple, whose slots are all plain.
    hideSlotEditor: { type: Boolean },
    // Only while creating or renewing a league.
    showPresets: { type: Boolean },
    // Counts each time the page fills in the settings itself, so the presets start over from them.
    timesFilled: { type: Number, default: 0 }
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
    severalDrafts(): boolean {
      return this.gameMode === 'Multi Draft';
    },
    // A slot can't have both a draft and dates, so there is no choice where the drafts are given their slots later on.
    offersFillDates(): boolean {
      return !this.oneShotLeague && !(this.showPresets && this.severalDrafts);
    },
    // Once some slots have rules of their own, a lower number doesn't say which slots to remove. So it can only go down to
    // the saved slots that are left, and those are removed one by one in the editor.
    lockedToSavedSlots(): boolean {
      return [...this.slots.standardGameSlots, ...this.slots.counterPickSlots].some(hasOwnRules);
    },
    lowestCounts(): { standardGames: number; counterPicks: number } {
      const { standardGameSlots, counterPickSlots } = this.slots;
      return {
        standardGames: this.lockedToSavedSlots ? Math.max(1, standardGameSlots.filter(isSaved).length) : 1,
        counterPicks: this.lockedToSavedSlots ? counterPickSlots.filter(isSaved).length : 0
      };
    },
    tags: settingsField('tags'),
    slots: settingsField('slots'),
    standardGames: {
      get(): CountInput {
        return this.standardGamesInput;
      },
      set(value: CountInput): void {
        this.standardGamesInput = value;
        if (isCountWithin(value, this.lowestCounts.standardGames, maxStandardGames)) {
          this.resizeList('standardGameSlots', value);
        }
      }
    },
    counterPicks: {
      get(): CountInput {
        return this.counterPicksInput;
      },
      set(value: CountInput): void {
        this.counterPicksInput = value;
        if (isCountWithin(value, this.lowestCounts.counterPicks, counterPicksLimit(this.slots.standardGameSlots.length))) {
          this.resizeList('counterPickSlots', value);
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
    allSlotsAreValid,
    counterPicksLimit,
    wouldRemoveSavedSlots(count: CountInput, lowestCount: number): boolean {
      return this.lockedToSavedSlots && isCountWithin(count, 0, lowestCount - 1);
    },
    resizeList(listName: keyof LeagueSlotListsRequest, count: number): void {
      const slots = this.slots[listName];
      const resized = resizeSlots(slots, count, this.showPresets);
      const resizedSlots = { ...this.slots, [listName]: resized };
      this.slots = this.showPresets && this.severalDrafts ? keepPresets(this.slots, resizedSlots, this.modelValue.year) : resizedSlots;
      if (resized.length > slots.length) {
        const firstNewSlot = resized.findIndex((slot) => !slots.includes(slot));
        (this.$refs.slotEditor as InstanceType<typeof LeagueSlotEditor> | undefined)?.selectNewSlot(listName, firstNewSlot);
      }
    },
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
