<template>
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
  <activeTradesModal></activeTradesModal>
  <!-- Not only while there's no publisher, or creating one would cut off the modal as it closes. -->
  <createPublisherForm></createPublisherForm>
  <!-- Not only for the manager, for the same reason: using it makes someone else the manager. -->
  <transferManagerModal></transferManagerModal>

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

  <template v-if="requiredLeague.isManager">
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
    <managerMessageModal></managerMessageModal>
    <specialAuctionsModal></specialAuctionsModal>
    <underReviewModal></underReviewModal>
  </template>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapState } from 'pinia';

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
import CreatePublisherForm from '@/components/league/modals/createPublisherForm.vue';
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
    ActiveTradesModal,
    AddNewLeagueYearForm,
    BidCounterPickForm,
    BidGameForm,
    ChangeLeagueOptionsForm,
    ChangePublisherIconForm,
    ChangePublisherNameForm,
    ChangePublisherSloganForm,
    CreatePublisherForm,
    CreatePublisherForUserForm,
    CurrentBidsForm,
    CurrentDropsForm,
    DisconnectPlayerModal,
    DraftScheduleModal,
    DropGameForm,
    EditAutoDraftForm,
    EditDraftOrderForm,
    EligibilityOverridesModal,
    GameQueueForm,
    InvitePlayerForm,
    ManageActivePlayersForm,
    ManageEligibilityOverridesModal,
    ManagerAssociateGameForm,
    ManagerClaimGameForm,
    ManagerDraftCounterPickForm,
    ManagerDraftGameForm,
    ManagerEditPublishersForm,
    ManagerMessageModal,
    ManagerSetAutoDraftForm,
    ManageTagOverridesModal,
    ManuallyScoreGameForm,
    ManuallySetWillNotReleaseForm,
    PlayerDraftCounterPickForm,
    PlayerDraftGameForm,
    ProposeTradeForm,
    ReassignPublisherModal,
    RemoveGameForm,
    RemovePlayerModal,
    RemovePublisherModal,
    ResetDraftModal,
    SetPauseModal,
    SkipCurrentDraftPickModal,
    SpecialAuctionsModal,
    SuperDropGameForm,
    TagOverridesModal,
    TransferManagerModal,
    UnderReviewModal,
    UndoLastDraftActionModal,
    LeagueOptionsModal
  },
  computed: {
    ...mapState(useInterLeagueStore, ['possibleLeagueOptions']),
    ...mapState(useLeagueStore, ['requiredLeague', 'requiredLeagueYear', 'requiredSupportedYear', 'userPublisher'])
  }
});
</script>
