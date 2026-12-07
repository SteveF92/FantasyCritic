<template>
  <responsiveModal id="invitePlayers" title="Invite/Remove Players" size="lg" no-footer @show="initialize">
    <section aria-labelledby="conference-invite-links-heading">
      <h3 id="conference-invite-links-heading">Invite Links</h3>
      <p>To invite players to your conference, create a link, and send it to anyone you want to invite.</p>
      <b-alert v-if="load.errorInfo" variant="danger" :model-value="true">{{ load.errorInfo }}</b-alert>
      <loadingSpinner v-if="load.isBusy && !inviteLinks" />
      <template v-if="inviteLinks">
        <div v-for="(inviteLink, index) in inviteLinks" :key="inviteLink.inviteID" class="invite-link">
          <div class="input-group">
            <input type="text" class="form-control" :value="inviteLink.fullInviteLink" readonly :aria-label="`Invite Link ${index + 1}`" />
            <b-button variant="info" @click="copyInviteLink(inviteLink)">
              Copy
              <span class="visually-hidden">Invite Link {{ index + 1 }}</span>
            </b-button>
          </div>
          <b-button variant="danger" class="position-relative" :disabled="linksAreBusy" @click="deleteInviteLink(inviteLink)">
            Delete
            <span class="visually-hidden">Invite Link {{ index + 1 }}</span>
          </b-button>
        </div>
        <b-button v-if="inviteLinks.length < maximumInviteLinks" variant="primary" class="w-100" :disabled="linksAreBusy" @click="createInviteLink">Create Invite Link</b-button>
      </template>
      <b-alert v-if="changeLinks.errorInfo" variant="danger" :model-value="true" class="mt-3">{{ changeLinks.errorInfo }}</b-alert>
    </section>

    <section v-if="otherPlayers.length > 0" class="topic-break" aria-labelledby="conference-remove-players-heading">
      <h3 id="conference-remove-players-heading">Remove Players</h3>
      <div ref="removeErrors">
        <b-alert v-if="submitRemove.errorInfo" variant="danger" :model-value="true">{{ submitRemove.errorInfo }}</b-alert>
      </div>
      <div class="table-responsive">
        <table class="table table-bordered table-striped card-table">
          <thead>
            <tr class="bg-primary">
              <th scope="col">Username</th>
              <th scope="col">Leagues In</th>
              <th scope="col">Leagues Managing</th>
              <th scope="col">Action</th>
            </tr>
          </thead>
          <tbody>
            <tr v-for="player in otherPlayers" :key="player.userID">
              <td class="card-table-title">{{ player.displayName }}</td>
              <td data-label="Leagues In">{{ player.leaguesIn.length }}</td>
              <td data-label="Leagues Managing">{{ player.leaguesManaging.length }}</td>
              <td>
                <div class="button-row">
                  <b-button size="sm" variant="danger" class="position-relative" :disabled="submitRemove.isBusy" @click="removePlayer(player)">
                    Remove Player
                    <span class="visually-hidden">{{ player.displayName }}</span>
                  </b-button>
                </div>
              </td>
            </tr>
          </tbody>
        </table>
      </div>
    </section>
  </responsiveModal>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapActions, mapState } from 'pinia';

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
import LoadingSpinner from '@/components/generic/loadingSpinner.vue';
import ResponsiveModal from '@/components/generic/responsiveModal.vue';
import { useRequest } from '@/composables/useRequest';

// The server refuses a third.
const maximumInviteLinks = 2;

interface InvitePlayersData {
  // Null until they're loaded.
  inviteLinks: ConferenceInviteLinkViewModel[] | null;
}

export default defineComponent({
  components: {
    LoadingSpinner,
    ResponsiveModal
  },
  setup() {
    return { load: useRequest(), changeLinks: useRequest(), submitRemove: useRequest(), maximumInviteLinks };
  },
  computed: {
    ...mapState(useConferenceStore, ['requiredConference']),
    linksAreBusy(): boolean {
      return this.load.isBusy || this.changeLinks.isBusy;
    },
    // Players in a league too, though the server refuses to remove them: its answer tells the manager what to do first.
    otherPlayers(): ConferencePlayerViewModel[] {
      return this.requiredConference.players.filter((x) => !x.isConferenceManager);
    }
  },
  data(): InvitePlayersData {
    return {
      inviteLinks: null
    };
  },
  methods: {
    ...mapActions(useConferenceStore, ['refreshConferenceYear']),
    async initialize(): Promise<void> {
      this.inviteLinks = null;
      this.load.reset();
      this.changeLinks.reset();
      this.submitRemove.reset();
      await this.fetchInviteLinks();
    },
    async createInviteLink(): Promise<void> {
      const request: CreateConferenceInviteLinkRequest = {
        conferenceID: this.requiredConference.conferenceID
      };

      const result = await this.changeLinks.makeRequest(() => conferenceClient.createInviteLink(request), 'Something went wrong when creating the invite link.');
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

      const result = await this.changeLinks.makeRequest(() => conferenceClient.deleteInviteLink(request), 'Something went wrong when deleting the invite link.');
      if (result.ok) {
        await this.fetchInviteLinks();
      }
    },
    async fetchInviteLinks(): Promise<void> {
      const result = await this.load.makeRequest(() => conferenceClient.inviteLinks(this.requiredConference.conferenceID), 'Something went wrong when fetching the invite links.');
      if (result.ok) {
        this.inviteLinks = result.value;
      }
    },
    async removePlayer(player: ConferencePlayerViewModel): Promise<void> {
      const request: RemovePlayerFromConferenceRequest = {
        conferenceID: this.requiredConference.conferenceID,
        userID: player.userID
      };

      const result = await this.submitRemove.makeRequest(() => conferenceClient.removePlayerFromConference(request), 'Something went wrong when removing the player.');
      if (!result.ok) {
        // The error is above the table, which can be longer than the screen.
        await this.$nextTick();
        (this.$refs.removeErrors as HTMLElement | undefined)?.scrollIntoView({ block: 'nearest' });
        return;
      }

      await this.refreshConferenceYear();
    }
  }
});
</script>

<style scoped>
.invite-link {
  display: flex;
  gap: 0.5rem;
  margin-bottom: 0.5rem;
}
</style>
