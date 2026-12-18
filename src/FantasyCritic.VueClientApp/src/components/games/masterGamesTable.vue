<template>
  <div class="text-well table-controls">
    <!-- The page's own options, for which games are in the list, come first, set apart from the filters on that list -->
    <template v-if="$slots.context">
      <slot name="context"></slot>
      <hr class="table-controls-divider" />
    </template>

    <!-- What to show: on a phone one per line; from md the name and the dates share a line, and the tags, which grow with each one chosen, get one of their own -->
    <b-row class="g-3">
      <b-col cols="12" md="6">
        <b-form-group label="Name" label-for="name-filter-input" label-size="sm" class="mb-0">
          <b-form-input id="name-filter-input" v-model="nameFilter" type="search" placeholder="Type to Search" debounce="300" size="sm"></b-form-input>
        </b-form-group>
      </b-col>

      <b-col cols="12" class="order-md-last">
        <b-form-group label="Tags" label-for="tag-filter-input" label-size="sm" class="mb-0">
          <div class="tag-filter">
            <masterGameTagSelector id="tag-filter-input" v-model="tagFilter" include-system size="sm" class="tag-filter-selector" />
            <!-- With one tag or none, all and any are the same, so the choice waits for two. It stays in place so the field keeps its width. -->
            <b-form-radio-group
              id="tag-match-input"
              v-model="tagMatch"
              :options="tagMatchOptions"
              :disabled="tagFilter.length < 2"
              buttons
              button-variant="outline-primary"
              size="sm"
              class="tag-match" />
          </div>
        </b-form-group>
      </b-col>

      <b-col cols="12" md="6">
        <!-- A label like the others; it names the first date, and each date's own name says which end it is -->
        <b-form-group label="Release Date" label-for="release-date-from-input" label-size="sm" class="mb-0">
          <div class="release-date-range">
            <dateInput id="release-date-from-input" v-model="releaseDateFromFilter" :max="releaseDateToFilter ?? undefined" aria-label="From Date" class="form-control-sm" />
            <span aria-hidden="true">&ndash;</span>
            <dateInput id="release-date-to-input" v-model="releaseDateToFilter" :min="releaseDateFromFilter ?? undefined" aria-label="To Date" class="form-control-sm" />
          </div>
        </b-form-group>
      </b-col>
    </b-row>

    <!-- How many games the filters leave, and a way back to all of them once any is set. A status, so a screen reader hears the count change. -->
    <div class="filter-summary">
      <p v-if="anyFilterSet && !loading" id="result-count" role="status" class="mb-0">Matching Games: {{ filteredGames.length }} / {{ masterGames.length }}</p>
      <b-button v-if="anyFilterSet" id="clear-filters-button" variant="secondary" size="sm" @click="clearFilters">Reset Filters</b-button>
    </div>

    <hr class="table-controls-divider" />

    <!-- How to show it: sort and page size side by side from sm, with the pages to their right from md -->
    <b-row class="g-3 align-items-end">
      <b-col cols="12" sm="8" md="5" lg="4">
        <b-form-group v-slot="{ ariaDescribedby }" label="Sort" label-for="sort-by-select" label-size="sm" class="mb-0">
          <b-input-group size="sm">
            <b-form-select id="sort-by-select" v-model="sortKey" :options="sortOptions" :aria-describedby="ariaDescribedby" class="sort-key">
              <template #first>
                <option value="">-- none --</option>
              </template>
            </b-form-select>

            <b-form-select v-model="sortOrder" :disabled="!sortKey" :aria-describedby="ariaDescribedby" aria-label="Sort Direction" size="sm" class="sort-order">
              <option value="asc">Asc</option>
              <option value="desc">Desc</option>
            </b-form-select>
          </b-input-group>
        </b-form-group>
      </b-col>

      <b-col cols="12" sm="4" md="2">
        <b-form-group label="Per page" label-for="per-page-select" label-size="sm" class="mb-0">
          <b-form-select id="per-page-select" v-model="perPage" :options="pageOptions" size="sm"></b-form-select>
        </b-form-group>
      </b-col>

      <b-col cols="12" md="auto" class="ms-md-auto d-flex justify-content-center">
        <b-pagination v-model="currentPage" :total-rows="totalRows" :per-page="perPage" size="sm" class="my-0"></b-pagination>
      </b-col>
    </b-row>
  </div>

  <!-- Only when the filters leave nothing: a list that is empty to begin with, as for a year with no games yet, keeps its empty table. -->
  <loadingSpinner v-if="loading" />
  <p v-else-if="noGameMatches" id="no-matching-games" class="text-well no-matching-games">No matching games were found.</p>
  <template v-else>
    <b-table
      v-model:sort-by="sortBy"
      :items="filteredGames"
      :fields="gameFields"
      bordered
      :small="tableIsSmall"
      responsive
      :per-page="perPage"
      :current-page="currentPage"
      striped
      primary-key="masterGameID"
      sticky-header="1000px">
      <template #cell(gameName)="data">
        <masterGamePopover :master-game="data.item"></masterGamePopover>
      </template>
      <template #cell(maximumReleaseDate)="data">
        {{ getReleaseDate(data.item) }}
      </template>
      <template #cell(criticScore)="data">
        <a v-if="data.item.openCriticID && data.item.criticScore" :href="openCriticLink(data.item)" target="_blank">
          <strong>
            OpenCritic
            <font-awesome-icon icon="external-link-alt" />
          </strong>
        </a>
        <span v-else>--</span>
      </template>
      <template #cell(dateAdjustedHypeFactor)="data">
        <span v-if="showYearStats">{{ formatScore(data.item.dateAdjustedHypeFactor, 1) }}</span>
        <span v-if="!showYearStats">--</span>
      </template>
      <template #cell(projectedOrRealFantasyPoints)="data">
        <span v-if="data.item.fantasyPoints !== null">{{ formatScore(data.item.fantasyPoints, 1) }}</span>
        <span v-if="data.item.fantasyPoints === null && showYearStats" class="projected-text">~{{ formatScore(data.item.projectedFantasyPoints, 1) }}</span>
        <span v-if="data.item.fantasyPoints === null && !showYearStats" class="projected-text">--</span>
      </template>
      <template #cell(eligiblePercentStandardGame)="data">
        <span v-if="showYearStats">{{ formatPercent(data.item.eligiblePercentStandardGame, 1) }}</span>
        <span v-if="!showYearStats">--</span>
      </template>
      <template #cell(adjustedPercentCounterPick)="data">
        <template v-if="showYearStats">
          <span v-if="data.item.adjustedPercentCounterPick !== null">
            {{ formatPercent(data.item.adjustedPercentCounterPick, 1) }}
          </span>
          <span v-else>N/A</span>
        </template>
        <span v-if="!showYearStats">--</span>
      </template>
      <template #cell(tags)="data">
        <masterGameTagBadge v-for="tag in data.item.tags" :key="tag" :tag-name="tag" short></masterGameTagBadge>
      </template>
    </b-table>
    <b-pagination v-model="currentPage" :total-rows="totalRows" :per-page="perPage" align="fill" size="sm" class="my-0"></b-pagination>
  </template>
</template>

<script lang="ts">
import { defineComponent, type PropType } from 'vue';
import { useRoute, type LocationQuery, type LocationQueryRaw } from 'vue-router';
import type { BTableSortBy, BTableSortByOrder, TableField } from 'bootstrap-vue-next';

import type { MasterGameTagViewModel, MasterGameYearViewModel } from '@/api/clients';
import { formatMasterGameReleaseDate, numericComparer } from '@/globalFunctions';
import { useInterLeagueStore } from '@/store/interLeagueStore';
import { formatPercent, formatScore } from '@/utilities/formatters';
import { filtersFromQuery, masterGameFilterQueryKeys, masterGameMatchesFilters, queryFromFilters, sameQuery, type MasterGameFilters, type TagMatch } from '@/utilities/masterGameFilters';
import { openCriticLink } from '@/utilities/openCriticLinks';
import DateInput from '@/components/generic/dateInput.vue';
import LoadingSpinner from '@/components/generic/loadingSpinner.vue';
import MasterGamePopover from '@/components/shared/masterGamePopover.vue';
import MasterGameTagBadge from '@/components/shared/masterGameTagBadge.vue';
import MasterGameTagSelector from '@/components/shared/masterGameTagSelector.vue';
import { useMediaQuery } from '@/composables/useMediaQuery';

interface MasterGamesTableData {
  currentPage: number;
  perPage: number;
  sortBy: BTableSortBy[];
  nameFilter: string;
  tagFilter: MasterGameTagViewModel[];
  tagMatch: TagMatch;
  releaseDateFromFilter: string | null;
  releaseDateToFilter: string | null;
}

interface SortOption {
  text: string;
  value: string;
}

export default defineComponent({
  setup() {
    const gameFields: TableField<MasterGameYearViewModel>[] = [
      { key: 'gameName', label: 'Name', sortable: true, thClass: 'bg-primary' },
      { key: 'maximumReleaseDate', label: 'Release Date', sortable: true, thClass: 'bg-primary' },
      { key: 'criticScore', label: 'Critic Score Link', thClass: ['bg-primary', 'd-none', 'd-md-table-cell'], tdClass: ['d-none', 'd-md-table-cell'] },
      { key: 'dateAdjustedHypeFactor', label: 'Hype Factor', sortable: true, thClass: 'bg-primary', sortCompare: numericComparer },
      { key: 'projectedOrRealFantasyPoints', label: 'Points', sortable: true, thClass: 'bg-primary', sortCompare: numericComparer },
      {
        key: 'eligiblePercentStandardGame',
        label: '% Picked',
        sortable: true,
        thClass: ['bg-primary', 'd-none', 'd-md-table-cell'],
        tdClass: ['d-none', 'd-md-table-cell'],
        sortCompare: numericComparer
      },
      {
        key: 'adjustedPercentCounterPick',
        label: '% Counter Picked',
        sortable: true,
        thClass: ['bg-primary', 'd-none', 'd-lg-table-cell'],
        tdClass: ['d-none', 'd-lg-table-cell'],
        sortCompare: numericComparer
      },
      { key: 'tags', label: 'Tags', thClass: ['bg-primary', 'd-none', 'd-lg-table-cell'], tdClass: ['d-none', 'd-lg-table-cell'] }
    ];
    const pageOptions: number[] = [10, 50, 100, 1000];
    const tagMatchOptions: { text: string; value: TagMatch }[] = [
      { text: 'ALL', value: 'all' },
      { text: 'ANY', value: 'any' }
    ];

    const sortOptions: SortOption[] = gameFields
      .filter((f) => f.sortable)
      .map((f) => {
        return { text: f.label ?? f.key, value: f.key };
      });

    return {
      gameFields,
      pageOptions,
      tagMatchOptions,
      sortOptions,
      tableIsSmall: useMediaQuery('(max-width: 499.98px)'),
      // The page the filters' query string belongs to. Leaving it changes the route before this table goes, and the new page's query isn't ours.
      ownRouteName: useRoute().name
    };
  },
  components: {
    DateInput,
    LoadingSpinner,
    MasterGamePopover,
    MasterGameTagBadge,
    MasterGameTagSelector
  },
  props: {
    masterGames: { type: Array as PropType<MasterGameYearViewModel[]>, required: true },
    showYearStats: { type: Boolean, required: true },
    // While the page fetches a new list: the filters stay, and a spinner takes the table's place
    loading: { type: Boolean, default: false }
  },
  data(): MasterGamesTableData {
    return {
      currentPage: 1,
      perPage: 50,
      sortBy: [{ key: 'dateAdjustedHypeFactor', order: 'desc' }],
      nameFilter: '',
      tagFilter: [],
      tagMatch: 'all',
      releaseDateFromFilter: null,
      releaseDateToFilter: null
    };
  },
  computed: {
    filters(): MasterGameFilters {
      return { name: this.nameFilter, tagNames: this.tagFilter.map((x) => x.name), tagMatch: this.tagMatch, releaseDateFrom: this.releaseDateFromFilter, releaseDateTo: this.releaseDateToFilter };
    },
    filterQuery(): LocationQueryRaw {
      return queryFromFilters(this.filters);
    },
    // Filtered here rather than by the table, which runs its filter function only while its filter string is set
    filteredGames(): MasterGameYearViewModel[] {
      return this.masterGames.filter((game) => masterGameMatchesFilters(game, this.filters));
    },
    totalRows(): number {
      return this.filteredGames.length;
    },
    anyFilterSet(): boolean {
      return Object.keys(this.filterQuery).length > 0;
    },
    noGameMatches(): boolean {
      return this.masterGames.length > 0 && this.filteredGames.length === 0;
    },
    activeSort(): BTableSortBy | undefined {
      return this.sortBy.find((sort) => sort.order);
    },
    sortKey: {
      get(): string {
        return this.activeSort ? this.activeSort.key : '';
      },
      set(key: string) {
        this.sortBy = key ? [{ key, order: this.sortOrder }] : [];
      }
    },
    sortOrder: {
      get(): BTableSortByOrder {
        return this.activeSort ? this.activeSort.order : 'asc';
      },
      set(order: BTableSortByOrder) {
        this.sortBy = [{ key: this.sortKey, order }];
      }
    }
  },
  watch: {
    // A new list or new filters start from the first page.
    filteredGames() {
      this.currentPage = 1;
    },
    // Replaced, not pushed, so filtering adds no history: Back still leaves the page, and coming back restores the filters.
    filterQuery(filterQuery: LocationQueryRaw) {
      if (this.$route.name !== this.ownRouteName) {
        return;
      }

      const otherQuery = Object.fromEntries(Object.entries(this.$route.query).filter(([key]) => !(masterGameFilterQueryKeys as readonly string[]).includes(key)));
      const query = { ...otherQuery, ...filterQuery };
      if (!sameQuery(query, this.$route.query)) {
        this.$router.replace({ query });
      }
    },
    // As when the menu's Games link is followed from a filtered list
    '$route.query'(query: LocationQuery) {
      if (this.$route.name === this.ownRouteName) {
        this.applyQuery(query);
      }
    }
  },
  // A new year or league reloads the page's table, which comes back with the filters the URL kept.
  created() {
    this.applyQuery(this.$route.query);
  },
  methods: {
    clearFilters() {
      this.nameFilter = '';
      this.tagFilter = [];
      this.tagMatch = 'all';
      this.releaseDateFromFilter = null;
      this.releaseDateToFilter = null;
    },
    applyQuery(query: LocationQuery) {
      const allTags = useInterLeagueStore().allTags;
      const filters = filtersFromQuery(query, new Set(allTags.map((x) => x.name)));
      if (sameQuery(queryFromFilters(filters), this.filterQuery)) {
        return;
      }

      this.nameFilter = filters.name;
      this.tagFilter = filters.tagNames.flatMap((tagName) => allTags.filter((tag) => tag.name === tagName));
      this.tagMatch = filters.tagMatch;
      this.releaseDateFromFilter = filters.releaseDateFrom;
      this.releaseDateToFilter = filters.releaseDateTo;
    },
    formatPercent,
    formatScore,
    getReleaseDate(game: MasterGameYearViewModel): string {
      return formatMasterGameReleaseDate(game, false);
    },
    openCriticLink
  }
});
</script>
<style scoped>
.table-controls {
  margin-bottom: 15px;
  padding: 1rem;
}

/* A faint line between what to show and how to show it */
.filter-summary {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 0.5rem;
  min-height: 2rem;
  margin-top: 1rem;
}

.no-matching-games {
  text-align: center;
}

.table-controls-divider {
  margin: 1rem 0;
  border-color: var(--bs-border-color);
  opacity: 0.5;
}

.tag-filter {
  display: flex;
  align-items: flex-start;
  gap: 0.5rem;
}

/* The selector takes what the match choice leaves, and may shrink, so chips wrap rather than push the choice off the line */
.tag-filter-selector {
  flex: 1 1 auto;
  min-width: 0;
}

.tag-match {
  flex: 0 0 auto;
}

/* The two ends of the range share the line equally, a dash between them */
.release-date-range {
  display: flex;
  align-items: center;
  gap: 0.5rem;
}

.release-date-range > input {
  flex: 1 1 0;
  min-width: 0;
}

/* The direction keeps room for Desc; the column takes the rest */
.input-group > .sort-key {
  flex: 1 1 auto;
  min-width: 0;
}

.input-group > .sort-order {
  flex: 0 0 5.5rem;
}
</style>
