<template>
  <div class="text-well table-controls">
    <!-- What to show: on a phone one per line; at md name and date share a line above the tags; at lg all three share one -->
    <b-row class="g-3">
      <b-col cols="12" md="6" lg="3">
        <b-form-group label="Name" label-for="name-filter-input" label-size="sm" class="mb-0">
          <b-form-input id="name-filter-input" v-model="nameFilter" type="search" placeholder="Type to Search" debounce="300" size="sm"></b-form-input>
        </b-form-group>
      </b-col>

      <b-col cols="12" lg="6" class="order-md-last order-lg-0">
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

      <b-col cols="12" md="6" lg="3">
        <b-form-group label="Release Date" label-for="release-date-filter-input" label-size="sm" class="mb-0">
          <dateInput id="release-date-filter-input" v-model="releaseDateFilter" class="form-control-sm" />
        </b-form-group>
      </b-col>
    </b-row>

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

<script lang="ts">
import { defineComponent, type PropType } from 'vue';
import type { BTableSortBy, BTableSortByOrder, TableField } from 'bootstrap-vue-next';

import type { MasterGameTagViewModel, MasterGameYearViewModel } from '@/api/clients';
import { formatMasterGameReleaseDate, numericComparer } from '@/globalFunctions';
import { formatPercent, formatScore } from '@/utilities/formatters';
import { masterGameMatchesFilters, type TagMatch } from '@/utilities/masterGameFilters';
import { openCriticLink } from '@/utilities/openCriticLinks';
import DateInput from '@/components/generic/dateInput.vue';
import MasterGamePopover from '@/components/shared/masterGamePopover.vue';
import MasterGameTagBadge from '@/components/shared/masterGameTagBadge.vue';
import MasterGameTagSelector from '@/components/shared/masterGameTagSelector.vue';

interface MasterGamesTableData {
  currentPage: number;
  perPage: number;
  sortBy: BTableSortBy[];
  nameFilter: string;
  tagFilter: MasterGameTagViewModel[];
  tagMatch: TagMatch;
  releaseDateFilter: string | null;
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
      sortOptions
    };
  },
  components: {
    DateInput,
    MasterGamePopover,
    MasterGameTagBadge,
    MasterGameTagSelector
  },
  props: {
    masterGames: { type: Array as PropType<MasterGameYearViewModel[]>, required: true },
    showYearStats: { type: Boolean, required: true }
  },
  data(): MasterGamesTableData {
    return {
      currentPage: 1,
      perPage: 50,
      sortBy: [{ key: 'dateAdjustedHypeFactor', order: 'desc' }],
      nameFilter: '',
      tagFilter: [],
      tagMatch: 'all',
      releaseDateFilter: null
    };
  },
  computed: {
    // Filtered here rather than by the table, which runs its filter function only while its filter string is set
    filteredGames(): MasterGameYearViewModel[] {
      const filters = { name: this.nameFilter, tagNames: this.tagFilter.map((x) => x.name), tagMatch: this.tagMatch, releaseDate: this.releaseDateFilter };
      return this.masterGames.filter((game) => masterGameMatchesFilters(game, filters));
    },
    totalRows(): number {
      return this.filteredGames.length;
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
    },
    tableIsSmall(): boolean {
      if (window.innerWidth < 500) {
        return true;
      }

      return false;
    }
  },
  watch: {
    // A new list or new filters start from the first page. The filters stay when the list changes, as for another league.
    filteredGames() {
      this.currentPage = 1;
    }
  },
  methods: {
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

/* The direction keeps room for Desc; the column takes the rest */
.input-group > .sort-key {
  flex: 1 1 auto;
  min-width: 0;
}

.input-group > .sort-order {
  flex: 0 0 5.5rem;
}
</style>
