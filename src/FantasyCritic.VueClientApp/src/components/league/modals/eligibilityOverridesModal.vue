<template>
  <responsiveModal id="eligibility-overrides-modal" title="Eligibility Overrides" no-footer>
    <div v-if="requiredLeagueYear.eligibilityOverrides.length === 0" class="alert alert-info">There are no eligibility overrides for this league.</div>

    <table v-else class="table table-bordered table-striped">
      <thead>
        <tr class="bg-primary">
          <th scope="col">Game</th>
          <th scope="col">Eligible?</th>
        </tr>
      </thead>
      <tbody>
        <tr v-for="eligibilityOverride in requiredLeagueYear.eligibilityOverrides" :key="eligibilityOverride.masterGame.masterGameID">
          <td>
            <masterGamePopover :master-game="eligibilityOverride.masterGame"></masterGamePopover>
          </td>
          <td>{{ formatYesNo(eligibilityOverride.eligible) }}</td>
        </tr>
      </tbody>
    </table>
  </responsiveModal>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapState } from 'pinia';

import { useLeagueStore } from '@/store/leagueStore';
import { formatYesNo } from '@/utilities/formatters';
import ResponsiveModal from '@/components/generic/responsiveModal.vue';
import MasterGamePopover from '@/components/shared/masterGamePopover.vue';

export default defineComponent({
  components: {
    MasterGamePopover,
    ResponsiveModal
  },
  computed: {
    ...mapState(useLeagueStore, ['requiredLeagueYear'])
  },
  methods: {
    formatYesNo
  }
});
</script>
