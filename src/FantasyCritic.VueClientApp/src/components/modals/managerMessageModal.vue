<template>
  <b-modal id="manager-message-modal" ref="managerMessageModalRef" size="lg" title="Post New Message to League" @hidden="clearData">
    <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true">{{ submit.errorInfo }}</b-alert>
    <div class="form-horizontal">
      <div class="form-group">
        <label for="messageText" class="control-label">Message</label>
        <textarea id="messageText" v-model="messageText" class="form-control" rows="3"></textarea>
        <div class="plain-check">
          <input id="isPublic" v-model="isPublic" type="checkbox" class="plain-check-input" />
          <label class="plain-check-label" for="isPublic">Show message to users not in league? (only applies in public leagues)</label>
        </div>
      </div>
    </div>
    <template #footer>
      <input type="submit" class="btn btn-primary" value="Post Message" :disabled="!messageText.trim() || submit.isBusy" @click="postNewMessage" />
    </template>
  </b-modal>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapActions, mapState } from 'pinia';
import type { BModal } from 'bootstrap-vue-next';

import { leagueManagerClient, type PostNewManagerMessageRequest } from '@/api/clients';
import { useLeagueStore } from '@/store/leagueStore';
import { useRequest } from '@/composables/useRequest';

interface ManagerMessageModalData {
  messageText: string;
  isPublic: boolean;
}

export default defineComponent({
  setup() {
    return { submit: useRequest() };
  },
  data(): ManagerMessageModalData {
    return {
      messageText: '',
      isPublic: false
    };
  },
  computed: {
    ...mapState(useLeagueStore, ['requiredLeagueYear'])
  },
  methods: {
    ...mapActions(useLeagueStore, ['notifyAction']),
    async postNewMessage(): Promise<void> {
      const request: PostNewManagerMessageRequest = {
        leagueID: this.requiredLeagueYear.league.leagueID,
        year: this.requiredLeagueYear.year,
        message: this.messageText,
        isPublic: this.isPublic
      };

      const result = await this.submit.makeRequest(() => leagueManagerClient.postNewManagerMessage(request), 'Something went wrong when posting the message.');
      if (!result.ok) {
        return;
      }

      (this.$refs.managerMessageModalRef as InstanceType<typeof BModal> | undefined)?.hide();
      await this.notifyAction("New manager's message posted.");
    },
    clearData(): void {
      this.messageText = '';
      this.submit.reset();
    }
  }
});
</script>
