<template>
  <responsiveModal id="current-bids-form" ref="modal" v-slot="{ isFullScreen }" size="lg" title="Pending Bids" no-footer :on-back="onBack" @show="initialize">
    <div v-show="!bidBeingEdited">
      <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true">{{ submit.errorInfo }}</b-alert>
      <div v-if="currentBids.length === 0" class="alert alert-info">You do not have any pending bids.</div>

      <template v-else>
        <div v-if="currentBids.length > 1" class="priority-row">
          <p class="mb-0 drag-hint" v-if="settingPriority">
            <font-awesome-icon icon="bars" />
            Drag and drop to change order.
          </p>
          <b-form-checkbox v-model="settingPriority" class="ms-auto text-nowrap">Change Priorities</b-form-checkbox>
        </div>

        <div class="table-responsive">
          <table class="table table-bordered card-table">
            <thead>
              <tr class="bg-primary">
                <th scope="col">Game</th>
                <th scope="col">Bid Amount</th>
                <th scope="col">Priority</th>
                <th scope="col">Conditional Drop</th>
                <th scope="col">Counter Pick Bid?</th>
                <th v-if="requiredLeagueYear.settings.hasSpecialSlots" scope="col">Fail if no eligible slot?</th>
                <th v-if="!settingPriority" scope="col">Action</th>
              </tr>
            </thead>
            <VueDraggable v-model="bidsInOrder" tag="tbody" handle=".handle" :disabled="!settingPriority">
              <tr v-for="(bid, index) in bidsInOrder" :key="bid.bidID">
                <td class="card-table-title">
                  <div class="bid-game">
                    <font-awesome-icon v-if="settingPriority" icon="bars" size="lg" class="handle" />
                    <masterGamePopover :master-game="bid.masterGame"></masterGamePopover>
                  </div>
                </td>
                <td data-label="Bid Amount">{{ formatCurrency(bid.bidAmount, 0) }}</td>
                <td data-label="Priority">{{ index + 1 }}</td>
                <td data-label="Conditional Drop" :class="detailClass">{{ bid.conditionalDropPublisherGame?.gameName ?? 'None' }}</td>
                <td data-label="Counter Pick Bid?" :class="detailClass">{{ formatYesNo(bid.counterPick) }}</td>
                <td v-if="requiredLeagueYear.settings.hasSpecialSlots" data-label="Fail if no eligible slot?" :class="detailClass">{{ formatYesNo(!bid.allowIneligibleSlot) }}</td>
                <td v-if="!settingPriority">
                  <div class="button-row bid-actions">
                    <b-button :id="editButtonID(bid)" variant="info" size="sm" class="position-relative" :disabled="submit.isBusy" @click="startEditingBid(bid)">
                      Edit
                      <span class="visually-hidden">{{ bid.masterGame.gameName }}</span>
                    </b-button>
                    <b-button variant="danger" size="sm" class="position-relative" :disabled="submit.isBusy" @click="confirmCancelBid(bid)">
                      Cancel
                      <span class="visually-hidden">{{ bid.masterGame.gameName }}</span>
                    </b-button>
                  </div>
                </td>
              </tr>
            </VueDraggable>
          </table>
        </div>

        <b-button v-if="settingPriority" variant="primary" class="w-100" :disabled="submit.isBusy" @click="setBidPriorityOrder">Set Priority Order</b-button>
      </template>
    </div>

    <section v-if="bidBeingEdited" ref="editedBid" tabindex="-1" aria-label="Edit Bid" class="edited-bid">
      <b-button v-if="!isFullScreen" variant="secondary" class="mb-3" @click="backToBids">Go Back</b-button>
      <masterGameSummary :master-game="bidBeingEdited.masterGame"></masterGameSummary>

      <form class="topic-break" @submit.prevent="editBid">
        <div class="mb-3">
          <label for="editBidAmount" class="form-label">Bid Amount (Remaining: {{ formatCurrency(requiredUserPublisher.budget, 0) }})</label>
          <ValidationField v-slot="{ errors }" :model-value="bidAmount" name="bidAmount" label="Bid Amount" :rules="bidAmountRules" validate-on-mount>
            <input id="editBidAmount" v-model.number="bidAmount" type="number" class="form-control" aria-describedby="editBidAmount-error" />
            <span id="editBidAmount-error" class="text-danger">{{ errors[0] }}</span>
          </ValidationField>
        </div>

        <template v-if="!bidBeingEdited.counterPick">
          <div class="mb-3">
            <label for="editBidConditionalDrop" class="form-label">Conditional Drop</label>
            <b-form-select id="editBidConditionalDrop" v-model="conditionalDropID">
              <option :value="null">None</option>
              <option v-for="publisherGame in droppableGames" :key="publisherGame.publisherGameID" :value="publisherGame.publisherGameID">
                {{ publisherGame.gameName }}
              </option>
            </b-form-select>
          </div>
          <b-alert v-if="!hasBidSlotAcquisitionPath" variant="warning" :model-value="true">
            You have no open roster spots. Add a conditional drop to this bid or place a pending drop request before saving.
          </b-alert>

          <div v-if="requiredLeagueYear.settings.hasSpecialSlots" class="form-check mb-3">
            <input id="editBidAllowIneligibleSlot" v-model="allowIneligibleSlot" class="form-check-input" type="checkbox" />
            <label for="editBidAllowIneligibleSlot" class="form-check-label">
              Allow bid to succeed even if there are no slots this game is eligible in.
              <font-awesome-icon v-b-popover.hover.focus="allowIneligibleText" icon="info-circle" />
            </label>
          </div>
        </template>

        <b-button type="submit" variant="primary" class="w-100" :disabled="!canEditBid">Edit Bid</b-button>
      </form>

      <b-alert v-if="edit.errorInfo" variant="danger" :model-value="true" class="mt-3">{{ edit.errorInfo }}</b-alert>
      <b-alert v-if="editBidResult" variant="danger" :model-value="true" class="mt-3">
        <p class="fs-5 mb-2">Error!</p>
        <ul class="mb-0">
          <li v-for="error in editBidResult.errors" :key="error">{{ error }}</li>
        </ul>
      </b-alert>
    </section>

    <b-modal id="confirm-cancel-bid-modal" v-model="confirmingCancel" aria-labelledby="confirm-cancel-bid-question" @ok="cancelBid">
      <!-- prettier-ignore -->
      <p id="confirm-cancel-bid-question">
        Are you sure you want to cancel your bid for
        <strong>{{ bidToCancel?.masterGame.gameName }}</strong>?
      </p>
    </b-modal>
  </responsiveModal>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapActions, mapState } from 'pinia';
import { VueDraggable } from 'vue-draggable-plus';

import {
  leagueClient,
  type BidPriorityOrderRequest,
  type PickupBidDeleteRequest,
  type PickupBidEditRequest,
  type PickupBidResultViewModel,
  type PickupBidViewModel,
  type PublisherGameViewModel
} from '@/api/clients';
import { useLeagueStore } from '@/store/leagueStore';
import type { PopoverContent } from '@/types/vueTypes';
import { formatCurrency, formatYesNo } from '@/utilities/formatters';
import ResponsiveModal from '@/components/generic/responsiveModal.vue';
import MasterGamePopover from '@/components/shared/masterGamePopover.vue';
import MasterGameSummary from '@/components/shared/masterGameSummary.vue';
import type { ModalBackHandler } from '@/composables/useModalBack';
import { useRequest } from '@/composables/useRequest';
import { useValidationForm } from '@/validation';

interface CurrentBidsFormData {
  settingPriority: boolean;
  desiredBidPriorities: PickupBidViewModel[];
  bidBeingEdited: PickupBidViewModel | null;
  bidAmount: number | '';
  conditionalDropID: string | null;
  allowIneligibleSlot: boolean;
  editBidResult: PickupBidResultViewModel | null;
  bidToCancel: PickupBidViewModel | null;
  confirmingCancel: boolean;
}

export default defineComponent({
  setup() {
    const allowIneligibleText: PopoverContent = {
      title: 'What does this mean?',
      body:
        'If you do not check this box, if you win the bidding for this game but do not have a slot open that this game is eligible in, then the bid will fail. ' +
        'If you check this box, then the bid would succeed, but the game will land in an ineligible slot.'
    };

    const { meta: formMeta } = useValidationForm();
    // submit is for the list's changes: the priorities and cancelling.
    return { allowIneligibleText, formMeta, submit: useRequest(), edit: useRequest() };
  },
  components: {
    VueDraggable,
    MasterGamePopover,
    MasterGameSummary,
    ResponsiveModal
  },
  data(): CurrentBidsFormData {
    return {
      settingPriority: false,
      desiredBidPriorities: [],
      bidBeingEdited: null,
      bidAmount: 0,
      conditionalDropID: null,
      allowIneligibleSlot: false,
      editBidResult: null,
      bidToCancel: null,
      confirmingCancel: false
    };
  },
  computed: {
    ...mapState(useLeagueStore, ['requiredLeagueYear', 'requiredUserPublisher', 'currentBids', 'currentDrops']),
    bidsInOrder: {
      get(): PickupBidViewModel[] {
        return this.settingPriority ? this.desiredBidPriorities : this.currentBids;
      },
      set(bids: PickupBidViewModel[]) {
        this.desiredBidPriorities = bids;
      }
    },
    // Left out of the cards on a phone while they're put in order, so they're short enough to drag.
    detailClass(): string | undefined {
      return this.settingPriority ? 'd-none d-md-table-cell' : undefined;
    },
    // What Back does on a phone, besides closing the modal.
    onBack(): ModalBackHandler | null {
      if (this.confirmingCancel) {
        return this.closeCancelConfirmation;
      }
      return this.bidBeingEdited ? this.backToBids : null;
    },
    droppableGames(): PublisherGameViewModel[] {
      return this.requiredUserPublisher.games.filter((x) => !x.counterPick);
    },
    bidAmountRules(): string {
      return `required|integer|min_value:${this.requiredLeagueYear.settings.minimumBidAmount}|max_value:${this.requiredUserPublisher.budget}`;
    },
    canEditBid(): boolean {
      return this.formMeta.valid && this.hasBidSlotAcquisitionPath && !this.edit.isBusy;
    },
    hasBidSlotAcquisitionPath(): boolean {
      if (this.bidBeingEdited?.counterPick) {
        return true;
      }
      if (this.droppableGames.length < this.requiredLeagueYear.settings.standardGames) {
        return true;
      }
      if (this.conditionalDropID) {
        return true;
      }
      return this.currentDrops.length > 0;
    }
  },
  watch: {
    settingPriority() {
      this.desiredBidPriorities = [...this.currentBids];
    }
  },
  methods: {
    ...mapActions(useLeagueStore, ['notifyAction']),
    formatCurrency,
    formatYesNo,
    initialize(): void {
      this.submit.reset();
      this.settingPriority = false;
      this.bidBeingEdited = null;
      this.bidToCancel = null;
    },
    async setBidPriorityOrder(): Promise<void> {
      const request: BidPriorityOrderRequest = {
        publisherID: this.requiredUserPublisher.publisherID,
        bidPriorities: this.desiredBidPriorities.map((x) => x.bidID)
      };

      const result = await this.submit.makeRequest(() => leagueClient.setBidPriorities(request), 'Failed to change bid priorities.');
      if (result.ok) {
        await this.notifyAction('Bid priority has been changed.');
        this.settingPriority = false;
      }
    },
    async startEditingBid(bid: PickupBidViewModel): Promise<void> {
      await this.getModal().slideForward(() => {
        this.submit.reset();
        this.edit.reset();
        this.editBidResult = null;
        this.bidAmount = bid.bidAmount;
        this.conditionalDropID = bid.conditionalDropPublisherGame?.publisherGameID ?? null;
        this.allowIneligibleSlot = bid.allowIneligibleSlot;
        this.bidBeingEdited = bid;
      });
      (this.$refs.editedBid as HTMLElement | undefined)?.focus();
    },
    async backToBids(): Promise<void> {
      const bid = this.bidBeingEdited;
      if (!bid) {
        return;
      }

      await this.getModal().slideBack(() => {
        this.bidBeingEdited = null;
      });
      document.getElementById(this.editButtonID(bid))?.focus();
    },
    getModal(): InstanceType<typeof ResponsiveModal> {
      return this.$refs.modal as InstanceType<typeof ResponsiveModal>;
    },
    editButtonID(bid: PickupBidViewModel): string {
      return `edit-bid-${bid.bidID}`;
    },
    async editBid(): Promise<void> {
      const bid = this.bidBeingEdited;
      const bidAmount = this.bidAmount;
      if (!bid || bidAmount === '' || !this.canEditBid) {
        return;
      }

      const request: PickupBidEditRequest = {
        bidID: bid.bidID,
        publisherID: this.requiredUserPublisher.publisherID,
        bidAmount,
        allowIneligibleSlot: this.allowIneligibleSlot,
        conditionalDropPublisherGameID: this.conditionalDropID ?? undefined
      };

      this.editBidResult = null;
      const result = await this.edit.makeRequest(() => leagueClient.editPickupBid(request), 'Failed to edit bid.');
      if (!result.ok) {
        return;
      }

      if (!result.value.success) {
        this.editBidResult = result.value;
        return;
      }

      await this.backToBids();
      await this.notifyAction(`Bid for ${bid.masterGame.gameName} for $${bidAmount} was updated.`);
    },
    confirmCancelBid(bid: PickupBidViewModel): void {
      this.bidToCancel = bid;
      this.confirmingCancel = true;
    },
    closeCancelConfirmation(): void {
      this.confirmingCancel = false;
    },
    async cancelBid(): Promise<void> {
      const bid = this.bidToCancel;
      if (!bid) {
        return;
      }

      const request: PickupBidDeleteRequest = {
        bidID: bid.bidID,
        publisherID: this.requiredUserPublisher.publisherID
      };

      const result = await this.submit.makeRequest(() => leagueClient.deletePickupBid(request), 'Failed to cancel bid.');
      if (result.ok) {
        await this.notifyAction(`Bid for ${bid.masterGame.gameName} for $${bid.bidAmount} was canceled.`);
      }
    }
  }
});
</script>

<style scoped>
.priority-row {
  display: flex;
  align-items: center;
  gap: 0.5rem;
  margin-bottom: 0.5rem;
}

.bid-game {
  display: flex;
  align-items: center;
  gap: 0.5rem;
}

.handle {
  flex-shrink: 0;
  margin-right: 0;
  cursor: grab;
  touch-action: none;
}

/* Side by side in a table's narrow cell, and sharing a card's width. */
.bid-actions {
  flex-wrap: nowrap;
}

@media (max-width: 767.98px) {
  .bid-actions {
    width: 100%;
  }

  .bid-actions .btn {
    flex: 1 1 0;
    padding: 0.5rem;
  }
}

.edited-bid:focus {
  outline: none;
}
</style>
