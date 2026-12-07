<template>
  <b-alert v-if="hasError" variant="danger" :model-value="true">
    Something went wrong with this conference. Contact us on Discord or via email for support. Please include the conference ID in your message (Linking the URL will do).
  </b-alert>
  <template v-else-if="conferenceYear && conference">
    <header class="page-header">
      <div>
        <h1>Conference History: {{ conference.conferenceName }} (Year {{ year }})</h1>
        <router-link :to="{ name: 'conference', params: { conferenceid, year } }"><span aria-hidden="true">←</span> Back to Conference</router-link>
      </div>
    </header>
    <section v-if="conferenceYear.managerMessages.length > 0">
      <h2>Manager's Messages</h2>
      <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true">{{ submit.errorInfo }}</b-alert>
      <div v-for="message in conferenceYear.managerMessages" :key="message.messageID" class="alert alert-info">
        <b-button v-if="conference.isManager" class="delete-button" variant="warning" :disabled="submit.isBusy" @click="deleteMessage(message)">
          Delete
          <span class="visually-hidden">{{ formatDateTime(message.timestamp) }}</span>
        </b-button>
        <h3 class="message-time">{{ formatDateTime(message.timestamp) }}</h3>
        <div class="preserve-whitespace">{{ message.messageText }}</div>
      </div>
    </section>
    <div v-else class="alert alert-info">Conference Manager Messages would show up here, but there are none to show.</div>
  </template>
  <loadingSpinner v-else />
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapActions, mapState } from 'pinia';
import type { RouteLocationNormalized } from 'vue-router';

import { conferenceClient, type DeleteConferenceManagerMessageRequest, type ManagerMessageViewModel } from '@/api/clients';
import { useConferenceStore, type ConferencePageParams } from '@/store/conferenceStore';
import { formatDateTime } from '@/utilities/formatters';
import LoadingSpinner from '@/components/generic/loadingSpinner.vue';
import { useRequest } from '@/composables/useRequest';
import { parseNumberParam } from '@/router';

definePage({
  name: 'conferenceHistory',
  path: '/conference-history/:conferenceid/:year',
  meta: {
    title: 'Conference History',
    isPublic: true
  },
  props: (route: RouteLocationNormalized<'conferenceHistory'>) => {
    const parsedYear = parseNumberParam(route.params.year);

    return {
      conferenceid: route.params.conferenceid,
      year: parsedYear
    };
  }
});

export default defineComponent({
  components: {
    LoadingSpinner
  },
  setup() {
    return { submit: useRequest() };
  },
  props: {
    conferenceid: { type: String, required: true },
    year: { type: Number, required: true }
  },
  computed: {
    ...mapState(useConferenceStore, ['conference', 'conferenceYear', 'requiredConferenceYear', 'hasError'])
  },
  watch: {
    async $route(to, from) {
      if (to.path !== from.path) {
        await this.initializePage();
      }
    }
  },
  async created() {
    await this.initializePage();
  },
  methods: {
    ...mapActions(useConferenceStore, ['refreshConferenceYear']),
    formatDateTime,
    async initializePage(): Promise<void> {
      this.submit.reset();
      const conferencePageParams: ConferencePageParams = { conferenceID: this.conferenceid, year: this.year };
      const conferenceStore = useConferenceStore();
      await conferenceStore.initializeConferencePage(conferencePageParams);
    },
    async deleteMessage(message: ManagerMessageViewModel): Promise<void> {
      const request: DeleteConferenceManagerMessageRequest = {
        conferenceID: this.requiredConferenceYear.conference.conferenceID,
        year: this.requiredConferenceYear.year,
        messageID: message.messageID
      };

      const result = await this.submit.makeRequest(() => conferenceClient.deleteConferenceManagerMessage(request), 'Something went wrong when deleting the message.');
      if (!result.ok) {
        return;
      }

      await this.refreshConferenceYear();
    }
  }
});
</script>

<style scoped>
.delete-button {
  float: right;
}

.message-time {
  font-size: 1.25rem;
}
</style>
