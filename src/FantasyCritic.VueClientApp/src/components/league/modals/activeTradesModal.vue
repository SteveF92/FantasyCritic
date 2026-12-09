<template>
  <responsiveModal id="active-trades-modal" size="xl" title="Active Trades" no-footer @show="timesOpened++">
    <div v-if="activeTrades.length === 0" class="alert alert-info">There are no active trades for this league. To see past trades, check the League History page.</div>

    <!-- New ones each time it's opened, without the last time's errors and unsent comments. -->
    <tradeSummary v-for="activeTrade in activeTrades" :key="`${timesOpened}-${activeTrade.tradeID}`" :trade="activeTrade" default-visible></tradeSummary>
  </responsiveModal>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapState } from 'pinia';

import { type TradeViewModel } from '@/api/clients';
import { useLeagueStore } from '@/store/leagueStore';
import ResponsiveModal from '@/components/generic/responsiveModal.vue';
import TradeSummary from '@/components/league/tradeSummary.vue';

export default defineComponent({
  components: {
    ResponsiveModal,
    TradeSummary
  },
  data() {
    return {
      timesOpened: 0
    };
  },
  computed: {
    ...mapState(useLeagueStore, ['requiredLeagueYear']),
    activeTrades(): TradeViewModel[] {
      return this.requiredLeagueYear.activeTrades;
    }
  }
});
</script>
