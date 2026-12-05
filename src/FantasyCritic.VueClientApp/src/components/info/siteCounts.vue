<template>
  <b-alert v-if="load.errorInfo" variant="danger" :model-value="true">{{ load.errorInfo }}</b-alert>
  <loadingSpinner v-else-if="!siteCounts" />
  <dl v-else class="row counts-area bg-secondary mb-0">
    <div class="col-6 col-sm-3 site-count">
      <dt class="fs-4">Users Joined</dt>
      <dd class="fs-3 fw-bold">{{ formatThousands(siteCounts.userCount) }}</dd>
    </div>
    <div class="col-6 col-sm-3 site-count">
      <dt class="fs-4">Leagues Created</dt>
      <dd class="fs-3 fw-bold">{{ formatThousands(siteCounts.leagueCount) }}</dd>
    </div>
    <div class="col-6 col-sm-3 site-count">
      <dt class="fs-4">Unique Games</dt>
      <dd class="fs-3 fw-bold">{{ formatThousands(siteCounts.masterGameCount) }}</dd>
    </div>
    <div class="col-6 col-sm-3 site-count">
      <dt class="fs-4">Games Drafted</dt>
      <dd class="fs-3 fw-bold">{{ formatThousands(siteCounts.publisherGameCount) }}</dd>
    </div>
  </dl>
</template>

<script lang="ts">
import { defineComponent } from 'vue';

import { generalClient, SiteCountsViewModel } from '@/api/clients';
import { formatThousands } from '@/utilities/formatters';
import LoadingSpinner from '@/components/generic/loadingSpinner.vue';
import { useRequest } from '@/composables/useRequest';

interface SiteCountsState {
  siteCounts: SiteCountsViewModel | null;
}

export default defineComponent({
  setup() {
    return { load: useRequest() };
  },
  components: {
    LoadingSpinner
  },
  data(): SiteCountsState {
    return {
      siteCounts: null
    };
  },
  async created() {
    await this.fetchSiteCounts();
  },
  methods: {
    formatThousands,
    async fetchSiteCounts() {
      const result = await this.load.makeRequest(() => generalClient.siteCounts(), 'Something went wrong when fetching site statistics.');
      if (result.ok) {
        this.siteCounts = result.value;
      }
    }
  }
});
</script>

<style scoped>
.counts-area {
  text-align: center;
}

/* The count above its label, read label first. Reversed, flex-end is the top. */
.site-count {
  display: flex;
  flex-direction: column-reverse;
  justify-content: flex-end;
}
</style>
