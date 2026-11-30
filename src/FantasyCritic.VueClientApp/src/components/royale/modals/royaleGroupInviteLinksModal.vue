<template>
  <b-modal id="royaleGroupInviteLinksModal" ref="royaleGroupInviteLinksRef" title="Invite Links" @show="initialize" no-footer>
    <b-alert v-if="load.errorInfo" variant="danger" :model-value="true">{{ load.errorInfo }}</b-alert>
    <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true">{{ submit.errorInfo }}</b-alert>
    <label class="form-label">Send one of these links to anyone you want to invite to the group.</label>
    <div v-for="link in activeLinks" :key="link.inviteID" class="invite-link">
      <input type="text" class="form-control input" :value="inviteLinkUrl(link.inviteCode)" readonly />
      <b-button variant="info" size="sm" @click="copyInviteLink(link)">Copy</b-button>
      <b-button variant="danger" size="sm" :disabled="submit.isBusy" @click="deactivateLink(link.inviteID)">Deactivate</b-button>
    </div>
    <div class="create-button">
      <b-button variant="primary" size="sm" :disabled="activeLinks.length >= 2 || submit.isBusy" @click="createInviteLink">Create Invite Link</b-button>
    </div>
  </b-modal>
</template>
<script lang="ts">
import { defineComponent } from 'vue';

import { royaleGroupClient, type RoyaleGroupInviteLinkViewModel } from '@/api/clients';
import { makeToast } from '@/utilities/toast';
import { useRequest } from '@/composables/useRequest';

interface RoyaleGroupInviteLinksModalData {
  inviteLinks: RoyaleGroupInviteLinkViewModel[];
}

export default defineComponent({
  setup() {
    return { load: useRequest(), submit: useRequest() };
  },
  props: {
    groupid: { type: String, required: true }
  },
  data(): RoyaleGroupInviteLinksModalData {
    return {
      inviteLinks: []
    };
  },
  computed: {
    activeLinks(): RoyaleGroupInviteLinkViewModel[] {
      return this.inviteLinks.filter((l) => l.active);
    }
  },
  methods: {
    async initialize(): Promise<void> {
      this.inviteLinks = [];
      this.submit.reset();
      await this.fetchInviteLinks();
    },
    async fetchInviteLinks(): Promise<void> {
      const result = await this.load.makeRequest(() => royaleGroupClient.getGroupInviteLinks(this.groupid), 'Failed to load invite links.');
      if (result.ok) {
        this.inviteLinks = result.value;
      }
    },
    inviteLinkUrl(inviteCode: string): string {
      return `${window.location.origin}/royaleGroup/${this.groupid}?inviteCode=${inviteCode}`;
    },
    async copyInviteLink(link: RoyaleGroupInviteLinkViewModel): Promise<void> {
      await navigator.clipboard.writeText(this.inviteLinkUrl(link.inviteCode));
      makeToast('Invite link copied to clipboard!', 'success');
    },
    async createInviteLink(): Promise<void> {
      const result = await this.submit.makeRequest(() => royaleGroupClient.createGroupInviteLink(this.groupid), 'Failed to create invite link.');
      if (result.ok) {
        await this.fetchInviteLinks();
      }
    },
    async deactivateLink(inviteID: string): Promise<void> {
      const result = await this.submit.makeRequest(() => royaleGroupClient.deactivateGroupInviteLink(inviteID), 'Failed to deactivate invite link.');
      if (result.ok) {
        await this.fetchInviteLinks();
      }
    }
  }
});
</script>
<style scoped>
.invite-link {
  display: flex;
  gap: 8px;
  margin-bottom: 8px;
}
.create-button {
  margin-top: 12px;
}
</style>
