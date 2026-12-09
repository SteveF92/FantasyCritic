<template>
  <header class="page-header">
    <h1>Site updates</h1>
  </header>
  <b-alert v-if="load.errorInfo" variant="danger" :model-value="true">{{ load.errorInfo }}</b-alert>
  <loadingSpinner v-else-if="load.isBusy" />
  <div v-else class="text-well">
    <p v-if="!siteAnnouncements.length" class="mb-0">No site updates have been posted yet.</p>
    <ul v-else class="list-unstyled site-announcements" role="list">
      <li v-for="announcement in siteAnnouncements" :key="announcement.id">
        <siteAnnouncement :announcement="announcement" class="mb-2" />
      </li>
    </ul>
  </div>
</template>

<script lang="ts">
import { defineComponent } from 'vue';

import { generalClient, SiteAnnouncementViewModel } from '@/api/clients';
import LoadingSpinner from '@/components/generic/loadingSpinner.vue';
import SiteAnnouncement from '@/components/shared/siteAnnouncement.vue';
import { useRequest } from '@/composables/useRequest';

definePage({
  name: 'siteUpdates',
  meta: {
    title: 'Site Updates',
    isPublic: true
  }
});

export default defineComponent({
  setup() {
    return { load: useRequest() };
  },
  components: {
    LoadingSpinner,
    SiteAnnouncement
  },
  data() {
    return {
      siteAnnouncements: [] as SiteAnnouncementViewModel[]
    };
  },
  async created() {
    const result = await this.load.makeRequest(() => generalClient.siteAnnouncements(), 'Something went wrong when fetching site updates.');
    if (result.ok) {
      this.siteAnnouncements = result.value;
    }
  }
});
</script>

<style scoped>
.site-announcements {
  margin-top: 0.75rem;
  margin-bottom: 0.35rem;
}
</style>
