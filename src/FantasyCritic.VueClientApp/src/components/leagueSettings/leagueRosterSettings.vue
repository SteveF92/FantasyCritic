<template>
  <div>
    <div class="form-columns">
      <div class="mb-3">
        <label for="standardGames" class="form-label">Total Number of Games</label>
        <p>This is the total number of games that each player will have on their roster.</p>

        <ValidationField v-slot="{ errors }" :model-value="standardGames" name="Total Number of Games" rules="required|min_value:1|max_value:50|integer">
          <input id="standardGames" v-model.lazy="standardGames" name="Total Number of Games" type="number" class="form-control number-input" aria-describedby="standardGames-error" />
          <span id="standardGames-error" class="text-danger">{{ errors[0] }}</span>
        </ValidationField>
      </div>

      <div class="mb-3">
        <label for="counterPicks" class="form-label">Total Number of Counter Picks</label>
        <p>
          Counter picks are essentially bets against a game. For more details,
          <a href="/faq#scoring" target="_blank">click here.</a>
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
      <h2>Special Game Slots</h2>
      <div class="alert alert-info">
        <p>You can use this setting to have certain slots in every player's lineup require certain tags, overriding the rules chosen above.</p>
        <p>
          You can read more in the
          <a href="/faq#drafting" target="_blank">FAQ.</a>, but for example, you can choose to ban 'Yearly Installments' above, but here, specify that one slot
          <em>must</em>
          be a yearly installment. Then, every player must have exactly one 'Yearly Installment'.
        </p>
      </div>
      <specialGameSlotSelector :special-slots="specialSlots" :can-add="canAddSpecialSlot" @add="addSpecialSlot" @remove="removeSpecialSlot" @update-tags="setSpecialSlotTags"></specialGameSlotSelector>
    </section>
  </div>
</template>
<script lang="ts">
import { defineComponent, type PropType } from 'vue';

import type { LeagueYearSettingsRequest } from '@/api/clients';
import { counterPicksLimit } from '@/utilities/leagueSettingsValidation';
import { modelValueFields } from '@/utilities/modelValueFields';
import ExplainerBox from '@/components/generic/explainerBox.vue';
import LeagueTagSelector from '@/components/leagueSettings/leagueTagSelector.vue';
import SpecialGameSlotSelector from '@/components/leagueSettings/specialGameSlotSelector.vue';
import { useRosterSlots } from '@/composables/useRosterSlots';

const settingsField = modelValueFields<LeagueYearSettingsRequest>();

export default defineComponent({
  components: {
    ExplainerBox,
    LeagueTagSelector,
    SpecialGameSlotSelector
  },
  props: {
    modelValue: { type: Object as PropType<LeagueYearSettingsRequest>, required: true }
  },
  emits: {
    'update:modelValue': (_value: LeagueYearSettingsRequest) => true
  },
  setup(props, { emit }) {
    return useRosterSlots(
      () => props.modelValue.slots,
      (slots) => emit('update:modelValue', { ...props.modelValue, slots })
    );
  },
  computed: {
    tags: settingsField('tags')
  },
  methods: {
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
