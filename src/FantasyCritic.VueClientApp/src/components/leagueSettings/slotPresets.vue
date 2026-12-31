<template>
  <section class="slot-presets" aria-labelledby="slotPresetsHeading">
    <h3 id="slotPresetsHeading">Presets</h3>
    <b-form-checkbox v-if="offered.Draft" id="draftPreset" v-model="checked.Draft">I want the games my players publish to be divided across our various drafts.</b-form-checkbox>
    <b-form-checkbox id="tagsPreset" v-model="checked.Tags">I want my players to have to publish a variety of types of games.</b-form-checkbox>
    <b-form-checkbox id="releaseDatesPreset" v-model="checked.ReleaseDates">I want my players to have to publish games that release in a spread out window across the year.</b-form-checkbox>
    <b-form-checkbox v-if="offered.FillDates" id="fillDatesPreset" v-model="checked.FillDates">I want my players to have to pick games to publish at various times in the year.</b-form-checkbox>
    <div class="button-row mt-3">
      <b-button id="applyPresets" variant="primary" :disabled="chosen.length === 0" @click="apply">Apply Presets</b-button>
      <b-button id="clearSlots" variant="secondary" @click="clear">Clear all Special Requirements</b-button>
    </div>
  </section>
</template>

<script lang="ts">
import { defineComponent, type PropType } from 'vue';

import type { LeagueSlotListsRequest } from '@/api/clients';
import { applySlotPresets, clearSlotOptions, getMatchingPresets, type SlotPreset } from '@/utilities/slotPresets';

function checkOnly(presets: SlotPreset[]): Record<SlotPreset, boolean> {
  const isChecked = (preset: SlotPreset) => presets.includes(preset);
  return { Tags: isChecked('Tags'), ReleaseDates: isChecked('ReleaseDates'), Draft: isChecked('Draft'), FillDates: isChecked('FillDates') };
}

// What a manager might want from their league, to set up all of its slots to match. The boxes start with what the slots
// are already set up for.
export default defineComponent({
  props: {
    modelValue: { type: Object as PropType<LeagueSlotListsRequest>, required: true },
    year: { type: Number, required: true },
    numberOfDrafts: { type: Number, required: true },
    oneShotLeague: { type: Boolean }
  },
  emits: {
    'update:modelValue': (_value: LeagueSlotListsRequest) => true
  },
  data() {
    return { checked: checkOnly(getMatchingPresets(this.modelValue, this.year, this.numberOfDrafts)) };
  },
  computed: {
    offered(): Record<SlotPreset, boolean> {
      const isMultiDraft = this.numberOfDrafts >= 2;
      return { Tags: true, ReleaseDates: true, Draft: isMultiDraft, FillDates: !isMultiDraft && !this.oneShotLeague };
    },
    // The league can change after a box is checked, and no longer offer it.
    chosen(): SlotPreset[] {
      return (Object.keys(this.checked) as SlotPreset[]).filter((preset) => this.checked[preset] && this.offered[preset]);
    }
  },
  methods: {
    apply(): void {
      this.$emit('update:modelValue', applySlotPresets(this.modelValue, this.chosen, this.year, this.numberOfDrafts));
    },
    clear(): void {
      this.checked = checkOnly([]);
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
