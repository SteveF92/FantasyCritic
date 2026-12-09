<template>
  <section aria-label="Site announcements">
    <div class="announcements-header">
      <h2>Announcements</h2>
      <b-link href="/api/general/siteannouncementsrss" target="_blank" rel="noopener" aria-label="RSS feed" title="RSS feed">
        <font-awesome-icon icon="rss" />
      </b-link>
    </div>
    <siteAnnouncement :announcement="announcement" class="mb-0" />
    <div class="see-all">
      <router-link :to="{ name: 'siteUpdates' }">See all announcements</router-link>
    </div>
  </section>
</template>

<script lang="ts">
import { defineComponent, type PropType } from 'vue';

import type { SiteAnnouncementViewModel } from '@/api/clients';
import SiteAnnouncement from '@/components/shared/siteAnnouncement.vue';

export default defineComponent({
  components: {
    SiteAnnouncement
  },
  props: {
    announcement: { type: Object as PropType<SiteAnnouncementViewModel>, required: true }
  }
});
</script>

<style scoped>
/* The heading with the feed's icon beside it */
.announcements-header {
  display: flex;
  align-items: center;
  justify-content: center;
  gap: 0.5rem;
  margin-bottom: 0.5rem;
}

h2 {
  font-size: 1.1rem;
  font-weight: bold;
  margin-bottom: 0;
}

/* Under the latest announcement, where a reader who wants more looks next */
.see-all {
  margin-top: 0.5rem;
  text-align: right;
}
</style>
