<template>
  <section class="topic-break">
    <h2>
      <button v-if="collapsible" v-b-toggle.advanced-settings-collapse type="button" class="collapse-toggle">
        Advanced Settings
        <span class="collapse-opened"><font-awesome-icon icon="caret-down" /></span>
        <span class="collapse-closed"><font-awesome-icon icon="caret-left" /></span>
      </button>
      <template v-else>Advanced Settings</template>
    </h2>
    <component :is="collapsible ? collapse : 'div'" id="advanced-settings-collapse">
      <div class="alert alert-info">We recommend you keep these settings to the default options.</div>
      <div class="mb-3">
        <label for="scoringSystem" class="form-label">90+ Points Rule</label>
        <b-form-select id="scoringSystem" v-model="scoringSystem" :options="possibleLeagueOptions.scoringSystems"></b-form-select>
        <p>
          This option controls how many fantasy points each critic score point over 90 counts as. To be truthful, any option other than 1 is a bit of a "legacy feature", and I'd recommend you stick
          with 1.
        </p>
      </div>
      <div class="mb-3">
        <label for="tiebreakSystem" class="form-label">Tiebreak System</label>
        <b-form-select id="tiebreakSystem" v-model="tiebreakSystem" :options="possibleLeagueOptions.tiebreakSystems"></b-form-select>
        <p>This setting handles how ties on bids are handled. We recommend you stick with 'Lowest Projected Points', as it keeps leagues more competitive.</p>
      </div>
      <div class="mb-3">
        <label for="releaseSystem" class="form-label">Game Release Rule</label>
        <b-form-select id="releaseSystem" v-model="releaseSystem" :options="possibleLeagueOptions.releaseSystems"></b-form-select>
        <p>
          This setting handles whether or not a game must be officially released in order to get points. By default, they do. However, recently, more and more games have had "strange" release
          situations such as
          <em>Overwatch 2</em>
          and
          <em>Multiversus</em>. This option will allow a player to get points as soon as a game has an OpenCritic score, regardless of its release status. This also means that Early Access games
          <em>will</em>
          count for points while they are in early access.
        </p>
      </div>
      <div class="mb-3">
        <label for="ineligibleGameSystem" class="form-label">Handling of Ineligible Games on Roster</label>
        <b-form-select id="ineligibleGameSystem" v-model="ineligibleGameSystem" :options="possibleLeagueOptions.ineligibleGameSystems"></b-form-select>
        <p>
          Controls how the league treats standard games on a roster that are ineligible under the league tag rules. This can happen in a couple of ways, but the most common is if a game's tags change
          after a player already has it. "Case by Case Basis" is effectively a legacy mode that's here as a default because this option is new. The other options all clarify exactly how an ineligible
          game is to be treated if a player wants to drop it. If you choose one of the options that allows it to be dropped, it will be droppable
          <em>even after release,</em>
          as it could never score points for the player anyway. Also note that if you choose "Droppable As Will Release", and the game is both ineligible
          <strong>and</strong>
          it will not release, then the game will be droppable as "Will Not Release". The system is always going to give the player the most lenient drop option available.
        </p>
      </div>
      <div class="mb-3">
        <label for="counterPickDeadline" class="form-label">Counter Pick Deadline</label>
        <dateInput id="counterPickDeadline" v-model="counterPickDeadline" />
        <p>
          After this date, a game without a confirmed release date can no longer be counter picked. This is only relevant if your league has "pickup counter picks". The intention for this is to
          prevent players from waiting until the very end of the year to counter pick a game that is almost certain to not release this year.
        </p>
        <p>A 'confirmed release date' means a single date, like "December 12th, 2022". A release date of "2022" does not count.</p>
        <p>If you set this to December 31st, it will effectively have no relevance.</p>
      </div>
      <div class="mb-3">
        <label for="mightReleaseDroppableDate" class="form-label">Might Release Droppable Date</label>
        <div class="clearable-date">
          <dateInput id="mightReleaseDroppableDate" v-model="mightReleaseDroppableDate" />
          <b-button variant="warning" size="sm" @click="mightReleaseDroppableDate = undefined">Clear</b-button>
        </div>

        <p>If you enable this option, then after this date, a game that is considered "might release" will be treated like a "will not release" game for dropping and counter picking purposes.</p>
        <p>"Might Release" means a game with a release date like "TBA". If a game has a non-specific {{ year }} date, then it will still be counted as "Will Release" for {{ year }}.</p>
        <p>In more technical terms, this is based on the "Maximum Release Date" that you can see on the Master Game page.</p>
      </div>
      <div>
        <b-form-checkbox v-model="allowMoveIntoIneligible">
          <span class="checkbox-label">Allow games to be moved into ineligible slots</span>
          <p>Usually, you cannot intentionally move a game into a slot it is not eligible for. If you want to play with custom rules like having a "bench", then you'll need to enable this.</p>
        </b-form-checkbox>
      </div>
    </component>
  </section>
</template>
<script lang="ts">
import { defineComponent, type PropType } from 'vue';
import { mapState } from 'pinia';
import { BCollapse } from 'bootstrap-vue-next';

import type { LeagueYearSettingsRequest } from '@/api/clients';
import { useInterLeagueStore } from '@/store/interLeagueStore';
import { modelValueFields } from '@/utilities/modelValueFields';
import DateInput from '@/components/generic/dateInput.vue';

const settingsField = modelValueFields<LeagueYearSettingsRequest>();

export default defineComponent({
  components: {
    DateInput
  },
  props: {
    modelValue: { type: Object as PropType<LeagueYearSettingsRequest>, required: true },
    year: { type: Number, required: true },
    collapsible: { type: Boolean, default: true }
  },
  setup() {
    return { collapse: BCollapse };
  },
  emits: {
    'update:modelValue': (_value: LeagueYearSettingsRequest) => true
  },
  computed: {
    ...mapState(useInterLeagueStore, ['possibleLeagueOptions']),
    allowMoveIntoIneligible: settingsField('allowMoveIntoIneligible'),
    counterPickDeadline: settingsField('counterPickDeadline'),
    ineligibleGameSystem: settingsField('ineligibleGameSystem'),
    mightReleaseDroppableDate: settingsField('mightReleaseDroppableDate'),
    releaseSystem: settingsField('releaseSystem'),
    scoringSystem: settingsField('scoringSystem'),
    tiebreakSystem: settingsField('tiebreakSystem')
  },
  methods: {
    updateModelValue(changes: Partial<LeagueYearSettingsRequest>): void {
      this.$emit('update:modelValue', { ...this.modelValue, ...changes });
    }
  }
});
</script>
<style scoped>
.checkbox-label {
  padding-left: 25px;
}

label {
  font-size: 18px;
}

.collapse-toggle {
  padding: 0;
  border: 0;
  background: none;
  font: inherit;
  color: inherit;
  text-align: inherit;
}

.clearable-date {
  display: flex;
  gap: 5px;
}
</style>
