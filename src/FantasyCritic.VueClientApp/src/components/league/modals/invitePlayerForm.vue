<template>
  <responsiveModal id="invite-player-form" ref="modal" title="Invite a Player" no-footer @show="initialize">
    <div v-if="playStarted" class="alert alert-warning">
      This year has already been started. Any players invited now will be marked as "inactive". The only reason to do this is if you intend to use the "Reassign Publisher" option.
    </div>
    <section v-else aria-labelledby="invite-links-heading">
      <h3 id="invite-links-heading">Invite Links</h3>
      <p>This is the easiest way to invite players. Just send one link to anyone you want to invite.</p>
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

    <section :class="{ 'topic-break': !playStarted }" aria-labelledby="invite-single-player-heading">
      <h3 id="invite-single-player-heading">Invite Single Player</h3>
      <form novalidate @submit.prevent="invitePlayer">
        <b-form-radio-group
          v-model="inviteBy"
          :options="inviteByOptions"
          :disabled="submit.isBusy"
          buttons
          button-variant="outline-primary"
          size="sm"
          class="mb-3"
          aria-labelledby="invite-single-player-heading" />

        <div v-if="inviteBy === 'email'" class="mb-3">
          <label for="inviteEmail" class="form-label">Email Address</label>
          <ValidationField v-slot="{ errors }" :model-value="inviteEmail" name="inviteEmail" label="Email Address" rules="required|email">
            <input id="inviteEmail" v-model="inviteEmail" type="email" class="form-control" aria-describedby="inviteEmail-error" />
            <span id="inviteEmail-error" class="text-danger">{{ errors[0] }}</span>
          </ValidationField>
        </div>
        <template v-else>
          <div class="mb-3">
            <label for="inviteDisplayName" class="form-label">Display Name</label>
            <ValidationField v-slot="{ errors }" :model-value="inviteDisplayName" name="inviteDisplayName" label="Display Name" rules="required">
              <input id="inviteDisplayName" v-model="inviteDisplayName" type="text" class="form-control" aria-describedby="inviteDisplayName-error" />
              <span id="inviteDisplayName-error" class="text-danger">{{ errors[0] }}</span>
            </ValidationField>
          </div>
          <div class="mb-3">
            <label for="inviteDisplayNumber" class="form-label">Display Number</label>
            <p>Users can find this on their <a href="/Account/Manage">Manage Account</a> page, which is accessible via the username dropdown in the top right corner of the site.</p>
            <ValidationField v-slot="{ errors }" :model-value="inviteDisplayNumber" name="inviteDisplayNumber" label="Display Number" rules="required|integer|min_value:1000|max_value:9999">
              <input id="inviteDisplayNumber" v-model="inviteDisplayNumber" type="number" class="form-control" aria-describedby="inviteDisplayNumber-error" />
              <span id="inviteDisplayNumber-error" class="text-danger">{{ errors[0] }}</span>
            </ValidationField>
          </div>
        </template>

        <b-button type="submit" variant="primary" class="w-100" :disabled="!canInvite">Send Invite</b-button>
      </form>
      <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true" class="mt-3">{{ submit.errorInfo }}</b-alert>
    </section>
  </responsiveModal>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapActions, mapState } from 'pinia';

import { leagueManagerClient, type CreateInviteLinkRequest, type CreateInviteRequest, type DeleteInviteLinkRequest, type LeagueInviteLinkViewModel } from '@/api/clients';
import { useLeagueStore } from '@/store/leagueStore';
import { makeToast } from '@/utilities/toast';
import LoadingSpinner from '@/components/generic/loadingSpinner.vue';
import ResponsiveModal from '@/components/generic/responsiveModal.vue';
import { useRequest } from '@/composables/useRequest';
import { useValidationForm } from '@/validation';

// The server refuses a third.
const maximumInviteLinks = 2;

type InviteBy = 'email' | 'displayName';

const inviteByOptions: { text: string; value: InviteBy }[] = [
  { text: 'Email Address', value: 'email' },
  { text: 'Display Name', value: 'displayName' }
];

interface InvitePlayerFormData {
  // Null until they're loaded.
  inviteLinks: LeagueInviteLinkViewModel[] | null;
  inviteBy: InviteBy;
  inviteEmail: string;
  inviteDisplayName: string;
  // A number input's v-model gives '' when the box is empty.
  inviteDisplayNumber: number | '';
}

export default defineComponent({
  components: {
    LoadingSpinner,
    ResponsiveModal
  },
  setup() {
    const { meta: formMeta, resetForm } = useValidationForm();
    return { formMeta, resetForm, load: useRequest(), changeLinks: useRequest(), submit: useRequest(), maximumInviteLinks, inviteByOptions };
  },
  data(): InvitePlayerFormData {
    return {
      inviteLinks: null,
      inviteBy: 'email',
      inviteEmail: '',
      inviteDisplayName: '',
      inviteDisplayNumber: ''
    };
  },
  computed: {
    ...mapState(useLeagueStore, ['requiredLeague', 'playStarted']),
    linksAreBusy(): boolean {
      return this.load.isBusy || this.changeLinks.isBusy;
    },
    canInvite(): boolean {
      return this.formMeta.valid && !this.submit.isBusy;
    }
  },
  watch: {
    inviteBy(): void {
      this.submit.reset();
    }
  },
  methods: {
    ...mapActions(useLeagueStore, ['notifyAction']),
    async initialize(): Promise<void> {
      this.inviteLinks = null;
      this.inviteBy = 'email';
      this.inviteEmail = '';
      this.inviteDisplayName = '';
      this.inviteDisplayNumber = '';
      this.resetForm();
      this.load.reset();
      this.changeLinks.reset();
      this.submit.reset();
      if (!this.playStarted) {
        await this.fetchInviteLinks();
      }
    },
    async invitePlayer(): Promise<void> {
      if (!this.canInvite) {
        return;
      }

      const request: CreateInviteRequest = { leagueID: this.requiredLeague.leagueID };
      let inviteName: string;
      if (this.inviteBy === 'email') {
        inviteName = this.inviteEmail.trim();
        request.inviteEmail = inviteName;
      } else {
        inviteName = this.inviteDisplayName.trim();
        request.inviteDisplayName = inviteName;
        request.inviteDisplayNumber = Number(this.inviteDisplayNumber);
      }

      const result = await this.submit.makeRequest(() => leagueManagerClient.invitePlayer(request), 'Something went wrong when sending the invite.');
      if (!result.ok) {
        return;
      }

      (this.$refs.modal as InstanceType<typeof ResponsiveModal> | undefined)?.hide();
      await this.notifyAction(`Invite was sent to ${inviteName}`);
    },
    async createInviteLink(): Promise<void> {
      const request: CreateInviteLinkRequest = {
        leagueID: this.requiredLeague.leagueID
      };

      const result = await this.changeLinks.makeRequest(() => leagueManagerClient.createInviteLink(request), 'Something went wrong when creating the invite link.');
      if (result.ok) {
        await this.fetchInviteLinks();
      }
    },
    async copyInviteLink(inviteLink: LeagueInviteLinkViewModel): Promise<void> {
      await navigator.clipboard.writeText(inviteLink.fullInviteLink);
      makeToast('Invite Link copied to clipboard.');
    },
    async deleteInviteLink(inviteLink: LeagueInviteLinkViewModel): Promise<void> {
      const request: DeleteInviteLinkRequest = {
        leagueID: this.requiredLeague.leagueID,
        inviteID: inviteLink.inviteID
      };

      const result = await this.changeLinks.makeRequest(() => leagueManagerClient.deleteInviteLink(request), 'Something went wrong when deleting the invite link.');
      if (result.ok) {
        await this.fetchInviteLinks();
      }
    },
    async fetchInviteLinks(): Promise<void> {
      const result = await this.load.makeRequest(() => leagueManagerClient.inviteLinks(this.requiredLeague.leagueID), 'Something went wrong when fetching the invite links.');
      if (result.ok) {
        this.inviteLinks = result.value;
      }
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
