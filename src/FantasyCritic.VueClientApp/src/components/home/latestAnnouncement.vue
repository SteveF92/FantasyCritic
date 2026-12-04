<template>
  <section aria-label="Site announcements">
    <h2>
      Announcements
      <router-link :to="{ name: 'siteUpdates' }">(See All)</router-link>
      <b-link href="/api/general/siteannouncementsrss" class="rss-link" target="_blank" rel="noopener">(RSS)</b-link>
    </h2>
    <siteAnnouncement :announcement="announcement" class="mb-0" />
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
h2 {
  font-size: 1.1rem;
  font-weight: bold;
  margin-bottom: 0.5rem;
  text-align: center;
}

.rss-link {
  margin-left: 0.35rem;
}

@media (min-width: 992px) {
  h2 {
    text-align: left;
  }
}
</style>
