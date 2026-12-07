<template>
  <header class="page-header">
    <h1>Advanced Game Stats</h1>
  </header>

  <nav aria-label="Advanced game stats">
    <ul class="advanced-stats-nav" role="list">
      <li v-for="(section, index) in sections" :key="section.hash">
        <router-link
          :to="{ hash: '#' + section.hash }"
          class="advanced-stats-nav-link text-primary"
          :class="{ 'active-section': activeSection === section.hash }"
          :aria-current="activeSection === section.hash ? 'true' : undefined"
          >{{ section.label }}</router-link
        ><span v-if="index < sections.length - 1" class="advanced-stats-nav-sep" aria-hidden="true">|</span>
      </li>
    </ul>
  </nav>

  <div class="section-content">
    <longestTenuredGamesPanel v-if="activeSection === 'longestTenuredUnreleased'" :released="false"></longestTenuredGamesPanel>
    <longestTenuredGamesPanel v-else-if="activeSection === 'longestTenuredReleased'" :released="true"></longestTenuredGamesPanel>
    <mostDreamsDashedPanel v-else-if="activeSection === 'mostDreamsDashed'"></mostDreamsDashedPanel>
  </div>
</template>

<script lang="ts">
import { defineComponent } from 'vue';

import LongestTenuredGamesPanel from '@/components/gameStats/longestTenuredGamesPanel.vue';
import MostDreamsDashedPanel from '@/components/gameStats/mostDreamsDashedPanel.vue';

definePage({
  name: 'advancedGameStats',
  meta: {
    title: 'Advanced Game Stats',
    isPublic: true
  }
});

interface AdvancedStatsSection {
  hash: string;
  label: string;
}

const VALID_SECTIONS: string[] = ['longestTenuredUnreleased', 'longestTenuredReleased', 'mostDreamsDashed'];
const DEFAULT_SECTION = 'longestTenuredUnreleased';

export default defineComponent({
  setup() {
    const sections: AdvancedStatsSection[] = [
      { hash: 'longestTenuredUnreleased', label: 'Longest Tenured (Unreleased)' },
      { hash: 'longestTenuredReleased', label: 'Longest Tenured (Released)' },
      { hash: 'mostDreamsDashed', label: 'Most Dreams Dashed' }
    ];

    return { sections };
  },
  components: {
    LongestTenuredGamesPanel,
    MostDreamsDashedPanel
  },
  computed: {
    activeSection(): string {
      const hash = this.$route.hash ? this.$route.hash.replace('#', '') : '';
      return VALID_SECTIONS.includes(hash) ? hash : DEFAULT_SECTION;
    }
  }
});
</script>

<style scoped>
.advanced-stats-nav {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: center;
  gap: 0.35rem;
  margin-bottom: 1.5rem;
  padding-left: 0;
  list-style: none;
  font-size: 1.05rem;
}

.advanced-stats-nav-sep {
  margin-left: 0.35rem;
  color: var(--bs-gray-600);
  user-select: none;
}

.advanced-stats-nav-link {
  text-decoration: none;
}

.advanced-stats-nav-link.active-section {
  font-weight: bold;
  text-decoration: underline;
}

.section-content {
  margin-top: 0.5rem;
}
</style>
