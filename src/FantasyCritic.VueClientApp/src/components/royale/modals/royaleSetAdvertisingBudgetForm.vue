<template>
  <b-modal id="setAdvertisingMoneyModal" ref="setAdvertisingMoneyModalRef" title="Set Advertising Budget" :ok-disabled="!canSetBudget" @show="clearData" @ok="onOk">
    <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true">{{ submit.errorInfo }}</b-alert>
    <template v-if="publisherGame">
      <p>
        How much money do you want to allocate to
        <strong>{{ publisherGame.details.masterGame.gameName }}</strong
        >?
      </p>
      <template v-if="year === 2026">
        <p>Each dollar allocated will increase your fantasy points received by 5%</p>
        <p>You can spend up to $10 for a bonus of 50%.</p>
      </template>
      <template v-else>
        <p>Each dollar allocated will increase your fantasy points received by 10%</p>
        <p>You can spend up to $5 for a bonus of 50%.</p>
      </template>

      <p>You can adjust this up until the game is locked, which happens when the game is 7 days away from release, or when it gets its first review on OpenCritic.</p>
      <form class="mb-3 row" @submit.prevent="setBudget">
        <label for="advertisingBudgetToSet" class="col-sm-2 col-form-label">Budget</label>
        <div class="col-sm-10">
          <input id="advertisingBudgetToSet" v-model.number="advertisingBudget" type="number" min="0" :max="maxBudget" step="any" class="form-control" />
        </div>
      </form>
    </template>
  </b-modal>
</template>

<script lang="ts">
import { defineComponent, type PropType } from 'vue';
import type { BModal, BvTriggerableEvent } from 'bootstrap-vue-next';

import { royaleClient, type SetAdvertisingMoneyRequest } from '@/api/clients';
import type { OwnRoyalePublisherGame } from '@/utilities/royaleGames';
import { useRequest } from '@/composables/useRequest';

interface RoyaleSetAdvertisingBudgetFormData {
  advertisingBudget: number | '';
}

export default defineComponent({
  setup() {
    return { submit: useRequest() };
  },
  props: {
    publisherGame: { type: Object as PropType<OwnRoyalePublisherGame | null>, default: null },
    year: { type: Number, required: true }
  },
  emits: {
    budgetSet: () => true
  },
  data(): RoyaleSetAdvertisingBudgetFormData {
    return {
      advertisingBudget: 0
    };
  },
  computed: {
    canSetBudget(): boolean {
      const budget = this.advertisingBudget;
      const maxBudget = this.year === 2026 ? 10 : 5;
      return this.publisherGame !== null && budget !== '' && budget >= 0 && budget <= maxBudget && !this.submit.isBusy;
    },
    maxBudget(): number {
      if (this.year === 2026) {
        return 10;
      }

      return 5;
    }
  },
  watch: {
    publisherGame() {
      this.clearData();
    }
  },
  methods: {
    async onOk(bvModalEvent: BvTriggerableEvent): Promise<void> {
      bvModalEvent.preventDefault();
      await this.setBudget();
    },
    async setBudget(): Promise<void> {
      const publisherGame = this.publisherGame;
      const budget = this.advertisingBudget;
      if (!publisherGame || budget === '' || !this.canSetBudget) {
        return;
      }

      const request: SetAdvertisingMoneyRequest = {
        publisherID: publisherGame.publisherID,
        masterGameID: publisherGame.details.masterGame.masterGameID,
        advertisingMoney: budget
      };
      const result = await this.submit.makeRequest(() => royaleClient.setAdvertisingMoney(request), 'Something went wrong when setting the advertising budget.');
      if (!result.ok) {
        return;
      }

      (this.$refs.setAdvertisingMoneyModalRef as InstanceType<typeof BModal> | undefined)?.hide();
      this.$emit('budgetSet');
    },
    clearData(): void {
      this.advertisingBudget = this.publisherGame?.advertisingMoney ?? 0;
      this.submit.reset();
    }
  }
});
</script>
