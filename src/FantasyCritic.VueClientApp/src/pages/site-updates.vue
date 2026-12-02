<template>
  <h1>Site updates</h1>
  <hr />
  <div class="text-well">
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
import SiteAnnouncement from '@/components/shared/siteAnnouncement.vue';

definePage({
  name: 'siteUpdates',
  meta: {
    title: 'Site Updates',
    isPublic: true
  }
});

export default defineComponent({
  components: {
    SiteAnnouncement
  },
  data() {
    return {
      siteAnnouncements: [] as SiteAnnouncementViewModel[]
    };
  },
  async created() {
    try {
      this.siteAnnouncements = await generalClient.siteAnnouncements();
    } catch {
      this.siteAnnouncements = [];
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
