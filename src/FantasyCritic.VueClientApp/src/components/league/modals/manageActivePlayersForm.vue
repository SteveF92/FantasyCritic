<template>
  <responsiveModal id="manage-active-players-form" ref="modal" title="Manage Active Players" no-footer @show="setData">
    <h3>Active Players for {{ requiredLeagueYear.year }}</h3>
    <form @submit.prevent="confirmActivePlayers">
      <table class="table table-bordered table-striped">
        <thead>
          <tr class="bg-primary">
            <th scope="col">User</th>
            <th scope="col">Active?</th>
          </tr>
        </thead>
        <tbody>
          <tr v-for="player in playerActiveStatus" :key="player.userID">
            <td>
              <label :for="`player-active-${player.userID}`" class="d-block fw-normal">{{ player.displayName }}</label>
            </td>
            <td>
              <input :id="`player-active-${player.userID}`" v-model="player.active" type="checkbox" class="form-check-input" :aria-label="`${player.displayName} is active`" />
            </td>
          </tr>
        </tbody>
      </table>
      <b-button type="submit" variant="primary" class="w-100" :disabled="!canSetActivePlayers">Set Active Players</b-button>
    </form>
    <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true" class="mt-3">{{ submit.errorInfo }}</b-alert>
  </responsiveModal>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapActions, mapState } from 'pinia';

import { leagueManagerClient, type LeaguePlayerActiveRequest } from '@/api/clients';
import { useLeagueStore } from '@/store/leagueStore';
import ResponsiveModal from '@/components/generic/responsiveModal.vue';
import { useRequest } from '@/composables/useRequest';

interface PlayerActiveStatus {
  userID: string;
  displayName: string;
  wasActive: boolean;
  active: boolean;
}

interface ManageActivePlayersFormData {
  playerActiveStatus: PlayerActiveStatus[];
}

export default defineComponent({
  components: {
    ResponsiveModal
  },
  setup() {
    return { submit: useRequest() };
  },
  data(): ManageActivePlayersFormData {
    return {
      playerActiveStatus: []
    };
  },
  computed: {
    ...mapState(useLeagueStore, ['requiredLeagueYear']),
    canSetActivePlayers(): boolean {
      return this.playerActiveStatus.some((player) => player.active !== player.wasActive) && !this.submit.isBusy;
    }
  },
  methods: {
    ...mapActions(useLeagueStore, ['notifyAction']),
    setData(): void {
      const activeUserIDs = this.requiredLeagueYear.players.flatMap((x) => (x.user ? [x.user.userID] : []));
      this.playerActiveStatus = (this.requiredLeagueYear.league.players ?? []).map((player) => {
        const active = activeUserIDs.includes(player.userID);
        return { userID: player.userID, displayName: player.displayName, wasActive: active, active };
      });
      this.submit.reset();
    },
    async confirmActivePlayers(): Promise<void> {
      if (!this.canSetActivePlayers) {
        return;
      }

      const activeStatus: Record<string, boolean> = {};
      for (const player of this.playerActiveStatus) {
        activeStatus[player.userID] = player.active;
      }

      const request: LeaguePlayerActiveRequest = {
        leagueID: this.requiredLeagueYear.league.leagueID,
        year: this.requiredLeagueYear.year,
        activeStatus
      };

      const result = await this.submit.makeRequest(() => leagueManagerClient.setPlayerActiveStatus(request), 'Something went wrong when setting the active players.');
      if (!result.ok) {
        return;
      }

      (this.$refs.modal as InstanceType<typeof ResponsiveModal> | undefined)?.hide();
      await this.notifyAction('Active players were changed.');
    }
  }
});
</script>
