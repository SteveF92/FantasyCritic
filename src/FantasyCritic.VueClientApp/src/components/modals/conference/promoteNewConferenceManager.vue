<template>
  <b-modal id="promoteNewConferenceManager" ref="promoteNewConferenceManagerRef" title="Promote New Conference Manager" no-footer @hidden="clearData">
    <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true">{{ submit.errorInfo }}</b-alert>
    <div class="alert alert-warning">Warning! If you promote a new player to be Conference Manager, you will no longer be Conference Manager! There can only be one!</div>
    <div class="form-group">
      <label for="newConferenceManager" class="control-label">New Manager</label>
      <b-form-select id="newConferenceManager" v-model="newManager">
        <option v-for="user in players" :key="user.userID" :value="user">
          {{ user.displayName }}
        </option>
      </b-form-select>
      <br />
      <br />
      <b-button variant="danger" class="full-width-button" :disabled="!newManager || submit.isBusy" @click="promoteNewManager">Transfer Conference Manager</b-button>
    </div>
  </b-modal>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapActions, mapState } from 'pinia';
import type { BModal } from 'bootstrap-vue-next';

import { conferenceClient, type ConferencePlayerViewModel, type PromoteNewConferenceManagerRequest } from '@/api/clients';
import { useAuthStore } from '@/store/authStore';
import { useConferenceStore } from '@/store/conferenceStore';
import { useRequest } from '@/composables/useRequest';

interface PromoteNewConferenceManagerData {
  newManager: ConferencePlayerViewModel | null;
}

export default defineComponent({
  setup() {
    return { submit: useRequest() };
  },
  data(): PromoteNewConferenceManagerData {
    return {
      newManager: null
    };
  },
  computed: {
    ...mapState(useAuthStore, ['userInfo']),
    ...mapState(useConferenceStore, ['requiredConference']),
    players(): ConferencePlayerViewModel[] {
      return this.requiredConference.players.filter((x) => x.userID !== this.userInfo?.userID);
    }
  },
  methods: {
    ...mapActions(useConferenceStore, ['notifyAction']),
    async promoteNewManager(): Promise<void> {
      if (!this.newManager) {
        return;
      }

      const request: PromoteNewConferenceManagerRequest = {
        conferenceID: this.requiredConference.conferenceID,
        newManagerUserID: this.newManager.userID
      };

      const result = await this.submit.makeRequest(() => conferenceClient.promoteNewConferenceManager(request), 'Something went wrong when transferring conference manager status.');
      if (!result.ok) {
        return;
      }

      (this.$refs.promoteNewConferenceManagerRef as InstanceType<typeof BModal> | undefined)?.hide();
      await this.notifyAction('You have transferred conference manager status.');
    },
    clearData(): void {
      this.newManager = null;
      this.submit.reset();
    }
  }
});
</script>
