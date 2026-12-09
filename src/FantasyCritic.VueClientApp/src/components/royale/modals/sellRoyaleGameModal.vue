<template>
  <b-modal id="sellRoyaleGameModal" ref="sellRoyaleGameModalRef" title="Sell Game" :ok-disabled="submit.isBusy" @show="submit.reset()" @ok="onOk">
    <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true">{{ submit.errorInfo }}</b-alert>
    <template v-if="publisherGame">
      <div v-if="!publisherGame.currentlyIneligible">
        <p>
          Are you sure you want to sell
          <strong>{{ publisherGame.details.masterGame.gameName }}</strong
          >?
        </p>
        <template v-if="publisherGame.inRegretWindow">
          <p>Since you are still within the 10 minute "regret window", you can sell this game back for a full refund.</p>
        </template>
        <template v-else>
          <p>You will get back half of what you spent on the game, plus any advertising money currently assigned to it.</p>
          <p>If the game is confirmed to not release in the quarter, you get back 75% of what you spent on it instead.</p>
        </template>
        <p>
          Money to receive:
          <strong>{{ formatCurrency(publisherGame.details.refundAmount + publisherGame.advertisingMoney) }}</strong>
        </p>
      </div>
      <div v-else>
        <p>
          Because
          <strong>{{ publisherGame.details.masterGame.gameName }}</strong>
          is not eligible for points, you will get a full refund on the money spent.
        </p>
        <p>You'll also get back any advertising money currently assigned to it.</p>
        <p>
          Money to receive:
          <strong>{{ formatCurrency(publisherGame.details.refundAmount + publisherGame.advertisingMoney) }}</strong>
        </p>
      </div>
    </template>
  </b-modal>
</template>

<script lang="ts">
import { defineComponent, type PropType } from 'vue';
import type { BModal, BvTriggerableEvent } from 'bootstrap-vue-next';

import { royaleClient, type SellRoyaleGameRequest } from '@/api/clients';
import { formatMoney } from '@/globalFunctions';
import { formatCurrency } from '@/utilities/formatters';
import type { OwnRoyalePublisherGame } from '@/utilities/royaleGames';
import { useRequest } from '@/composables/useRequest';

export default defineComponent({
  setup() {
    return { submit: useRequest() };
  },
  props: {
    publisherGame: { type: Object as PropType<OwnRoyalePublisherGame | null>, default: null }
  },
  emits: {
    gameSold: (_soldMessage: string) => true,
    saleFailed: () => true
  },
  methods: {
    formatCurrency,
    async onOk(bvModalEvent: BvTriggerableEvent): Promise<void> {
      bvModalEvent.preventDefault();
      await this.sellGame();
    },
    async sellGame(): Promise<void> {
      const publisherGame = this.publisherGame;
      if (!publisherGame || this.submit.isBusy) {
        return;
      }

      const request: SellRoyaleGameRequest = {
        publisherID: publisherGame.publisherID,
        masterGameID: publisherGame.details.masterGame.masterGameID,
        expectedRefundAmount: publisherGame.details.refundAmount,
        expectedAdvertisingMoney: publisherGame.advertisingMoney
      };
      const result = await this.submit.makeRequest(() => royaleClient.sellGame(request), 'Something went wrong when selling the game.');
      if (!result.ok) {
        // It may be the refund that changed, as when the regret window ends. The next try needs the new one.
        this.$emit('saleFailed');
        return;
      }

      (this.$refs.sellRoyaleGameModalRef as InstanceType<typeof BModal> | undefined)?.hide();
      this.$emit('gameSold', `${publisherGame.details.masterGame.gameName} was sold for ${formatMoney(publisherGame.details.refundAmount, 2)}`);
    }
  }
});
</script>
