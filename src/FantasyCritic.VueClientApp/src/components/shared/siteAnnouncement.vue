<template>
  <article class="alert alert-secondary site-announcement">
    <div class="site-announcement-title">
      <template v-if="announcement.titleTag && titleAroundTag">
        {{ titleAroundTag.before }}<masterGameTagBadge :tag-name="announcement.titleTag" :label="titleAroundTag.tagged" placement="bottom" class="announcement-tag" />{{ titleAroundTag.after }}
      </template>
      <template v-else>{{ announcement.title }}</template>
    </div>
    <time v-if="announcement.postedAt" :datetime="announcement.postedAt" class="site-announcement-date">{{ postedAt }}</time>
    <p class="site-announcement-body mb-1">{{ announcement.body }}</p>
    <b-link v-if="announcement.linkAddress" :href="announcement.linkAddress" class="site-announcement-link">{{ announcement.linkLabel || announcement.linkAddress }}</b-link>
  </article>
</template>

<script lang="ts">
import { defineComponent, type PropType } from 'vue';
import { DateTime } from 'luxon';

import { SiteAnnouncementViewModel } from '@/api/clients';
import { getMatchingTag, splitTextAtTag, type TextAroundTag } from '@/utilities/masterGameTags';
import MasterGameTagBadge from '@/components/shared/masterGameTagBadge.vue';

const DISPLAY_ZONE = 'America/New_York';

export default defineComponent({
  components: {
    MasterGameTagBadge
  },
  props: {
    announcement: { type: Object as PropType<SiteAnnouncementViewModel>, required: true }
  },
  computed: {
    titleAroundTag(): TextAroundTag | null {
      if (!this.announcement.titleTag) {
        return null;
      }
      return splitTextAtTag(this.announcement.title, getMatchingTag(this.announcement.titleTag).readableName);
    },
    postedAt(): string {
      const dt = DateTime.fromISO(this.announcement.postedAt);
      if (!dt.isValid) {
        return this.announcement.postedAt;
      }
      return dt.setZone(DISPLAY_ZONE).toFormat('MMMM dd, yyyy');
    }
  }
});
</script>

<style scoped>
.site-announcement {
  text-align: left;
}

.site-announcement-title {
  font-weight: bold;
}

.announcement-tag :deep(.badge) {
  vertical-align: 1px;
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
  /* Without a label, it's the address. */
  overflow-wrap: anywhere;
}

.site-announcement .site-announcement-link:hover,
.site-announcement .site-announcement-link:focus {
  color: var(--bs-link-hover-color);
}
</style>
