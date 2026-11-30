<template>
  <b-modal id="invitePlayers" ref="invitePlayersRef" title="Invite/Remove Players" no-footer size="lg" @show="initialize">
    <b-alert v-if="load.errorInfo" variant="danger" :model-value="true">{{ load.errorInfo }}</b-alert>
    <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true">{{ submit.errorInfo }}</b-alert>
    <div>
      <h3 class="text-black">Invite Links</h3>
      <label class="form-label">To invite players to your conference, create a link, and send it to anyone you want to invite.</label>
      <div v-for="inviteLink in inviteLinks" :key="inviteLink.inviteID" class="invite-link">
        <input type="text" class="form-control input" :value="inviteLink.fullInviteLink" readonly aria-label="Invite link" />
        <b-button variant="info" size="sm" @click="copyInviteLink(inviteLink)">Copy</b-button>
        <b-button variant="danger" size="sm" :disabled="submit.isBusy" @click="deleteInviteLink(inviteLink)">Delete</b-button>
      </div>
      <br />
      <b-button variant="primary" size="sm" :disabled="submit.isBusy" @click="createInviteLink()">Create Invite Link</b-button>
    </div>
    <hr />
    <h3 class="text-black">Remove Players</h3>
    <div>
      <b-table :items="requiredConference.players" :fields="conferencePlayerFields" bordered small responsive striped>
        <template #cell(removePlayer)="data">
          <b-button size="sm" variant="danger" :disabled="submit.isBusy" @click="removePlayer(data.item.userID)">Remove Player</b-button>
        </template>
      </b-table>
    </div>
  </b-modal>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapActions, mapState } from 'pinia';
import type { TableField } from 'bootstrap-vue-next';

import {
  conferenceClient,
  type ConferenceInviteLinkViewModel,
  type ConferencePlayerViewModel,
  type CreateConferenceInviteLinkRequest,
  type DeleteConferenceInviteLinkRequest,
  type RemovePlayerFromConferenceRequest
} from '@/api/clients';
import { useConferenceStore } from '@/store/conferenceStore';
import { makeToast } from '@/utilities/toast';
import { useRequest } from '@/composables/useRequest';

interface InvitePlayersData {
  inviteLinks: ConferenceInviteLinkViewModel[];
}

export default defineComponent({
  setup() {
    const conferencePlayerFields: TableField<ConferencePlayerViewModel>[] = [
      { key: 'displayName', label: 'Username', thClass: 'bg-primary' },
      { key: 'leaguesIn.length', accessor: (player) => player.leaguesIn.length, label: 'Leagues In', thClass: 'bg-primary' },
      { key: 'leaguesManaging.length', accessor: (player) => player.leaguesManaging.length, label: 'Leagues Managing', thClass: 'bg-primary' },
      { key: 'removePlayer', label: '', thClass: 'bg-primary' }
    ];
    return { conferencePlayerFields, load: useRequest(), submit: useRequest() };
  },
  computed: {
    ...mapState(useConferenceStore, ['requiredConference'])
  },
  data(): InvitePlayersData {
    return {
      inviteLinks: []
    };
  },
  methods: {
    ...mapActions(useConferenceStore, ['refreshConferenceYear']),
    async initialize(): Promise<void> {
      this.inviteLinks = [];
      this.load.reset();
      this.submit.reset();
      await this.fetchInviteLinks();
    },
    async createInviteLink(): Promise<void> {
      const request: CreateConferenceInviteLinkRequest = {
        conferenceID: this.requiredConference.conferenceID
      };

      const result = await this.submit.makeRequest(() => conferenceClient.createInviteLink(request), 'Something went wrong when creating the invite link.');
      if (result.ok) {
        await this.fetchInviteLinks();
      }
    },
    async copyInviteLink(inviteLink: ConferenceInviteLinkViewModel): Promise<void> {
      await navigator.clipboard.writeText(inviteLink.fullInviteLink);
      makeToast('Invite Link copied to clipboard.');
    },
    async deleteInviteLink(inviteLink: ConferenceInviteLinkViewModel): Promise<void> {
      const request: DeleteConferenceInviteLinkRequest = {
        conferenceID: this.requiredConference.conferenceID,
        inviteID: inviteLink.inviteID
      };

      const result = await this.submit.makeRequest(() => conferenceClient.deleteInviteLink(request), 'Something went wrong when deleting the invite link.');
      if (result.ok) {
        await this.fetchInviteLinks();
      }
    },
    async fetchInviteLinks(): Promise<void> {
      const result = await this.load.makeRequest(() => conferenceClient.inviteLinks(this.requiredConference.conferenceID), 'Failed to load the invite links.');
      if (result.ok) {
        this.inviteLinks = result.value;
      }
    },
    async removePlayer(userID: string): Promise<void> {
      const request: RemovePlayerFromConferenceRequest = {
        conferenceID: this.requiredConference.conferenceID,
        userID
      };

      const result = await this.submit.makeRequest(() => conferenceClient.removePlayerFromConference(request), 'Something went wrong when removing the player.');
      if (result.ok) {
        await this.refreshConferenceYear();
      }
    }
  }
});
</script>

<style scoped>
.invite-link {
  display: flex;
}
</style>
