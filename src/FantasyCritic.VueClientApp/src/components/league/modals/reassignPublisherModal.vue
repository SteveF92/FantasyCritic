<template>
  <responsiveModal id="reassign-publisher-modal" ref="modal" title="Reassign a Publisher" no-footer @show="clearData">
    <p>
      This feature will allow you to replace the user of one of the league's publishers with a different player who is currently inactive (does not have a publisher for this year). If you need to
      invite a new player, you can do so by clicking "Invite a Player".
    </p>
    <p>You can also use this to assign a player to a publisher that has no player attached to it, which you can do by using the "Disconnect Player" option.</p>

    <div v-if="inactiveUsers.length === 0" class="alert alert-info mb-0">There are no inactive players in this league. Invite one by going to 'Invite a Player'.</div>
    <form v-else @submit.prevent="reassignPublisher">
      <div class="mb-3">
        <label for="publisherToReassign" class="form-label">Publisher to Reassign</label>
        <b-form-select id="publisherToReassign" v-model="publisherID" :disabled="submit.isBusy" @update:model-value="clearConfirmation">
          <option v-for="publisher in requiredLeagueYear.publishers" :key="publisher.publisherID" :value="publisher.publisherID">{{ publisher.publisherName }} ({{ publisher.playerName }})</option>
        </b-form-select>
      </div>
      <div class="mb-3">
        <label for="newUser" class="form-label">New User to Assign Publisher To</label>
        <b-form-select id="newUser" v-model="newUserID" :disabled="submit.isBusy" @update:model-value="clearConfirmation">
          <option v-for="user in inactiveUsers" :key="user.userID" :value="user.userID">
            {{ user.displayName }}
          </option>
        </b-form-select>
      </div>

      <div class="alert alert-warning">
        If you use this option, the following will happen:
        <ol class="mb-0">
          <li>The new player will take ownership of the publisher selected.</li>
          <li>The old player will be marked as inactive in the current year.</li>
        </ol>
      </div>

      <div v-if="readyToConfirm" class="mb-3">
        <label for="reassignConfirmation" class="form-label">If you are sure you want to do this, please type "Reassign Publisher" below.</label>
        <input id="reassignConfirmation" v-model="reassignConfirmation" type="text" autocomplete="off" class="form-control" />
      </div>
      <b-button type="submit" variant="primary" class="w-100" :disabled="!canReassign">Reassign Publisher</b-button>
    </form>
    <div ref="errors">
      <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true" class="mt-3">{{ submit.errorInfo }}</b-alert>
    </div>
  </responsiveModal>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapActions, mapState } from 'pinia';

import { leagueManagerClient, type PlayerViewModel, type ReassignPublisherRequest } from '@/api/clients';
import { useLeagueStore } from '@/store/leagueStore';
import ResponsiveModal from '@/components/generic/responsiveModal.vue';
import { useRequest } from '@/composables/useRequest';

interface ReassignPublisherModalData {
  publisherID: string | null;
  newUserID: string | null;
  reassignConfirmation: string;
}

export default defineComponent({
  components: {
    ResponsiveModal
  },
  setup() {
    return { submit: useRequest() };
  },
  data(): ReassignPublisherModalData {
    return {
      publisherID: null,
      newUserID: null,
      reassignConfirmation: ''
    };
  },
  computed: {
    ...mapState(useLeagueStore, ['requiredLeagueYear']),
    readyToConfirm(): boolean {
      return !!this.publisherID && !!this.newUserID;
    },
    canReassign(): boolean {
      return this.readyToConfirm && this.reassignConfirmation.trim() === 'Reassign Publisher' && !this.submit.isBusy;
    },
    inactiveUsers(): PlayerViewModel[] {
      const allPlayers = this.requiredLeagueYear.league.players ?? [];
      const activePlayerUserIDs = this.requiredLeagueYear.players.flatMap((x) => (x.user ? [x.user.userID] : []));
      return allPlayers.filter((x) => !activePlayerUserIDs.includes(x.userID));
    }
  },
  methods: {
    ...mapActions(useLeagueStore, ['notifyAction']),
    async reassignPublisher(): Promise<void> {
      if (!this.publisherID || !this.newUserID || !this.canReassign) {
        return;
      }

      const request: ReassignPublisherRequest = {
        leagueID: this.requiredLeagueYear.league.leagueID,
        year: this.requiredLeagueYear.year,
        publisherID: this.publisherID,
        newUserID: this.newUserID
      };

      const result = await this.submit.makeRequest(() => leagueManagerClient.reassignPublisher(request), 'Something went wrong when reassigning the publisher.');
      if (!result.ok) {
        // On a phone, the button is at the bottom of the screen and the error would be below it.
        await this.$nextTick();
        (this.$refs.errors as HTMLElement | undefined)?.scrollIntoView({ block: 'nearest' });
        return;
      }

      (this.$refs.modal as InstanceType<typeof ResponsiveModal> | undefined)?.hide();
      await this.notifyAction('Publisher has been reassigned.');
    },
    clearConfirmation(): void {
      this.reassignConfirmation = '';
      this.submit.reset();
    },
    clearData(): void {
      this.publisherID = null;
      this.newUserID = null;
      this.clearConfirmation();
    }
  }
});
</script>
