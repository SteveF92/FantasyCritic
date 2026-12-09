<template>
  <responsiveModal id="reassignLeagueManager" ref="modal" title="Reassign League Manager" no-footer @show="clearData">
    <p>This option can be used to designate a new league manager for one of the leagues in this conference.</p>
    <form @submit.prevent="promoteNewManager">
      <div class="mb-3">
        <label for="reassignLeague" class="form-label">League</label>
        <b-form-select id="reassignLeague" v-model="selectedLeagueID" :disabled="submit.isBusy" @update:model-value="onLeagueSelected">
          <option v-for="league in requiredConference.leaguesInConference" :key="league.leagueID" :value="league.leagueID">
            {{ league.leagueName }}
          </option>
        </b-form-select>
      </div>
      <div v-if="selectedLeagueID" class="mb-3">
        <label for="reassignLeagueNewManager" class="form-label">New Manager</label>
        <b-form-select id="reassignLeagueNewManager" v-model="newManagerUserID" :disabled="submit.isBusy" @update:model-value="submit.reset()">
          <option v-for="user in possibleManagers" :key="user.userID" :value="user.userID">
            {{ user.displayName }}
          </option>
        </b-form-select>
      </div>
      <div class="alert alert-warning">This means that the player that is currently league manager will no longer be league manager of said league. Leagues can only ever have one manager.</div>
      <b-button type="submit" variant="danger" class="w-100" :disabled="!canReassign">Transfer League Manager</b-button>
    </form>
    <div ref="errors">
      <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true" class="mt-3">{{ submit.errorInfo }}</b-alert>
    </div>
  </responsiveModal>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapActions, mapState } from 'pinia';

import { conferenceClient, type ConferencePlayerViewModel, type PromoteNewLeagueManagerWithinConferenceRequest } from '@/api/clients';
import { useConferenceStore } from '@/store/conferenceStore';
import ResponsiveModal from '@/components/generic/responsiveModal.vue';
import { useRequest } from '@/composables/useRequest';

interface ReassignLeagueManagerData {
  selectedLeagueID: string | null;
  // Everyone but the chosen league's manager.
  possibleManagers: ConferencePlayerViewModel[];
  newManagerUserID: string | null;
}

export default defineComponent({
  components: {
    ResponsiveModal
  },
  setup() {
    return { submit: useRequest() };
  },
  data(): ReassignLeagueManagerData {
    return {
      selectedLeagueID: null,
      possibleManagers: [],
      newManagerUserID: null
    };
  },
  computed: {
    ...mapState(useConferenceStore, ['requiredConference']),
    canReassign(): boolean {
      return !!this.selectedLeagueID && !!this.newManagerUserID && !this.submit.isBusy;
    }
  },
  methods: {
    ...mapActions(useConferenceStore, ['notifyAction']),
    onLeagueSelected(): void {
      const league = this.requiredConference.leaguesInConference.find((x) => x.leagueID === this.selectedLeagueID);
      this.possibleManagers = this.requiredConference.players.filter((x) => x.userID !== league?.leagueManager.userID);
      this.newManagerUserID = null;
      this.submit.reset();
    },
    async promoteNewManager(): Promise<void> {
      if (!this.selectedLeagueID || !this.newManagerUserID || !this.canReassign) {
        return;
      }

      const request: PromoteNewLeagueManagerWithinConferenceRequest = {
        conferenceID: this.requiredConference.conferenceID,
        leagueID: this.selectedLeagueID,
        newManagerUserID: this.newManagerUserID
      };

      const result = await this.submit.makeRequest(() => conferenceClient.reassignLeagueManager(request), 'Something went wrong when changing the league manager.');
      if (!result.ok) {
        // On a phone, the button is near the bottom of the screen and the error would be below it.
        await this.$nextTick();
        (this.$refs.errors as HTMLElement | undefined)?.scrollIntoView({ block: 'nearest' });
        return;
      }

      (this.$refs.modal as InstanceType<typeof ResponsiveModal> | undefined)?.hide();
      await this.notifyAction('League manager has been changed.');
    },
    clearData(): void {
      this.selectedLeagueID = null;
      this.newManagerUserID = null;
      this.submit.reset();
    }
  }
});
</script>
