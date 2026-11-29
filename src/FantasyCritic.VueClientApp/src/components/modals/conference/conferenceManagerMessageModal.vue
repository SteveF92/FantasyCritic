<template>
  <b-modal id="conferenceManagerMessageForm" ref="conferenceManagerMessageFormRef" size="lg" title="Post New Message to Conference" @hidden="clearData">
    <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true">{{ submit.errorInfo }}</b-alert>
    <div class="form-horizontal">
      <div class="form-group">
        <label for="conferenceMessageText" class="control-label">Message</label>
        <textarea id="conferenceMessageText" v-model="messageText" class="form-control" rows="3"></textarea>
        <div class="plain-check">
          <input id="conferenceMessageIsPublic" v-model="isPublic" type="checkbox" class="plain-check-input" />
          <label class="plain-check-label" for="conferenceMessageIsPublic">Show message to users not in conference?</label>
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

import { conferenceClient, type PostNewConferenceManagerMessageRequest } from '@/api/clients';
import { useConferenceStore } from '@/store/conferenceStore';
import { useRequest } from '@/composables/useRequest';

interface ConferenceManagerMessageModalData {
  messageText: string;
  isPublic: boolean;
}

export default defineComponent({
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
    ...mapState(useConferenceStore, ['requiredConference', 'requiredConferenceYear'])
  },
  methods: {
    ...mapActions(useConferenceStore, ['notifyAction']),
    async postNewMessage(): Promise<void> {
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

      (this.$refs.conferenceManagerMessageFormRef as InstanceType<typeof BModal> | undefined)?.hide();
      await this.notifyAction("New manager's message posted.");
    },
    clearData(): void {
      this.messageText = '';
      this.submit.reset();
    }
  }
});
</script>
