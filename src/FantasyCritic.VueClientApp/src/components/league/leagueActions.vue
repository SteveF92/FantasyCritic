<template>
  <div>
    <div class="league-actions bg-secondary">
      <div v-if="userPublisher">
        <div class="publisher-section">
          <div v-if="userPublisher.publisherIcon && iconIsValid" class="publisher-icon">
            {{ userPublisher.publisherIcon }}
          </div>
          <div class="publisher-name-section">
            <h2 class="publisher-name">{{ userPublisher.publisherName }}</h2>
            <h5>{{ userPublisher.playerName }}</h5>
          </div>
        </div>
        <hr />
      </div>
      <div>
        <h4>Public Actions</h4>
        <ul class="actions-list">
          <li class="fake-link action">
            <router-link :to="{ name: 'leagueHistory', params: { leagueid: requiredLeague.leagueID, year: requiredLeagueYear.year } }">See League History</router-link>
          </li>
          <li v-b-modal="`leagueOptionsModal_${requiredLeague.leagueID}-${requiredLeagueYear.year}`" class="fake-link action">See League Options</li>
          <li v-b-modal="'eligibility-overrides-modal'" class="fake-link action">See Eligibility Overrides</li>
          <li v-b-modal="'tag-overrides-modal'" class="fake-link action">See Tag Overrides</li>
          <li v-if="requiredLeagueYear.drafts.length >= 2" v-b-modal="'draft-schedule-modal'" class="fake-link action">See Draft Schedule</li>
        </ul>
      </div>
      <div v-if="userPublisher">
        <h4>Player Actions</h4>
        <ul class="actions-list">
          <li>
            <strong>Publisher Details</strong>
            <ul class="actions-list">
              <li class="fake-link action">
                <router-link :to="{ name: 'publisher', params: { publisherid: userPublisher.publisherID } }">
                  <template v-if="requiredLeagueYear.settings.hasSpecialSlots && !yearIsFinished">My Publisher Details / Move Games</template>
                  <template v-else>My Publisher Details</template>
                </router-link>
              </li>
              <li v-b-modal="'change-publisher-name-form'" class="fake-link action">Change Publisher Name</li>
              <li v-if="isPlusUser" v-b-modal="'change-publisher-icon-form'" class="fake-link action">Change Publisher Icon</li>
              <li v-if="isPlusUser" v-b-modal="'change-publisher-slogan-form'" class="fake-link action">Change Publisher Slogan</li>
            </ul>
          </li>
          <template v-if="!yearIsFinished">
            <li v-if="hasPendingOrActiveDraft">
              <strong>Draft Actions</strong>
              <ul class="actions-list">
                <li v-show="activeDraft?.draftIsActive && !activeDraft?.draftingCounterPicks && userIsNextInDraft" v-b-modal="'player-draft-game-form'" class="fake-link action">Draft Game</li>
                <li v-show="activeDraft?.draftIsActive && activeDraft?.draftingCounterPicks && userIsNextInDraft" v-b-modal="'player-draft-counter-pick-form'" class="fake-link action">
                  Draft Counter Pick
                </li>
                <li v-b-modal="'edit-auto-draft-form'" class="fake-link action">Set Auto Draft</li>
              </ul>
            </li>
            <li>
              <strong>Game Actions</strong>
              <ul class="actions-list">
                <li v-b-modal="'gameQueueForm'" class="fake-link action">Watchlist</li>
                <li v-if="biddingAllowed" v-b-modal="'bid-game-form'" class="fake-link action">Make a Bid</li>
                <li v-if="biddingAllowed" v-b-modal="'bid-counter-pick-form'" class="fake-link action">Make a Counter Pick Bid</li>
                <li v-if="biddingAllowed" v-b-modal="'current-bids-form'" class="fake-link action">My Current Bids</li>
                <li v-if="tradesAllowed" v-b-modal="'propose-trade-form'" class="fake-link action">Propose a Trade</li>
                <li v-if="tradesAllowed" v-b-modal="'active-trades-modal'" class="fake-link action">Active Trades</li>
                <li v-if="dropsAllowed" v-b-modal="'drop-game-form'" class="fake-link action">Drop a Game</li>
                <li v-if="dropsAllowed && userPublisher.superDropsAvailable > 0" v-b-modal="'super-drop-game-form'" class="fake-link action">Use a Super Drop</li>
                <li v-if="dropsAllowed" v-b-modal="'current-drops-form'" class="fake-link action">My Pending Drops</li>
              </ul>
            </li>
          </template>
        </ul>
      </div>

      <div v-if="requiredLeague.isManager">
        <div v-if="activeDraft?.draftIsActive || activeDraft?.draftIsPaused">
          <h4>Draft Management</h4>
          <ul class="actions-list">
            <li v-show="!activeDraft?.draftingCounterPicks && activeDraft?.draftIsActive" v-b-modal="'manager-draft-game-form'" class="fake-link action">Draft Game for Next Player</li>
            <li v-show="activeDraft?.draftingCounterPicks && activeDraft?.draftIsActive" v-b-modal="'manager-draft-counter-pick-form'" class="fake-link action">Draft Game for Next Player</li>
            <li v-b-modal="'set-pause-modal'" class="fake-link action">
              <span v-show="activeDraft?.draftIsActive">Pause Draft</span>
              <span v-show="activeDraft?.draftIsPaused">Resume Draft</span>
            </li>
            <li v-b-modal="'reset-draft-modal'" class="fake-link action">Reset Draft</li>
            <li v-show="activeDraft?.draftIsPaused" v-b-modal="'undo-last-draft-action-modal'" class="fake-link action">Undo Last Drafted Game</li>
            <li v-show="!activeDraft?.draftIsPaused">
              Undo Last Drafted Game
              <br />
              <span class="action-note">(Pause Draft First)</span>
            </li>
            <li v-show="activeDraft?.draftIsPaused" v-b-modal="'skip-current-draft-pick-modal'" class="fake-link action">Skip Current Pick</li>
            <li v-show="!activeDraft?.draftIsPaused">
              Skip Current Pick
              <br />
              <span class="action-note">(Pause Draft First)</span>
            </li>
          </ul>
        </div>
        <h4>Manage League</h4>
        <ul class="actions-list">
          <li>
            <strong>League Management</strong>
            <ul class="actions-list">
              <li v-b-modal="'manager-message-modal'" class="fake-link action">Post new Message to League</li>
              <li v-b-modal="'change-league-options-form'" class="fake-link action">Change General League Options</li>
              <li v-if="!yearIsFinished" class="fake-link action">
                <router-link :to="{ name: 'editLeague', params: { leagueid: requiredLeague.leagueID, year: requiredLeagueYear.year } }">Change Year-Specific Options</router-link>
              </li>
              <li v-if="!yearIsFinished" class="fake-link action">
                <router-link :to="{ name: 'manageDrafts', params: { leagueid: requiredLeague.leagueID, year: requiredLeagueYear.year } }">Manage Drafts</router-link>
              </li>
              <li v-if="readyToSetDraftOrder" v-b-modal="'edit-draft-order-form'" class="fake-link action">Edit Draft Order</li>
              <li v-if="postDraftPlayable" v-b-modal="'special-auctions-modal'" class="fake-link action">Special Auctions</li>
              <li v-b-modal="'transfer-manager-modal'" class="fake-link action">Promote new League Manager</li>
              <li v-if="firstDraftFinished && yearIsFinished" v-b-modal="'under-review-modal'" class="fake-link action">
                {{ requiredLeagueYear.underReview ? 'Disable Editing Finished Year' : 'Enable Editing Finished Year' }}
              </li>
              <li v-b-modal="'add-new-league-year-form'" class="fake-link action">Start New Year</li>
            </ul>
          </li>
          <li>
            <strong>Player Management</strong>
            <ul class="actions-list">
              <li v-b-modal="'invite-player-form'" class="fake-link action">Invite a Player</li>
              <li v-if="!playStarted" v-b-modal="'manage-active-players-form'" class="fake-link action">Manage Active Players</li>
              <li v-if="!playStarted" v-b-modal="'create-publisher-for-user-form'" class="fake-link action">Create Publisher For User</li>
              <li v-if="hasPendingOrActiveDraft" v-b-modal="'manager-set-auto-draft-form'" class="fake-link action">Edit Player Auto Draft</li>
              <li v-if="!yearIsFinished" v-b-modal="'manager-edit-publishers-form'" class="fake-link action">Edit Publishers</li>
              <li v-if="postDraftEditable" v-b-modal="'manager-claim-game-form'" class="fake-link action">Add Publisher Game</li>
              <li v-if="postDraftEditable" v-b-modal="'remove-game-form'" class="fake-link action">Remove Publisher Game</li>
              <li v-if="!yearIsFinished && !draftIsActiveOrPaused" v-b-modal="'reassign-publisher-modal'" class="fake-link action">Reassign a Publisher</li>
              <li v-if="!yearIsFinished && !draftIsActiveOrPaused" v-b-modal="'disconnect-player-modal'" class="fake-link action">Disconnect a Player</li>
              <li v-if="!yearIsFinished && !draftIsActiveOrPaused && hasPublisherWithNoPlayer" v-b-modal="'remove-publisher-modal'" class="fake-link action">Remove a Publisher</li>
              <li v-b-modal="'remove-player-modal'" class="fake-link action">Remove a Player From the League</li>
            </ul>
          </li>
          <li v-if="!yearIsFinished || postDraftEditable">
            <strong>Override Actions</strong>
            <ul class="actions-list">
              <li v-if="postDraftEditable" v-b-modal="'manager-associate-game-form'" class="fake-link action">Associate Unlinked Game</li>
              <li v-if="postDraftEditable" v-b-modal="'manually-score-game-form'" class="fake-link action">Score a Game Manually</li>
              <li v-if="!yearIsFinished" v-b-modal="'manually-set-will-not-release-form'" class="fake-link action">Override "Will not Release"</li>
              <li v-if="!yearIsFinished" v-b-modal="'manage-eligibility-overrides-modal'" class="fake-link action">Override Game Eligibility</li>
              <li v-if="!yearIsFinished" v-b-modal="'manage-tag-overrides-modal'" class="fake-link action">Override Game Tags</li>
            </ul>
          </li>
        </ul>
      </div>
    </div>
    <div>
      <leagueOptionsModal
        :league="requiredLeague"
        :league-year-options="requiredLeagueYear.settings"
        :drafts="requiredLeagueYear.drafts"
        :super-drop-point-cutoff="requiredLeagueYear.superDropPointCutoff"
        :possible-league-options="possibleLeagueOptions"
        :supported-year="requiredSupportedYear"></leagueOptionsModal>
      <eligibilityOverridesModal></eligibilityOverridesModal>
      <tagOverridesModal></tagOverridesModal>
      <draftScheduleModal></draftScheduleModal>

      <template v-if="userPublisher">
        <playerDraftGameForm></playerDraftGameForm>
        <playerDraftCounterPickForm></playerDraftCounterPickForm>

        <bidGameForm modal-id="bid-game-form"></bidGameForm>
        <bidCounterPickForm></bidCounterPickForm>
        <currentBidsForm></currentBidsForm>

        <proposeTradeForm></proposeTradeForm>

        <dropGameForm></dropGameForm>
        <superDropGameForm></superDropGameForm>
        <currentDropsForm></currentDropsForm>
        <gameQueueForm></gameQueueForm>

        <changePublisherNameForm></changePublisherNameForm>
        <changePublisherIconForm></changePublisherIconForm>
        <changePublisherSloganForm></changePublisherSloganForm>
        <editAutoDraftForm></editAutoDraftForm>
      </template>

      <activeTradesModal></activeTradesModal>
      <addNewLeagueYearForm></addNewLeagueYearForm>
      <invitePlayerForm></invitePlayerForm>
      <manageActivePlayersForm></manageActivePlayersForm>
      <createPublisherForUserForm></createPublisherForUserForm>
      <editDraftOrderForm></editDraftOrderForm>
      <managerDraftGameForm></managerDraftGameForm>
      <managerDraftCounterPickForm></managerDraftCounterPickForm>
      <undoLastDraftActionModal></undoLastDraftActionModal>
      <skipCurrentDraftPickModal></skipCurrentDraftPickModal>
      <setPauseModal></setPauseModal>
      <resetDraftModal></resetDraftModal>
      <managerClaimGameForm></managerClaimGameForm>
      <managerAssociateGameForm></managerAssociateGameForm>
      <managerEditPublishersForm></managerEditPublishersForm>
      <managerSetAutoDraftForm></managerSetAutoDraftForm>
      <removeGameForm></removeGameForm>
      <manuallyScoreGameForm></manuallyScoreGameForm>
      <manuallySetWillNotReleaseForm></manuallySetWillNotReleaseForm>
      <changeLeagueOptionsForm></changeLeagueOptionsForm>
      <manageEligibilityOverridesModal></manageEligibilityOverridesModal>
      <manageTagOverridesModal></manageTagOverridesModal>
      <reassignPublisherModal></reassignPublisherModal>
      <disconnectPlayerModal></disconnectPlayerModal>
      <removePublisherModal></removePublisherModal>
      <removePlayerModal></removePlayerModal>
      <transferManagerModal></transferManagerModal>
      <managerMessageModal></managerMessageModal>
      <specialAuctionsModal></specialAuctionsModal>
      <underReviewModal></underReviewModal>
    </div>
  </div>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapState } from 'pinia';

import { publisherIconIsValid } from '@/globalFunctions';
import { useAuthStore } from '@/store/authStore';
import { useInterLeagueStore } from '@/store/interLeagueStore';
import { useLeagueStore } from '@/store/leagueStore';
import ActiveTradesModal from '@/components/league/modals/activeTradesModal.vue';
import AddNewLeagueYearForm from '@/components/league/modals/addNewLeagueYearForm.vue';
import BidCounterPickForm from '@/components/league/modals/bidCounterPickForm.vue';
import BidGameForm from '@/components/league/modals/bidGameForm.vue';
import ChangeLeagueOptionsForm from '@/components/league/modals/changeLeagueOptionsForm.vue';
import ChangePublisherIconForm from '@/components/league/modals/changePublisherIconForm.vue';
import ChangePublisherNameForm from '@/components/league/modals/changePublisherNameForm.vue';
import ChangePublisherSloganForm from '@/components/league/modals/changePublisherSloganForm.vue';
import CreatePublisherForUserForm from '@/components/league/modals/createPublisherForUserForm.vue';
import CurrentBidsForm from '@/components/league/modals/currentBidsForm.vue';
import CurrentDropsForm from '@/components/league/modals/currentDropsForm.vue';
import DisconnectPlayerModal from '@/components/league/modals/disconnectPlayerModal.vue';
import DraftScheduleModal from '@/components/league/modals/draftScheduleModal.vue';
import DropGameForm from '@/components/league/modals/dropGameForm.vue';
import EditAutoDraftForm from '@/components/league/modals/editAutoDraftForm.vue';
import EditDraftOrderForm from '@/components/league/modals/editDraftOrderForm.vue';
import EligibilityOverridesModal from '@/components/league/modals/eligibilityOverridesModal.vue';
import GameQueueForm from '@/components/league/modals/gameQueueForm.vue';
import InvitePlayerForm from '@/components/league/modals/invitePlayerForm.vue';
import ManageActivePlayersForm from '@/components/league/modals/manageActivePlayersForm.vue';
import ManageEligibilityOverridesModal from '@/components/league/modals/manageEligibilityOverridesModal.vue';
import ManagerAssociateGameForm from '@/components/league/modals/managerAssociateGameForm.vue';
import ManagerClaimGameForm from '@/components/league/modals/managerClaimGameForm.vue';
import ManagerDraftCounterPickForm from '@/components/league/modals/managerDraftCounterPickForm.vue';
import ManagerDraftGameForm from '@/components/league/modals/managerDraftGameForm.vue';
import ManagerEditPublishersForm from '@/components/league/modals/managerEditPublishersForm.vue';
import ManagerMessageModal from '@/components/league/modals/managerMessageModal.vue';
import ManagerSetAutoDraftForm from '@/components/league/modals/managerSetAutoDraftForm.vue';
import ManageTagOverridesModal from '@/components/league/modals/manageTagOverridesModal.vue';
import ManuallyScoreGameForm from '@/components/league/modals/manuallyScoreGameForm.vue';
import ManuallySetWillNotReleaseForm from '@/components/league/modals/manuallySetWillNotReleaseForm.vue';
import PlayerDraftCounterPickForm from '@/components/league/modals/playerDraftCounterPickForm.vue';
import PlayerDraftGameForm from '@/components/league/modals/playerDraftGameForm.vue';
import ProposeTradeForm from '@/components/league/modals/proposeTradeForm.vue';
import ReassignPublisherModal from '@/components/league/modals/reassignPublisherModal.vue';
import RemoveGameForm from '@/components/league/modals/removeGameForm.vue';
import RemovePlayerModal from '@/components/league/modals/removePlayerModal.vue';
import RemovePublisherModal from '@/components/league/modals/removePublisherModal.vue';
import ResetDraftModal from '@/components/league/modals/resetDraftModal.vue';
import SetPauseModal from '@/components/league/modals/setPauseModal.vue';
import SkipCurrentDraftPickModal from '@/components/league/modals/skipCurrentDraftPickModal.vue';
import SpecialAuctionsModal from '@/components/league/modals/specialAuctionsModal.vue';
import SuperDropGameForm from '@/components/league/modals/superDropGameForm.vue';
import TagOverridesModal from '@/components/league/modals/tagOverridesModal.vue';
import TransferManagerModal from '@/components/league/modals/transferManagerModal.vue';
import UnderReviewModal from '@/components/league/modals/underReviewModal.vue';
import UndoLastDraftActionModal from '@/components/league/modals/undoLastDraftActionModal.vue';
import LeagueOptionsModal from '@/components/leagueSettings/modals/leagueOptionsModal.vue';

export default defineComponent({
  components: {
    BidGameForm,
    BidCounterPickForm,
    CurrentBidsForm,
    GameQueueForm,
    DropGameForm,
    SuperDropGameForm,
    CurrentDropsForm,
    EligibilityOverridesModal,
    TagOverridesModal,
    ChangePublisherNameForm,
    ChangePublisherIconForm,
    ChangePublisherSloganForm,
    PlayerDraftGameForm,
    PlayerDraftCounterPickForm,
    EditAutoDraftForm,
    ManageActivePlayersForm,
    ManagerAssociateGameForm,
    ManagerClaimGameForm,
    ManagerDraftCounterPickForm,
    ManagerDraftGameForm,
    ManagerSetAutoDraftForm,
    ManagerEditPublishersForm,
    InvitePlayerForm,
    RemoveGameForm,
    ManuallyScoreGameForm,
    ManuallySetWillNotReleaseForm,
    ChangeLeagueOptionsForm,
    EditDraftOrderForm,
    SetPauseModal,
    ResetDraftModal,
    UndoLastDraftActionModal,
    SkipCurrentDraftPickModal,
    AddNewLeagueYearForm,
    LeagueOptionsModal,
    ManageEligibilityOverridesModal,
    ManageTagOverridesModal,
    ReassignPublisherModal,
    DisconnectPlayerModal,
    RemovePublisherModal,
    RemovePlayerModal,
    ManagerMessageModal,
    TransferManagerModal,
    CreatePublisherForUserForm,
    ProposeTradeForm,
    ActiveTradesModal,
    SpecialAuctionsModal,
    UnderReviewModal,
    DraftScheduleModal
  },
  computed: {
    ...mapState(useAuthStore, ['isPlusUser']),
    ...mapState(useInterLeagueStore, ['possibleLeagueOptions']),
    ...mapState(useLeagueStore, [
      'requiredLeague',
      'requiredLeagueYear',
      'requiredSupportedYear',
      'userPublisher',
      'publishers',
      'activeDraft',
      'userIsNextInDraft',
      'playStarted',
      'readyToSetDraftOrder',
      'firstDraftFinished',
      'hasPendingOrActiveDraft',
      'draftIsActiveOrPaused',
      'biddingAllowed',
      'tradesAllowed',
      'dropsAllowed',
      'yearIsFinished',
      'postDraftPlayable',
      'postDraftEditable'
    ]),
    iconIsValid(): boolean {
      return publisherIconIsValid(this.userPublisher?.publisherIcon);
    },
    hasPublisherWithNoPlayer(): boolean {
      return (this.publishers ?? []).some((x) => !x.userID);
    }
  }
});
</script>

<style scoped>
.league-actions {
  border: 2px;
  border-color: #d6993a;
  border-style: solid;
  padding-left: 5px;
  padding-right: 5px;
}

.publisher-name {
  word-break: break-word;
}

.publisher-section {
  text-align: center;
  margin-top: 5px;
  padding: 5px;
}

.publisher-icon {
  font-size: 75px;
  padding: 5px;
}

.publisher-name-section {
  margin-top: 10px;
  margin-left: 10px;
}

.actions-list {
  list-style: square;
  padding-left: 20px;
}

.action-note {
  padding-left: 15px;
}
</style>
