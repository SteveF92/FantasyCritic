<template>
  <responsiveModal id="remove-player-modal" ref="modal" title="Remove a Player From the League" no-footer @show="clearData">
    <p>This option will let you remove a player from the league, provided they have no publishers, either in the current year, or in previous years.</p>
    <ul>
      <li>If you are starting a new year, and there is a player who doesn't wish to return, use "Manage Active Players".</li>
      <li>If you are in the middle of a year and need to remove a player, use "Disconnect a Player".</li>
    </ul>
    <p>This particular feature is most useful for situations such as a player not showing up to the draft. If they never played at all, they can be removed here.</p>

    <form @submit.prevent="removePlayer">
      <div class="mb-3">
        <label for="playerToRemove" class="form-label">Player</label>
        <b-form-select id="playerToRemove" v-model="userID" :disabled="submit.isBusy" @update:model-value="submit.reset()">
          <option v-for="player in otherPlayers" :key="player.userID" :value="player.userID">{{ player.displayName }}</option>
        </b-form-select>
      </div>
      <b-button type="submit" variant="danger" class="w-100" :disabled="!canRemove">Remove Player</b-button>
    </form>
    <div ref="errors">
      <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true" class="mt-3">{{ submit.errorInfo }}</b-alert>
    </div>
  </responsiveModal>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapActions, mapState } from 'pinia';

import { leagueManagerClient, type PlayerViewModel, type RemovePlayerFromLeagueRequest } from '@/api/clients';
import { useLeagueStore } from '@/store/leagueStore';
import ResponsiveModal from '@/components/generic/responsiveModal.vue';
import { useRequest } from '@/composables/useRequest';

interface RemovePlayerModalData {
  userID: string | null;
}

export default defineComponent({
  components: {
    ResponsiveModal
  },
  setup() {
    return { submit: useRequest() };
  },
  data(): RemovePlayerModalData {
    return {
      userID: null
    };
  },
  computed: {
    ...mapState(useLeagueStore, ['requiredLeague']),
    // Players with a publisher too, though the server refuses to remove them: its answer tells the manager what to use instead.
    otherPlayers(): PlayerViewModel[] {
      return (this.requiredLeague.players ?? []).filter((x) => x.userID !== this.requiredLeague.leagueManager.userID);
    },
    playerToRemove(): PlayerViewModel | null {
      return this.otherPlayers.find((x) => x.userID === this.userID) ?? null;
    },
    canRemove(): boolean {
      return !!this.playerToRemove && !this.submit.isBusy;
    }
  },
  methods: {
    ...mapActions(useLeagueStore, ['notifyAction']),
    async removePlayer(): Promise<void> {
      const player = this.playerToRemove;
      if (!player || !this.canRemove) {
        return;
      }

      const request: RemovePlayerFromLeagueRequest = {
        leagueID: this.requiredLeague.leagueID,
        userID: player.userID
      };

      const result = await this.submit.makeRequest(() => leagueManagerClient.removePlayerFromLeague(request), 'Something went wrong when removing the player.');
      if (!result.ok) {
        // On a phone, the button is near the bottom of the screen and the error would be below it.
        await this.$nextTick();
        (this.$refs.errors as HTMLElement | undefined)?.scrollIntoView({ block: 'nearest' });
        return;
      }

      (this.$refs.modal as InstanceType<typeof ResponsiveModal> | undefined)?.hide();
      await this.notifyAction(`${player.displayName} has been removed from the league.`);
    },
    clearData(): void {
      this.userID = null;
      this.submit.reset();
    }
  }
});
</script>
