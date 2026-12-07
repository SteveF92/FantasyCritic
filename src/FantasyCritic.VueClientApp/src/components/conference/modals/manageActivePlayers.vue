<template>
  <responsiveModal id="manageActivePlayers" ref="modal" title="Manage Active Players" no-footer @show="setData">
    <h3>Active Players for {{ requiredConferenceYear.year }}</h3>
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
    <div ref="errors">
      <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true" class="mt-3">{{ submit.errorInfo }}</b-alert>
    </div>
  </responsiveModal>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapActions, mapState } from 'pinia';

import { conferenceClient, type ConferencePlayerActiveRequest } from '@/api/clients';
import { useConferenceStore } from '@/store/conferenceStore';
import ResponsiveModal from '@/components/generic/responsiveModal.vue';
import { useRequest } from '@/composables/useRequest';

interface PlayerActiveStatus {
  userID: string;
  displayName: string;
  wasActive: boolean;
  active: boolean;
}

interface ManageActivePlayersData {
  playerActiveStatus: PlayerActiveStatus[];
}

export default defineComponent({
  components: {
    ResponsiveModal
  },
  setup() {
    return { submit: useRequest() };
  },
  computed: {
    ...mapState(useConferenceStore, ['requiredConference', 'requiredConferenceYear']),
    canSetActivePlayers(): boolean {
      return this.playerActiveStatus.some((player) => player.active !== player.wasActive) && !this.submit.isBusy;
    }
  },
  data(): ManageActivePlayersData {
    return {
      playerActiveStatus: []
    };
  },
  methods: {
    ...mapActions(useConferenceStore, ['notifyAction']),
    setData(): void {
      const activeUserIDs = this.requiredConferenceYear.playersForYear.map((x) => x.userID);
      this.playerActiveStatus = this.requiredConference.players.map((player) => {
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

      const request: ConferencePlayerActiveRequest = {
        conferenceID: this.requiredConference.conferenceID,
        year: this.requiredConferenceYear.year,
        activeStatus
      };

      const result = await this.submit.makeRequest(() => conferenceClient.setPlayerActiveStatus(request), 'Something went wrong when setting the active players.');
      if (!result.ok) {
        // On a phone, the button is near the bottom of the screen and the error would be below it.
        await this.$nextTick();
        (this.$refs.errors as HTMLElement | undefined)?.scrollIntoView({ block: 'nearest' });
        return;
      }

      (this.$refs.modal as InstanceType<typeof ResponsiveModal> | undefined)?.hide();
      await this.notifyAction('Active players were changed.');
    }
  }
});
</script>
