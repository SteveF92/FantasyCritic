<template>
  <section v-if="announcements.length" class="site-announcements" aria-label="Site announcements">
    <h2 v-if="showHeading" class="site-announcements-heading">
      Announcements
      <router-link :to="{ name: 'siteUpdates' }">(See All)</router-link>
      <b-link href="/api/general/siteannouncementsrss" class="site-announcements-rss-link" target="_blank" rel="noopener">(RSS)</b-link>
    </h2>
    <ul class="list-unstyled mb-0">
      <li v-for="item in announcements" :key="item.id" class="alert alert-secondary site-announcement mb-2">
        <div class="site-announcement-title">{{ item.title }}</div>
        <time v-if="item.postedAt" :datetime="item.postedAt" class="site-announcement-date">{{ formatPostedAt(item.postedAt) }}</time>
        <p class="site-announcement-body mb-1">{{ item.body }}</p>
        <b-link v-if="item.linkAddress && item.linkLabel" :href="item.linkAddress" class="site-announcement-link">{{ item.linkLabel }}</b-link>
      </li>
    </ul>
  </section>
</template>

<script lang="ts">
import { defineComponent, type PropType } from 'vue';
import { DateTime } from 'luxon';

import { SiteAnnouncementViewModel } from '@/api/clients';

const DISPLAY_ZONE = 'America/New_York';

export default defineComponent({
  name: 'SiteAnnouncementsWidget',
  props: {
    announcements: {
      type: Array as PropType<SiteAnnouncementViewModel[]>,
      required: true
    },
    showHeading: {
      type: Boolean,
      default: true
    }
  },
  methods: {
    formatPostedAt(iso: string): string {
      const dt = DateTime.fromISO(iso);
      if (!dt.isValid) {
        return iso;
      }
      return dt.setZone(DISPLAY_ZONE).toFormat('MMMM dd, yyyy');
    }
  }
});
</script>

<style scoped>
.site-announcements {
  margin-top: 0.75rem;
  margin-bottom: 0.35rem;
}

.site-announcements-heading {
  font-size: 1.1rem;
  font-weight: bold;
  margin-bottom: 0.5rem;
  text-align: center;
}

.site-announcements-rss-link {
  margin-left: 0.35rem;
}

@media (min-width: 992px) {
  .site-announcements-heading {
    text-align: left;
  }
}

.site-announcement {
  text-align: left;
}

.site-announcement-title {
  font-weight: bold;
}

.site-announcement-date {
  display: block;
  font-size: 0.85rem;
  margin-bottom: 0.25rem;
  color: rgba(255, 255, 255, 0.58);
}

.site-announcement-body {
  margin-bottom: 0;
  white-space: pre-wrap;
}

/* The brand orange, over _bootstrap-overrides' alert text color for links. */
.site-announcement .site-announcement-link {
  color: var(--bs-link-color);
  font-weight: 600;
  text-decoration: underline;
  text-underline-offset: 2px;
}

.site-announcement .site-announcement-link:hover,
.site-announcement .site-announcement-link:focus {
  color: var(--bs-link-hover-color);
}
</style>
