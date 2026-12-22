<template>
  <b-dropdown class="section-dropdown" variant="outline-primary" toggle-class="section-dropdown-toggle" menu-class="w-100">
    <template #button-content>
      <span class="section-dropdown-title">{{ currentTitle }}</span>
      <sectionMarker :changed="othersHaveChanges" :problem="othersHaveProblem" for-other-sections />
    </template>
    <template v-for="(group, index) in groups" :key="index">
      <b-dropdown-divider v-if="index > 0"></b-dropdown-divider>
      <b-dropdown-header v-if="group.heading" tag="span">{{ group.heading }}</b-dropdown-header>
      <b-dropdown-item v-for="section in group.sections" :key="section.key" :to="section.to" :active="section.key === current" link-class="section-dropdown-link">
        <span>{{ section.title }}</span>
        <sectionMarker :changed="section.changed" :problem="section.problem" :on-primary="section.key === current" />
      </b-dropdown-item>
    </template>
  </b-dropdown>
</template>

<script lang="ts">
import { defineComponent, type PropType } from 'vue';

import SectionMarker from '@/components/generic/sectionMarker.vue';
import type { NavSection } from '@/components/generic/sectionNav.vue';

export interface NavSectionGroup {
  heading?: string;
  sections: NavSection[];
}

// sectionNav for a narrow screen. Closed, it names the current section, and marks that another one has unsaved changes
// or a problem.
export default defineComponent({
  components: {
    SectionMarker
  },
  props: {
    groups: { type: Array as PropType<NavSectionGroup[]>, required: true },
    current: { type: String, required: true }
  },
  computed: {
    sections(): NavSection[] {
      return this.groups.flatMap((group) => group.sections);
    },
    others(): NavSection[] {
      return this.sections.filter((section) => section.key !== this.current);
    },
    currentTitle(): string {
      return this.sections.find((section) => section.key === this.current)?.title ?? '';
    },
    othersHaveChanges(): boolean {
      return this.others.some((section) => section.changed);
    },
    othersHaveProblem(): boolean {
      return this.others.some((section) => section.problem);
    }
  }
});
</script>

<style scoped>
/* One of sectionNav's pills, as wide as the page. */
.section-dropdown :deep(.section-dropdown-toggle) {
  --bs-btn-bg: rgba(50, 50, 50, 0.6);
  --bs-btn-hover-bg: color-mix(in srgb, var(--bs-primary) 15%, rgba(50, 50, 50, 0.6));
  --bs-btn-hover-color: var(--bs-white);
  --bs-btn-active-bg: var(--bs-btn-hover-bg);
  --bs-btn-active-color: var(--bs-white);

  display: flex;
  justify-content: flex-start;
  gap: 0.5rem;
  width: 100%;
  padding: 0.5rem 0.75rem;
  text-transform: none;
}

/* The marker is about the other sections, so it's beside the caret rather than this one's name. */
.section-dropdown-title {
  margin-right: auto;
}

.section-dropdown :deep(.section-dropdown-link) {
  display: flex;
  justify-content: space-between;
  gap: 0.5rem;
  padding-block: 0.5rem;
}
</style>
