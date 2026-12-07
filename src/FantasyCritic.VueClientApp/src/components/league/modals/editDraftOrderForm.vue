<template>
  <responsiveModal id="edit-draft-order-form" ref="modal" v-slot="{ isFullScreen }" title="Set Draft Order" no-footer :on-back="settingManually ? backToOptions : null" @show="clearData">
    <div v-if="!settingManually" class="order-options">
      <p>How do you want to set the draft order?</p>
      <p class="fw-bold">Recommended:</p>
      <b-button variant="success" :disabled="submit.isBusy" @click="setDraftOrder(recommendedOption.type)">{{ recommendedOption.text }}</b-button>
      <p class="fw-bold mt-2">Other Options:</p>
      <b-button v-for="option in otherOptions" :key="option.type" variant="secondary" :disabled="submit.isBusy" @click="setDraftOrder(option.type)">{{ option.text }}</b-button>
      <b-button id="set-draft-order-manually" variant="secondary" :disabled="submit.isBusy" @click="setManually">Manually</b-button>
    </div>

    <section v-else ref="manualOrder" tabindex="-1" aria-label="Manually" class="manual-order">
      <b-button v-if="!isFullScreen" variant="secondary" class="mb-3" @click="backToOptions">Go Back</b-button>
      <p>
        <font-awesome-icon icon="bars" />
        Drag and drop to change order.
      </p>
      <VueDraggable v-model="desiredDraftOrder" tag="ol" class="list-group mb-3" :animation="150" handle=".handle">
        <li v-for="(publisher, index) in desiredDraftOrder" :key="publisher.publisherID" class="list-group-item">
          <font-awesome-icon icon="bars" size="lg" class="handle" />
          <span class="badge bg-secondary">{{ index + 1 }}</span>
          <span>{{ publisher.publisherName }} ({{ publisher.playerName }})</span>
        </li>
      </VueDraggable>
      <b-button variant="primary" class="w-100" :disabled="submit.isBusy" @click="setDraftOrder('Manual')">Confirm Draft Order</b-button>
    </section>

    <div ref="errors">
      <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true" class="mt-3">{{ submit.errorInfo }}</b-alert>
    </div>
  </responsiveModal>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapActions, mapState } from 'pinia';
import { VueDraggable } from 'vue-draggable-plus';

import { leagueManagerClient, type DraftOrderRequest, type PublisherViewModel } from '@/api/clients';
import { useLeagueStore } from '@/store/leagueStore';
import ResponsiveModal from '@/components/generic/responsiveModal.vue';
import { useRequest } from '@/composables/useRequest';

type AutomaticDraftOrderType = 'Random' | 'InverseStandings' | 'InverseProjectedPoints';

interface DraftOrderOption {
  type: AutomaticDraftOrderType;
  text: string;
}

interface EditDraftOrderFormData {
  settingManually: boolean;
  desiredDraftOrder: PublisherViewModel[];
}

export default defineComponent({
  setup() {
    return { submit: useRequest() };
  },
  components: {
    ResponsiveModal,
    VueDraggable
  },
  data(): EditDraftOrderFormData {
    return {
      settingManually: false,
      desiredDraftOrder: []
    };
  },
  computed: {
    ...mapState(useLeagueStore, ['requiredLeague', 'requiredLeagueYear', 'pendingDraft']),
    // What sets the order by itself, the recommended one first.
    automaticOptions(): DraftOrderOption[] {
      const isFirstDraft = (this.pendingDraft?.draftNumber ?? 1) === 1;
      const hasPreviousYear = this.requiredLeague.years.includes(this.requiredLeagueYear.year - 1);

      const options: DraftOrderOption[] = [];
      if (!isFirstDraft) {
        options.push({ type: 'InverseProjectedPoints', text: 'Inverse of Current Projected Points' });
      }
      if (hasPreviousYear) {
        options.push({ type: 'InverseStandings', text: "Inverse of Last Year's Results" });
      }
      options.push({ type: 'Random', text: 'Randomly' });
      return options;
    },
    recommendedOption(): DraftOrderOption {
      return this.automaticOptions[0];
    },
    otherOptions(): DraftOrderOption[] {
      return this.automaticOptions.slice(1);
    }
  },
  methods: {
    ...mapActions(useLeagueStore, ['notifyAction']),
    clearData(): void {
      this.settingManually = false;
      this.submit.reset();
    },
    async setManually(): Promise<void> {
      await this.getModal().slideForward(() => {
        this.submit.reset();
        this.desiredDraftOrder = [...this.requiredLeagueYear.publishers];
        this.settingManually = true;
      });
      (this.$refs.manualOrder as HTMLElement | undefined)?.focus();
    },
    async backToOptions(): Promise<void> {
      await this.getModal().slideBack(() => {
        this.submit.reset();
        this.settingManually = false;
      });
      document.getElementById('set-draft-order-manually')?.focus();
    },
    getModal(): InstanceType<typeof ResponsiveModal> {
      return this.$refs.modal as InstanceType<typeof ResponsiveModal>;
    },
    async setDraftOrder(draftOrderType: AutomaticDraftOrderType | 'Manual'): Promise<void> {
      if (!this.pendingDraft) {
        throw new Error("Can't set draft order if there is no pending draft.");
      }
      const request: DraftOrderRequest = {
        leagueID: this.requiredLeagueYear.leagueID,
        year: this.requiredLeagueYear.year,
        draftID: this.pendingDraft.draftID,
        draftOrderType: draftOrderType
      };
      if (draftOrderType === 'Manual') {
        request.manualPublisherDraftPositions = this.desiredDraftOrder.map((x) => x.publisherID);
      }

      const result = await this.submit.makeRequest(() => leagueManagerClient.setDraftOrder(request), 'Something went wrong when setting draft order.');
      if (!result.ok) {
        // With many publishers, the button is at the bottom of the screen and the error would be below it.
        await this.$nextTick();
        (this.$refs.errors as HTMLElement | undefined)?.scrollIntoView({ block: 'nearest' });
        return;
      }

      this.getModal().hide();
      await this.notifyAction('Draft order has been changed.');
    }
  }
});
</script>

<style scoped>
.order-options {
  display: flex;
  flex-direction: column;
  gap: 0.5rem;
}

.order-options p {
  margin-bottom: 0;
}

.manual-order:focus {
  outline: none;
}

.list-group-item {
  display: flex;
  align-items: center;
  gap: 0.75rem;
}

.handle {
  flex-shrink: 0;
  cursor: grab;
  touch-action: none;
}
</style>
