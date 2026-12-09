<template>
  <responsiveModal id="addLeagueToConference" ref="modal" title="Add League to Conference" size="lg" no-footer @show="clearData">
    <p>
      All leagues added to your conference will start with the same options as the primary league in the conference. You only need to choose the league name, and the league manager. Both can be
      changed later.
    </p>
    <p>The league manager can be any user in the conference, including you (the conference manager).</p>
    <p>
      Note! You should make sure you are happy with the settings in the primary league (how many games per player, what games are allowed, etc.) before creating additional leagues. While you can
      change league settings after they are created, it's easier to get it all right from the start.
    </p>

    <form @submit.prevent="addNewLeague">
      <div class="mb-3">
        <label for="newLeagueName" class="form-label">League Name</label>
        <input id="newLeagueName" v-model="newLeagueName" type="text" maxlength="150" class="form-control" />
      </div>
      <div class="mb-3">
        <label for="newLeagueManager" class="form-label">League Manager</label>
        <b-form-select id="newLeagueManager" v-model="newLeagueManagerUserID">
          <option v-for="player in requiredConference.players" :key="player.userID" :value="player.userID">
            {{ player.displayName }}
          </option>
        </b-form-select>
      </div>
      <b-button type="submit" variant="primary" class="w-100" :disabled="!canAdd">Add New League</b-button>
    </form>
    <div ref="errors">
      <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true" class="mt-3">{{ submit.errorInfo }}</b-alert>
    </div>
  </responsiveModal>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapActions, mapState } from 'pinia';

import { conferenceClient, type AddLeagueToConferenceRequest } from '@/api/clients';
import { useConferenceStore } from '@/store/conferenceStore';
import ResponsiveModal from '@/components/generic/responsiveModal.vue';
import { useRequest } from '@/composables/useRequest';

interface AddLeagueToConferenceData {
  newLeagueName: string;
  newLeagueManagerUserID: string | null;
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
    canAdd(): boolean {
      return this.newLeagueName.trim().length > 0 && !!this.newLeagueManagerUserID && !this.submit.isBusy;
    }
  },
  data(): AddLeagueToConferenceData {
    return {
      newLeagueName: '',
      newLeagueManagerUserID: null
    };
  },
  methods: {
    ...mapActions(useConferenceStore, ['notifyAction']),
    async addNewLeague(): Promise<void> {
      if (!this.newLeagueManagerUserID || !this.canAdd) {
        return;
      }

      const request: AddLeagueToConferenceRequest = {
        conferenceID: this.requiredConference.conferenceID,
        year: this.requiredConferenceYear.year,
        leagueName: this.newLeagueName.trim(),
        leagueManager: this.newLeagueManagerUserID
      };

      const result = await this.submit.makeRequest(() => conferenceClient.addLeagueToConference(request), 'Something went wrong when adding the league.');
      if (!result.ok) {
        // On a phone, the button is near the bottom of the screen and the error would be below it.
        await this.$nextTick();
        (this.$refs.errors as HTMLElement | undefined)?.scrollIntoView({ block: 'nearest' });
        return;
      }

      (this.$refs.modal as InstanceType<typeof ResponsiveModal> | undefined)?.hide();
      await this.notifyAction('A new league has been added.');
    },
    clearData(): void {
      this.newLeagueName = '';
      this.newLeagueManagerUserID = null;
      this.submit.reset();
    }
  }
});
</script>
