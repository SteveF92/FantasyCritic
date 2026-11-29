<template>
  <b-modal id="transfer-manager-modal" ref="transferManagerModalRef" size="lg" title="Transfer Manager" no-footer @hidden="clearData">
    <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true">{{ submit.errorInfo }}</b-alert>
    <div class="alert alert-warning">Warning! If you promote a new player to be League Manager, you will no longer be League Manager! There can only be one!</div>
    <div class="form-group">
      <label for="newManager" class="control-label">New Manager</label>
      <b-form-select id="newManager" v-model="newManager">
        <option v-for="user in players" :key="user.userID" :value="user">
          {{ user.displayName }}
        </option>
      </b-form-select>
      <br />
      <br />
      <b-button variant="danger" :disabled="!newManager || submit.isBusy" @click="promoteNewManager">Transfer League Manager</b-button>
    </div>
  </b-modal>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapActions, mapState } from 'pinia';
import type { BModal } from 'bootstrap-vue-next';

import { leagueManagerClient, type PlayerViewModel, type PromoteNewLeagueManagerRequest } from '@/api/clients';
import { useAuthStore } from '@/store/authStore';
import { useLeagueStore } from '@/store/leagueStore';
import { useRequest } from '@/composables/useRequest';

interface TransferManagerModalData {
  newManager: PlayerViewModel | null;
}

export default defineComponent({
  setup() {
    return { submit: useRequest() };
  },
  data(): TransferManagerModalData {
    return {
      newManager: null
    };
  },
  computed: {
    ...mapState(useAuthStore, ['userInfo']),
    ...mapState(useLeagueStore, ['requiredLeague']),
    players(): PlayerViewModel[] {
      return (this.requiredLeague.players ?? []).filter((x) => x.userID !== this.userInfo?.userID);
    }
  },
  methods: {
    ...mapActions(useLeagueStore, ['notifyAction']),
    async promoteNewManager(): Promise<void> {
      if (!this.newManager) {
        return;
      }

      const request: PromoteNewLeagueManagerRequest = {
        leagueID: this.requiredLeague.leagueID,
        newManagerUserID: this.newManager.userID
      };

      const result = await this.submit.makeRequest(() => leagueManagerClient.promoteNewLeagueManager(request), 'Something went wrong when transferring league manager status.');
      if (!result.ok) {
        return;
      }

      (this.$refs.transferManagerModalRef as InstanceType<typeof BModal> | undefined)?.hide();
      await this.notifyAction('You have transferred league manager status.');
    },
    clearData(): void {
      this.newManager = null;
      this.submit.reset();
    }
  }
});
</script>
