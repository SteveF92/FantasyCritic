<template>
  <section class="slot-presets" aria-labelledby="slotPresetsHeading">
    <h3 id="slotPresetsHeading">Presets</h3>
    <b-form-checkbox id="varietyPreset" v-model="variety">I want my players to have to publish a variety of types of games.</b-form-checkbox>
    <template v-if="offeredTimedPresets.length > 0">
      <p id="timedPresetsLabel" class="mt-3 mb-1 fw-bold">Time based presets</p>
      <b-form-radio-group v-model="timed" stacked aria-labelledby="timedPresetsLabel">
        <b-form-radio id="noTimedPreset" value="None">No special time based requirements.</b-form-radio>
        <b-form-radio v-if="offeredTimedPresets.includes('SpreadReleases')" id="spreadReleasesPreset" value="SpreadReleases">
          I want my players to have to publish games that release in a spread out window across the year.
        </b-form-radio>
        <b-form-radio v-if="offeredTimedPresets.includes('SpreadPicks')" id="spreadPicksPreset" value="SpreadPicks">
          I want my players to have to pick games to publish at various times in the year.
        </b-form-radio>
        <b-form-radio v-if="offeredTimedPresets.includes('CalledShots')" id="calledShotsPreset" value="CalledShots"
          >I want my players to have to "call a few shots" at the start of the league by picking games releasing at the end of the year.</b-form-radio
        >
      </b-form-radio-group>
    </template>
    <div class="button-row mt-3">
      <b-button id="applyPresets" variant="primary" :disabled="!variety && !chosenTimedPreset" @click="apply">Apply Presets</b-button>
      <b-button id="clearSlots" variant="secondary" @click="clear">Clear all Special Requirements</b-button>
    </div>
  </section>
</template>

<script lang="ts">
import { defineComponent, type PropType } from 'vue';

import type { LeagueSlotListsRequest } from '@/api/clients';
import { applySlotPresets, clearSlotOptions, getMatchingPresets, getOfferedTimedPresets, type TimedPreset } from '@/utilities/slotPresets';

interface SlotPresetsData {
  variety: boolean;
  timed: TimedPreset | 'None';
}

// What a manager might want from their league, to set up all of its slots to match. The choices start with what the slots
// are already set up for.
export default defineComponent({
  props: {
    modelValue: { type: Object as PropType<LeagueSlotListsRequest>, required: true },
    year: { type: Number, required: true },
    severalDrafts: { type: Boolean },
    offersFillDates: { type: Boolean }
  },
  emits: {
    'update:modelValue': (_value: LeagueSlotListsRequest) => true
  },
  data(): SlotPresetsData {
    const { variety, timed } = getMatchingPresets(this.modelValue, this.year, this.severalDrafts);
    return { variety, timed: timed ?? 'None' };
  },
  computed: {
    offeredTimedPresets(): TimedPreset[] {
      return getOfferedTimedPresets(this.year, this.offersFillDates);
    },
    // The league can change after a preset is chosen, and no longer offer it.
    chosenTimedPreset(): TimedPreset | undefined {
      return this.offeredTimedPresets.find((preset) => preset === this.timed);
    }
  },
  methods: {
    apply(): void {
      this.$emit('update:modelValue', applySlotPresets(this.modelValue, { variety: this.variety, timed: this.chosenTimedPreset }, this.year, this.severalDrafts));
    },
    clear(): void {
      this.variety = false;
      this.timed = 'None';
      this.$emit('update:modelValue', clearSlotOptions(this.modelValue));
    }
  }
});
</script>

<style scoped>
.slot-presets {
  margin-bottom: 1rem;
  padding: 1rem;
  border-radius: 5px;
  background-color: rgba(0, 0, 0, 0.35);
}
</style>
