<template>
  <nav class="section-nav" :aria-labelledby="heading ? headingId : undefined">
    <h2 v-if="heading" :id="headingId" class="section-nav-heading">{{ heading }}</h2>
    <ul class="section-nav-list">
      <li v-for="section in sections" :key="section.key">
        <router-link v-slot="{ href, navigate }" :to="section.to" custom>
          <a :href="href" class="section-nav-link" :class="{ current: section.key === current }" :aria-current="section.key === current ? 'page' : undefined" @click="navigate">
            <span>{{ section.title }}</span>
            <span v-if="section.problem" class="section-nav-marker problem">
              <font-awesome-icon icon="exclamation-triangle" aria-hidden="true" />
              <span class="visually-hidden">STEVEWRITES</span>
            </span>
            <span v-else-if="section.changed" class="section-nav-marker changed">
              <font-awesome-icon icon="pen" aria-hidden="true" />
              <span class="visually-hidden">STEVEWRITES</span>
            </span>
          </a>
        </router-link>
      </li>
    </ul>
  </nav>
</template>

<script lang="ts">
import { defineComponent, useId, type PropType } from 'vue';
import type { RouteLocationRaw } from 'vue-router';

export interface NavSection {
  key: string;
  title: string;
  to: RouteLocationRaw;
  changed?: boolean;
  problem?: boolean;
}

// One group of links, headed or not, to a page's sections, marking those with unsaved changes or a problem. router-link's own
// aria-current ignores the query, where the section is, so the page says which one is current.
export default defineComponent({
  props: {
    // Without one, the page gives the nav an aria-label.
    heading: { type: String, default: undefined },
    sections: { type: Array as PropType<NavSection[]>, required: true },
    current: { type: String, required: true }
  },
  setup() {
    return { headingId: useId() };
  }
});
</script>

<style scoped>
/* The site's outlined pills, on grey so they stand out from the page's pattern: wrapping rows above the content on a
   narrow screen, a column beside it on a wide one. */
.section-nav-heading {
  margin: 0 0 0.5rem;
  font-size: 1rem;
  font-weight: bold;
}

.section-nav-list {
  display: flex;
  flex-wrap: wrap;
  gap: 0.5rem;
  margin: 0;
  padding: 0;
  list-style: none;
}

.section-nav-link {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 0.5rem;
  padding: 0.5rem 0.75rem;
  border: 1px solid var(--bs-primary);
  border-radius: 0.4rem;
  background-color: rgba(50, 50, 50, 0.6);
  color: var(--bs-white);
  font-weight: bolder;
  text-decoration: none;
}

.section-nav-link:hover {
  background-color: color-mix(in srgb, var(--bs-primary) 15%, rgba(50, 50, 50, 0.6));
}

.section-nav-link:focus-visible {
  outline: 2px solid var(--bs-white);
  outline-offset: 2px;
}

.section-nav-marker svg {
  margin-right: 0;
}

.problem {
  color: var(--bs-warning);
}

.changed {
  color: var(--bs-primary);
}

.section-nav-link.current {
  background-color: var(--bs-primary);
  color: black;
}

.current .section-nav-marker {
  color: inherit;
}

@media (min-width: 992px) {
  .section-nav-list {
    flex-direction: column;
    flex-wrap: nowrap;
  }
}
</style>
