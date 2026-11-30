<template>
  <div>
    <b-dropdown id="conference-manager-actions" text="Manager Actions" class="btn-group m-md-2">
      <b-dropdown-item v-b-modal="'invitePlayers'">Invite/Remove Players</b-dropdown-item>
      <b-dropdown-item v-b-modal="'addLeagueToConference'">Add League to Conference</b-dropdown-item>
      <b-dropdown-item v-b-modal="'assignPlayers'">Assign Players to Leagues / Lock In Leagues</b-dropdown-item>
      <b-dropdown-item v-b-modal="'conferenceManagerMessageForm'">Post New Manager Message</b-dropdown-item>
      <b-dropdown-divider></b-dropdown-divider>
      <b-dropdown-item v-b-modal="'addNewConferenceYear'">Add New Conference Year</b-dropdown-item>
      <b-dropdown-item v-b-modal="'renewLeagueForNewYear'">Renew A League for New Year</b-dropdown-item>
      <b-dropdown-item v-b-modal="'manageActivePlayers'">Manage Active Players</b-dropdown-item>
      <b-dropdown-divider></b-dropdown-divider>
      <b-dropdown-item v-b-modal="'editConferenceSettings'">Edit Conference Settings</b-dropdown-item>
      <b-dropdown-item v-b-modal="'promoteNewConferenceManager'">Promote New Conference Manager</b-dropdown-item>
      <b-dropdown-item v-b-modal="'reassignLeagueManager'">Reassign League Managers</b-dropdown-item>
    </b-dropdown>
    <div>
      <AddLeagueToConference></AddLeagueToConference>
      <AssignPlayers></AssignPlayers>
      <ConferenceManagerMessageModal></ConferenceManagerMessageModal>
      <EditConferenceSettings></EditConferenceSettings>
      <InvitePlayers></InvitePlayers>
      <PromoteNewConferenceManager></PromoteNewConferenceManager>
      <ReassignLeagueManager></ReassignLeagueManager>

      <AddNewConferenceYear></AddNewConferenceYear>
      <RenewLeagueForNewYear></RenewLeagueForNewYear>
      <ManageActivePlayers></ManageActivePlayers>
    </div>
  </div>
</template>

<script lang="ts">
import { defineComponent } from 'vue';

import AddLeagueToConference from '@/components/conference/modals/addLeagueToConference.vue';
import AddNewConferenceYear from '@/components/conference/modals/addNewConferenceYear.vue';
import AssignPlayers from '@/components/conference/modals/assignPlayers.vue';
import ConferenceManagerMessageModal from '@/components/conference/modals/conferenceManagerMessageModal.vue';
import EditConferenceSettings from '@/components/conference/modals/editConferenceSettings.vue';
import InvitePlayers from '@/components/conference/modals/invitePlayers.vue';
import ManageActivePlayers from '@/components/conference/modals/manageActivePlayers.vue';
import PromoteNewConferenceManager from '@/components/conference/modals/promoteNewConferenceManager.vue';
import ReassignLeagueManager from '@/components/conference/modals/reassignLeagueManager.vue';
import RenewLeagueForNewYear from '@/components/conference/modals/renewLeagueForNewYear.vue';

export default defineComponent({
  components: {
    AddLeagueToConference,
    AssignPlayers,
    ConferenceManagerMessageModal,
    EditConferenceSettings,
    InvitePlayers,
    PromoteNewConferenceManager,
    ReassignLeagueManager,
    AddNewConferenceYear,
    RenewLeagueForNewYear,
    ManageActivePlayers
  }
});
</script>
