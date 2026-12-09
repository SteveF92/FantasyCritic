<template>
  <responsiveModal id="manager-message-modal" ref="modal" size="lg" title="Post New Message to League" no-footer @show="clearData">
    <form @submit.prevent="postNewMessage">
      <div class="mb-3">
        <label for="messageText" class="form-label">Message</label>
        <textarea id="messageText" v-model="messageText" class="form-control" rows="3"></textarea>
      </div>
      <b-form-checkbox v-model="isPublic" class="mb-3">Show message to users not in league? (only applies in public leagues)</b-form-checkbox>
      <b-button type="submit" variant="primary" class="w-100" :disabled="!canPost">Post Message</b-button>
    </form>
    <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true" class="mt-3">{{ submit.errorInfo }}</b-alert>
  </responsiveModal>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapActions, mapState } from 'pinia';

import { leagueManagerClient, type PostNewManagerMessageRequest } from '@/api/clients';
import { useLeagueStore } from '@/store/leagueStore';
import ResponsiveModal from '@/components/generic/responsiveModal.vue';
import { useRequest } from '@/composables/useRequest';

interface ManagerMessageModalData {
  messageText: string;
  isPublic: boolean;
}

export default defineComponent({
  components: {
    ResponsiveModal
  },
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
    ...mapState(useLeagueStore, ['requiredLeagueYear']),
    canPost(): boolean {
      return this.messageText.trim().length > 0 && !this.submit.isBusy;
    }
  },
  methods: {
    ...mapActions(useLeagueStore, ['notifyAction']),
    async postNewMessage(): Promise<void> {
      if (!this.canPost) {
        return;
      }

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

      (this.$refs.modal as InstanceType<typeof ResponsiveModal> | undefined)?.hide();
      await this.notifyAction("New manager's message posted.");
    },
    clearData(): void {
      this.messageText = '';
      this.isPublic = false;
      this.submit.reset();
    }
  }
});
</script>
