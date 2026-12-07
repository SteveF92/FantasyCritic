<template>
  <responsiveModal id="promoteNewConferenceManager" ref="modal" title="Promote New Conference Manager" no-footer @show="clearData">
    <form @submit.prevent="promoteNewManager">
      <div class="mb-3">
        <label for="newConferenceManager" class="form-label">New Manager</label>
        <b-form-select id="newConferenceManager" v-model="newManagerUserID" :disabled="submit.isBusy" @update:model-value="submit.reset()">
          <option v-for="user in players" :key="user.userID" :value="user.userID">
            {{ user.displayName }}
          </option>
        </b-form-select>
      </div>
      <div class="alert alert-warning">Warning! If you promote a new player to be Conference Manager, you will no longer be Conference Manager! There can only be one!</div>
      <b-button type="submit" variant="danger" class="w-100" :disabled="!canTransfer">Transfer Conference Manager</b-button>
    </form>
    <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true" class="mt-3">{{ submit.errorInfo }}</b-alert>
  </responsiveModal>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapActions, mapState } from 'pinia';

import { conferenceClient, type ConferencePlayerViewModel, type PromoteNewConferenceManagerRequest } from '@/api/clients';
import { useAuthStore } from '@/store/authStore';
import { useConferenceStore } from '@/store/conferenceStore';
import ResponsiveModal from '@/components/generic/responsiveModal.vue';
import { useRequest } from '@/composables/useRequest';

interface PromoteNewConferenceManagerData {
  newManagerUserID: string | null;
}

export default defineComponent({
  components: {
    ResponsiveModal
  },
  setup() {
    return { submit: useRequest() };
  },
  data(): PromoteNewConferenceManagerData {
    return {
      newManagerUserID: null
    };
  },
  computed: {
    ...mapState(useAuthStore, ['userInfo']),
    ...mapState(useConferenceStore, ['requiredConference']),
    players(): ConferencePlayerViewModel[] {
      return this.requiredConference.players.filter((x) => x.userID !== this.userInfo?.userID);
    },
    canTransfer(): boolean {
      return !!this.newManagerUserID && !this.submit.isBusy;
    }
  },
  methods: {
    ...mapActions(useConferenceStore, ['notifyAction']),
    async promoteNewManager(): Promise<void> {
      if (!this.newManagerUserID || !this.canTransfer) {
        return;
      }

      const request: PromoteNewConferenceManagerRequest = {
        conferenceID: this.requiredConference.conferenceID,
        newManagerUserID: this.newManagerUserID
      };

      const result = await this.submit.makeRequest(() => conferenceClient.promoteNewConferenceManager(request), 'Something went wrong when transferring conference manager status.');
      if (!result.ok) {
        return;
      }

      (this.$refs.modal as InstanceType<typeof ResponsiveModal> | undefined)?.hide();
      await this.notifyAction('You have transferred conference manager status.');
    },
    clearData(): void {
      this.newManagerUserID = null;
      this.submit.reset();
    }
  }
});
</script>
