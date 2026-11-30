<template>
  <b-alert variant="secondary" :model-value="true">
    <div v-if="!isLocked" class="active-layout">
      <div>
        Special Auction in progress for:
        <masterGamePopover :master-game="specialAuction.masterGameYear"></masterGamePopover>
        <div>Bids will process for this game only on: {{ formatDateTimeAt(scheduledEndTime) }}</div>
        <countdown :end-time="specialAuction.scheduledEndTime" @finish="endTimeElapsed">
          <template #default="{ timeRemaining }">
            <span class="countdown">Time Remaining: {{ timeRemaining }}</span>
          </template>
        </countdown>
      </div>
      <b-button v-if="userPublisher" v-b-modal="modalId" variant="primary" class="bid-button">Place Bid</b-button>
    </div>
    <div v-else>
      <div>Auction closed at: {{ formatDateTime(scheduledEndTime) }}</div>
      <h3>This auction is now locked, and will process shortly.</h3>
      On a good day, bids process within 10 minutes. If it's been more than 20 minutes, contact us on Discord.
    </div>
    <bidGameForm v-if="userPublisher" :special-auction="specialAuction" :modal-id="modalId"></bidGameForm>
  </b-alert>
</template>

<script lang="ts">
import { defineComponent, type PropType } from 'vue';
import { mapState } from 'pinia';
import { DateTime } from 'luxon';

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
    scheduledEndTime(): string {
      return DateTime.fromISO(this.specialAuction.scheduledEndTime).toFormat('yyyy-MM-dd HH:mm:ss');
    },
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
.countdown {
  font-weight: bold;
}
.active-layout {
  display: flex;
  flex-wrap: wrap;
  gap: 20px;
  align-items: center;
}
</style>
