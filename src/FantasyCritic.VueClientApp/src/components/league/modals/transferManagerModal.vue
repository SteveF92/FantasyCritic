<template>
  <responsiveModal id="transfer-manager-modal" ref="modal" title="Transfer Manager" no-footer @show="clearData">
    <form @submit.prevent="promoteNewManager">
      <div class="mb-3">
        <label for="newManager" class="form-label">New Manager</label>
        <b-form-select id="newManager" v-model="newManagerUserID" :disabled="submit.isBusy" @update:model-value="submit.reset()">
          <option v-for="user in players" :key="user.userID" :value="user.userID">
            {{ user.displayName }}
          </option>
        </b-form-select>
      </div>
      <div class="alert alert-warning">Warning! If you promote a new player to be League Manager, you will no longer be League Manager! There can only be one!</div>
      <b-button type="submit" variant="danger" class="w-100" :disabled="!canTransfer">Transfer League Manager</b-button>
    </form>
    <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true" class="mt-3">{{ submit.errorInfo }}</b-alert>
  </responsiveModal>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapActions, mapState } from 'pinia';

import { leagueManagerClient, type PlayerViewModel, type PromoteNewLeagueManagerRequest } from '@/api/clients';
import { useAuthStore } from '@/store/authStore';
import { useLeagueStore } from '@/store/leagueStore';
import ResponsiveModal from '@/components/generic/responsiveModal.vue';
import { useRequest } from '@/composables/useRequest';

interface TransferManagerModalData {
  newManagerUserID: string | null;
}

export default defineComponent({
  components: {
    ResponsiveModal
  },
  setup() {
    return { submit: useRequest() };
  },
  data(): TransferManagerModalData {
    return {
      newManagerUserID: null
    };
  },
  computed: {
    ...mapState(useAuthStore, ['userInfo']),
    ...mapState(useLeagueStore, ['requiredLeague']),
    players(): PlayerViewModel[] {
      return (this.requiredLeague.players ?? []).filter((x) => x.userID !== this.userInfo?.userID);
    },
    canTransfer(): boolean {
      return !!this.newManagerUserID && !this.submit.isBusy;
    }
  },
  methods: {
    ...mapActions(useLeagueStore, ['notifyAction']),
    async promoteNewManager(): Promise<void> {
      if (!this.newManagerUserID || !this.canTransfer) {
        return;
      }

      const request: PromoteNewLeagueManagerRequest = {
        leagueID: this.requiredLeague.leagueID,
        newManagerUserID: this.newManagerUserID
      };

      const result = await this.submit.makeRequest(() => leagueManagerClient.promoteNewLeagueManager(request), 'Something went wrong when transferring league manager status.');
      if (!result.ok) {
        return;
      }

      (this.$refs.modal as InstanceType<typeof ResponsiveModal> | undefined)?.hide();
      await this.notifyAction('You have transferred league manager status.');
    },
    clearData(): void {
      this.newManagerUserID = null;
      this.submit.reset();
    }
  }
});
</script>
