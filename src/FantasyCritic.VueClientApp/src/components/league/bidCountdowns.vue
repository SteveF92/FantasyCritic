<template>
  <div class="alert alert-primary">
    <template v-if="actionProcessing">
      <p class="bid-status mb-2">Bids are processing as we speak</p>
      <p>On a good day, bids process within 10 minutes. If it's been more than 20 minutes, check Discord for updates.</p>
    </template>
    <countdown v-else-if="nextPublicRevealTime" :end-time="nextPublicRevealTime" @finish="publicBidRevealTimeElapsed">
      <template #default="{ timeRemaining }">
        <p class="bid-status">Bids will be revealed in {{ timeRemaining }}</p>
      </template>
    </countdown>
    <countdown v-else-if="nextBidTime" :end-time="nextBidTime" @finish="nextBidTimeElapsed">
      <template #default="{ timeRemaining }">
        <p class="bid-status">Bids process in {{ timeRemaining }}</p>
      </template>
    </countdown>
  </div>
</template>

<script lang="ts">
import { defineComponent, type PropType } from 'vue';
import { mapState } from 'pinia';

import { useInterLeagueStore } from '@/store/interLeagueStore';
import Countdown from '@/components/generic/countdown.vue';

type CountdownMode = 'NextBid' | 'NextPublic';

interface BidCountdownsData {
  forceActionProcessing: boolean;
}

export default defineComponent({
  components: {
    Countdown
  },
  props: {
    mode: { type: String as PropType<CountdownMode>, required: true }
  },
  emits: { publicBidRevealTimeElapsed: () => true },
  data(): BidCountdownsData {
    return {
      forceActionProcessing: false
    };
  },
  computed: {
    ...mapState(useInterLeagueStore, ['bidTimes']),
    nextPublicRevealTime(): string | null {
      if (this.mode !== 'NextPublic') {
        return null;
      }

      return this.bidTimes.nextPublicBiddingTime;
    },
    nextBidTime(): string | null {
      if (this.mode !== 'NextBid') {
        return null;
      }

      return this.bidTimes.nextBidLockTime;
    },
    actionProcessing(): boolean {
      return this.forceActionProcessing || this.bidTimes.actionProcessingMode;
    }
  },
  methods: {
    nextBidTimeElapsed(): void {
      this.forceActionProcessing = true;
    },
    publicBidRevealTimeElapsed(): void {
      this.$emit('publicBidRevealTimeElapsed');
    }
  }
});
</script>

<style scoped>
.bid-status {
  font-size: 20px;
}
</style>
