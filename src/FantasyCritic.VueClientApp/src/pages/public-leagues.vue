<template>
  <div class="league-header">
    <h1 class="header">Public Leagues</h1>
    <div class="year-selector">
      <label for="public-leagues-year" class="visually-hidden">Year</label>
      <b-form-select id="public-leagues-year" v-model="selectedYear" :options="supportedYears" value-field="year" text-field="year" @update:model-value="fetchPublicLeaguesForYear" />
    </div>
  </div>
  <b-alert v-if="load.errorInfo" variant="danger" :model-value="true">{{ load.errorInfo }}</b-alert>
  <div v-if="publicLeagues.length > 0">
    <b-form-group class="mb-3">
      <label for="filter-input" class="form-label">Search by League Name</label>
      <b-input-group size="sm">
        <b-form-input id="filter-input" v-model="filter" type="search" placeholder="Type to Search"></b-form-input>
      </b-input-group>
    </b-form-group>

    <b-table
      id="public-leagues-table"
      v-model:sort-by="sortBy"
      :items="publicLeagues"
      :fields="leagueFields"
      bordered
      striped
      responsive
      :per-page="perPage"
      :current-page="currentPage"
      :filter="filter"
      :filterable="filterable"
      @filtered="onFiltered">
      <template #cell(leagueName)="data">
        <router-link :to="{ name: 'league', params: { leagueid: data.item.leagueID, year: selectedYear } }">{{ data.item.leagueName }}</router-link>
        <font-awesome-icon v-if="!data.item.anyDraftStarted" v-b-popover.hover.top="'This league has not started a draft yet for this year.'" icon="hourglass-half" class="not-started-icon" />
      </template>
    </b-table>
    <b-pagination v-model="currentPage" :total-rows="totalRows" :per-page="perPage" aria-controls="public-leagues-table"></b-pagination>
  </div>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapState } from 'pinia';
import { type BTableSortBy, type TableField } from 'bootstrap-vue-next';

import { leagueClient, type PublicLeagueYearViewModel } from '@/api/clients';
import { useInterLeagueStore } from '@/store/interLeagueStore';
import { useRequest } from '@/composables/useRequest';

definePage({
  name: 'publicLeagues',
  meta: {
    title: 'Public Leagues',
    isPublic: true
  }
});

interface PublicLeaguesData {
  perPage: number;
  currentPage: number;
  totalRows: number;
  filter: string;
  selectedYear: number;
  publicLeagues: PublicLeagueYearViewModel[];
  sortBy: BTableSortBy[];
}

export default defineComponent({
  setup() {
    const leagueFields: TableField<PublicLeagueYearViewModel>[] = [
      { key: 'leagueName', label: 'Name', sortable: true, thClass: 'bg-primary' },
      { key: 'numberOfFollowers', label: 'Number of Followers', sortable: true, thClass: 'bg-primary' }
    ];

    const filterable: (keyof PublicLeagueYearViewModel)[] = ['leagueName'];

    return { leagueFields, filterable, load: useRequest() };
  },
  data(): PublicLeaguesData {
    return {
      perPage: 10,
      currentPage: 1,
      totalRows: 1,
      filter: '',
      selectedYear: useInterLeagueStore().supportedYears.filter((x) => x.openForPlay)[0].year,
      publicLeagues: [],
      sortBy: [{ key: 'numberOfFollowers', order: 'desc' }]
    };
  },
  computed: {
    ...mapState(useInterLeagueStore, ['supportedYears'])
  },
  async created() {
    await this.fetchPublicLeaguesForYear();
  },
  methods: {
    onFiltered(filteredItems: readonly PublicLeagueYearViewModel[]) {
      // Trigger pagination to update the number of buttons/pages due to filtering
      this.totalRows = filteredItems.length;
      this.currentPage = 1;
    },
    async fetchPublicLeaguesForYear() {
      this.filter = '';
      //Cleared first, so a failure never leaves another year's leagues next to the error.
      this.publicLeagues = [];
      this.totalRows = 0;
      this.currentPage = 1;

      const result = await this.load.makeRequest(() => leagueClient.publicLeagues(this.selectedYear, null), 'Something went wrong when fetching public leagues.');
      if (!result.ok) {
        return;
      }

      this.publicLeagues = result.value;
      this.totalRows = result.value.length;
    }
  }
});
</script>

<style scoped>
.header {
  max-width: 80%;
}
.not-started-icon {
  margin-left: 8px;
  color: #888;
}
.league-header {
  display: flex;
  justify-content: space-between;
  flex-wrap: wrap;
}
.year-selector {
  width: 100px;
}
</style>
