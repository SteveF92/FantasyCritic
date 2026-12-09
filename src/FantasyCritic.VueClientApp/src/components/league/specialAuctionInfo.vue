<template>
  <div class="alert alert-secondary">
    <div v-if="!isLocked" class="active-layout">
      <div>
        Special Auction in progress for:
        <masterGamePopover :master-game="specialAuction.masterGameYear"></masterGamePopover>
        <div>
          Bids will process <em>for this game only</em> on: <time :datetime="specialAuction.scheduledEndTime">{{ formatDateTimeAt(specialAuction.scheduledEndTime) }}</time>
        </div>
        <countdown :end-time="specialAuction.scheduledEndTime" @finish="endTimeElapsed">
          <template #default="{ timeRemaining }">
            <div>Time Remaining: {{ timeRemaining }}</div>
          </template>
        </countdown>
      </div>
      <b-button v-if="userPublisher" v-b-modal="modalId" variant="primary">
        Place Bid
        <span class="visually-hidden">{{ specialAuction.masterGameYear.gameName }}</span>
      </b-button>
    </div>
    <template v-else>
      <div>
        Auction closed at: <time :datetime="specialAuction.scheduledEndTime">{{ formatDateTime(specialAuction.scheduledEndTime) }}</time>
      </div>
      <p class="auction-status mb-2">This auction is now locked, and will process shortly.</p>
      <p>On a good day, bids process within 10 minutes. If it's been more than 20 minutes, contact us on Discord.</p>
    </template>
    <bidGameForm v-if="userPublisher" :special-auction="specialAuction" :modal-id="modalId"></bidGameForm>
  </div>
</template>

<script lang="ts">
import { defineComponent, type PropType } from 'vue';
import { mapState } from 'pinia';

import type { SpecialAuctionViewModel } from '@/api/clients';
import { useLeagueStore } from '@/store/leagueStore';
import { formatDateTime, formatDateTimeAt } from '@/utilities/formatters';
import Countdown from '@/components/generic/countdown.vue';
import BidGameForm from '@/components/league/modals/bidGameForm.vue';
import MasterGamePopover from '@/components/shared/masterGamePopover.vue';

interface SpecialAuctionInfoData {
  forceLocked: boolean;
}

export default defineComponent({
  components: {
    Countdown,
    MasterGamePopover,
    BidGameForm
  },
  props: {
    specialAuction: { type: Object as PropType<SpecialAuctionViewModel>, required: true }
  },
  data(): SpecialAuctionInfoData {
    return {
      forceLocked: false
    };
  },
  computed: {
    ...mapState(useLeagueStore, ['requiredLeague', 'userPublisher']),
    isLocked(): boolean {
      return this.specialAuction.isLocked || this.specialAuction.processed || this.forceLocked;
    },
    modalId(): string {
      return `bid-game-form-${this.specialAuction.masterGameYear.masterGameID}`;
    }
  },
  methods: {
    formatDateTime,
    formatDateTimeAt,
    endTimeElapsed(): void {
      this.forceLocked = true;
    }
  }
});
</script>

<style scoped>
.active-layout {
  display: flex;
  flex-wrap: wrap;
  gap: 20px;
  align-items: center;
}

.auction-status {
  font-size: 20px;
}
</style>
