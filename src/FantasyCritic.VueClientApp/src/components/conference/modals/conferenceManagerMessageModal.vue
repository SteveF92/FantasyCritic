<template>
  <responsiveModal id="conferenceManagerMessageForm" ref="modal" size="lg" title="Post New Message to Conference" no-footer @show="clearData">
    <form @submit.prevent="postNewMessage">
      <div class="mb-3">
        <label for="conferenceMessageText" class="form-label">Message</label>
        <textarea id="conferenceMessageText" v-model="messageText" class="form-control" rows="3"></textarea>
      </div>
      <b-form-checkbox v-model="isPublic" class="mb-3">Show message to users not in conference?</b-form-checkbox>
      <b-button type="submit" variant="primary" class="w-100" :disabled="!canPost">Post Message</b-button>
    </form>
    <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true" class="mt-3">{{ submit.errorInfo }}</b-alert>
  </responsiveModal>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapActions, mapState } from 'pinia';

import { conferenceClient, type PostNewConferenceManagerMessageRequest } from '@/api/clients';
import { useConferenceStore } from '@/store/conferenceStore';
import ResponsiveModal from '@/components/generic/responsiveModal.vue';
import { useRequest } from '@/composables/useRequest';

interface ConferenceManagerMessageModalData {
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
  data(): ConferenceManagerMessageModalData {
    return {
      messageText: '',
      isPublic: false
    };
  },
  computed: {
    ...mapState(useConferenceStore, ['requiredConference', 'requiredConferenceYear']),
    canPost(): boolean {
      return this.messageText.trim().length > 0 && !this.submit.isBusy;
    }
  },
  methods: {
    ...mapActions(useConferenceStore, ['notifyAction']),
    async postNewMessage(): Promise<void> {
      if (!this.canPost) {
        return;
      }

      const request: PostNewConferenceManagerMessageRequest = {
        conferenceID: this.requiredConference.conferenceID,
        year: this.requiredConferenceYear.year,
        message: this.messageText,
        isPublic: this.isPublic
      };

      const result = await this.submit.makeRequest(() => conferenceClient.postNewConferenceManagerMessage(request), 'Something went wrong when posting the message.');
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
