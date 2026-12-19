<template>
  <!-- From xl the filters are a column beside the table, always open; below it, a panel above the table that opens and closes -->
  <div class="master-games-layout" :class="{ 'filters-beside': filtersBeside }">
    <div class="text-well table-controls">
      <!-- Closed, the panel is one line: the button that opens it, what is set, the count and the way back to every game -->
      <div class="panel-summary">
        <b-button
          v-if="!filtersBeside"
          id="filter-panel-toggle"
          variant="secondary"
          size="sm"
          :aria-expanded="panelOpen ? 'true' : 'false'"
          aria-controls="filter-panel-body"
          @click="panelOpen = !panelOpen">
          <font-awesome-icon icon="sliders" />
          Search &amp; Filters
          <font-awesome-icon :icon="panelOpen ? 'chevron-up' : 'chevron-down'" />
        </b-button>

        <!-- With the panel open its controls say the same, so the chips are for when it is closed. The page's own come first, as its options do. -->
        <div v-if="!panelShown" class="filter-chips">
          <slot name="summary"></slot>
          <filterChip v-if="nameFilter" :label="`Name: ${nameFilter}`" @remove="nameFilter = ''" />
          <!-- The same choice as the panel's, ready to change, for the tags that follow it -->
          <b-form-radio-group
            v-if="tagFilter.length > 1"
            id="tag-match-summary-input"
            v-model="tagMatch"
            :options="tagMatchOptions"
            buttons
            button-variant="outline-primary"
            size="sm"
            class="tag-match-summary" />
          <masterGameTagBadge v-for="tag in tagFilter" :key="tag.name" :tag-name="tag.name" no-popover :remove="() => removeTag(tag.name)" />
          <filterChip v-if="releaseDateLabel" :label="`Release Date: ${releaseDateLabel}`" @remove="clearReleaseDates" />
        </div>

        <!-- A status, so a screen reader hears the count change -->
        <div v-if="anyFilterSet" class="filter-summary">
          <p v-if="!loading" id="result-count" role="status" class="mb-0">Matching Games: {{ filteredGames.length }} / {{ masterGames.length }}</p>
          <b-button id="clear-filters-button" variant="secondary" size="sm" @click="clearFilters">Reset Filters</b-button>
        </div>
      </div>

      <b-collapse id="filter-panel-body" :model-value="panelShown" @update:model-value="panelOpen = $event">
        <hr v-if="!filtersBeside || anyFilterSet" class="table-controls-divider" />

        <!-- The page's own options, for which games are in the list, come first, set apart from the filters on that list -->
        <template v-if="$slots.context">
          <slot name="context"></slot>
          <hr class="table-controls-divider" />
        </template>

        <!-- What to show: on a phone one per line; from md the name and the dates share a line, and the tags, which grow with each
         one chosen, get one of their own; in the column beside the table, one per line again -->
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
      </b-collapse>
    </div>

    <div class="master-games-main">
      <!-- Only when the filters leave nothing: a list that is empty to begin with, as for a year with no games yet, keeps its empty table. -->
      <loadingSpinner v-if="loading" />
      <p v-else-if="noGameMatches" id="no-matching-games" class="text-well no-matching-games">No matching games were found.</p>
      <template v-else>
        <!-- How to show it, on top of the table it shapes: each label beside its control, and the pages to the right from md -->
        <div class="table-toolbar">
          <div class="toolbar-field toolbar-sort">
            <label for="sort-by-select" class="col-form-label-sm">Sort</label>
            <b-input-group size="sm" class="sort-group">
              <b-form-select id="sort-by-select" v-model="sortKey" :options="sortOptions" class="sort-key">
                <template #first>
                  <option value="">-- none --</option>
                </template>
              </b-form-select>

              <b-form-select v-model="sortOrder" :disabled="!sortKey" aria-label="Sort Direction" size="sm" class="sort-order">
                <option value="asc">Asc</option>
                <option value="desc">Desc</option>
              </b-form-select>
            </b-input-group>
          </div>

          <div class="toolbar-field">
            <label for="per-page-select" class="col-form-label-sm">Per page</label>
            <b-form-select id="per-page-select" v-model="perPage" :options="pageOptions" size="sm" class="per-page"></b-form-select>
          </div>

          <b-pagination v-model="currentPage" :total-rows="totalRows" :per-page="perPage" size="sm" class="toolbar-pagination my-0"></b-pagination>
        </div>

        <!-- The scroll box is the window's height under the nav, so once scrolled to, the table fits the screen and its header stays in view -->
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
          sticky-header="calc(100vh - var(--top-nav-height, 0px))">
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
    </div>
  </div>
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
import FilterChip from '@/components/generic/filterChip.vue';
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
  panelOpen: boolean;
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
      filtersBeside: useMediaQuery('(min-width: 1200px)'),
      // The page the filters' query string belongs to. Leaving it changes the route before this table goes, and the new page's query isn't ours.
      ownRouteName: useRoute().name
    };
  },
  components: {
    DateInput,
    FilterChip,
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
      releaseDateToFilter: null,
      // Closed to begin with, even when the URL sets filters: their chips show what is applied
      panelOpen: false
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
    // Beside the table the filters are always shown; above it, only once opened
    panelShown(): boolean {
      return this.filtersBeside || this.panelOpen;
    },
    anyFilterSet(): boolean {
      return Object.keys(this.filterQuery).length > 0;
    },
    // The range as the panel shows it, an open end left blank
    releaseDateLabel(): string {
      if (!this.releaseDateFromFilter && !this.releaseDateToFilter) {
        return '';
      }

      return `${this.releaseDateFromFilter ?? ''} – ${this.releaseDateToFilter ?? ''}`.trim();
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
    removeTag(tagName: string) {
      this.tagFilter = this.tagFilter.filter((x) => x.name !== tagName);
    },
    clearReleaseDates() {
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
@media (min-width: 1200px) {
  .master-games-layout.filters-beside {
    display: grid;
    grid-template-columns: 18rem minmax(0, 1fr);
    gap: 1rem;
    align-items: start;
  }

  .filters-beside .table-controls {
    margin-bottom: 0;
  }

  /* Too narrow for the chosen tags beside the choice: the selector takes the column's width, the choice under it */
  .filters-beside .tag-filter {
    flex-direction: column;
    align-items: stretch;
  }

  .filters-beside .tag-match {
    align-self: flex-start;
  }

  /* The autocomplete keeps its chips to 70% of the field and cuts off what doesn't fit, which in the column is a long
     tag's name and its ×. Here they get the field's width, wrapping their words, and the typing space goes below them. */
  .filters-beside .tag-filter :deep(.b-autocomplete-anchor),
  .filters-beside .tag-filter :deep(.input-group) {
    flex-wrap: wrap;
  }

  .filters-beside .tag-filter :deep(.b-autocomplete-selection-tags) {
    flex: 1 1 100%;
    max-width: 100%;
    border-right: var(--bs-border-width) solid var(--bs-border-color);
    border-radius: var(--bs-border-radius) var(--bs-border-radius) 0 0;
  }

  /* The typing space under the chips: its own left border back, square where it meets them */
  .filters-beside .tag-filter :deep(.b-autocomplete-selection-tags ~ .b-autocomplete-input-wrapper .form-control) {
    border-left: var(--bs-border-width) solid var(--bs-border-color);
    border-top: 0;
    border-radius: 0 0 0 var(--bs-border-radius);
  }

  .filters-beside .tag-filter :deep(.b-autocomplete-selection-tags ~ button.b-autocomplete-trigger) {
    border-top: 0;
    border-radius: 0 0 var(--bs-border-radius) 0;
  }

  .filters-beside .tag-filter :deep(.b-autocomplete-selection-tags .badge) {
    white-space: normal;
    text-align: left;
  }

  /* Too narrow for the two dates side by side: one above the other, the dash between */
  .filters-beside .release-date-range {
    flex-direction: column;
    align-items: stretch;
    gap: 0.25rem;
  }

  .filters-beside .release-date-range > span {
    text-align: center;
    line-height: 1;
  }

  /* One control to a line in the column, the page's own options included, whatever widths their columns ask for */
  .filters-beside .table-controls :deep(.row > *) {
    flex: 0 0 100%;
    max-width: 100%;
  }
}
.table-controls {
  margin-bottom: 0.75rem;
  padding: 1rem;
}

/* The button, then the chips taking what is left, then the count and Reset at the end; on a narrow screen they wrap */
.panel-summary {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 0.5rem 1rem;
}

.filter-chips {
  display: flex;
  flex: 1 1 auto;
  flex-wrap: wrap;
  align-items: center;
  gap: 0.35rem;
  min-width: 0;
}

.filter-chips:empty {
  display: none;
}

/* Small enough to sit in the line of chips */
.tag-match-summary :deep(.btn) {
  padding: 0 0.4rem;
  font-size: 0.75rem;
}

.filter-summary {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 0.5rem 1rem;
  margin-left: auto;
}

.table-toolbar {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 0.5rem 1rem;
  margin-bottom: 0.5rem;
}

.toolbar-field {
  display: flex;
  align-items: center;
  gap: 0.5rem;
}

.toolbar-field > label {
  padding: 0;
  white-space: nowrap;
}

/* The sort takes the line on a phone, and a set width beside the page size from sm */
.toolbar-sort {
  flex: 1 1 100%;
}

.sort-group {
  flex: 1 1 auto;
}

.per-page {
  width: 5.5rem;
}

.toolbar-pagination {
  flex: 1 1 100%;
  justify-content: center;
}

@media (min-width: 576px) {
  .toolbar-sort {
    flex: 0 1 20rem;
  }
}

@media (min-width: 768px) {
  .toolbar-pagination {
    flex: 0 0 auto;
    margin-left: auto;
  }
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
