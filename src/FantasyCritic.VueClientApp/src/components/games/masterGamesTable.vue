<template>
  <div>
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
        :items="masterGames"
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
</template>

<script lang="ts">
import { defineComponent, type PropType } from 'vue';
import type { BTableSortBy, BTableSortByOrder, TableField } from 'bootstrap-vue-next';

import type { MasterGameYearViewModel } from '@/api/clients';
import { formatMasterGameReleaseDate, numericComparer } from '@/globalFunctions';
import { formatPercent, formatScore } from '@/utilities/formatters';
import { openCriticLink } from '@/utilities/openCriticLinks';
import LoadingSpinner from '@/components/generic/loadingSpinner.vue';
import MasterGamePopover from '@/components/shared/masterGamePopover.vue';
import MasterGameTagBadge from '@/components/shared/masterGameTagBadge.vue';
import { useMediaQuery } from '@/composables/useMediaQuery';

interface MasterGamesTableData {
  currentPage: number;
  perPage: number;
  sortBy: BTableSortBy[];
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

    const sortOptions: SortOption[] = gameFields
      .filter((f) => f.sortable)
      .map((f) => {
        return { text: f.label ?? f.key, value: f.key };
      });

    return {
      gameFields,
      pageOptions,
      sortOptions,
      tableIsSmall: useMediaQuery('(max-width: 499.98px)')
    };
  },
  components: {
    LoadingSpinner,
    MasterGamePopover,
    MasterGameTagBadge
  },
  props: {
    // The games the filters leave
    masterGames: { type: Array as PropType<MasterGameYearViewModel[]>, required: true },
    // How many games there are before any filter
    totalGames: { type: Number, required: true },
    showYearStats: { type: Boolean, required: true },
    // While the page fetches a new list, a spinner takes the table's place
    loading: { type: Boolean, default: false }
  },
  data(): MasterGamesTableData {
    return {
      currentPage: 1,
      perPage: 50,
      sortBy: [{ key: 'dateAdjustedHypeFactor', order: 'desc' }]
    };
  },
  computed: {
    totalRows(): number {
      return this.masterGames.length;
    },
    noGameMatches(): boolean {
      return this.totalGames > 0 && this.masterGames.length === 0;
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
    masterGames() {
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

/* The direction keeps room for Desc; the column takes the rest */
.input-group > .sort-key {
  flex: 1 1 auto;
  min-width: 0;
}

.input-group > .sort-order {
  flex: 0 0 5.5rem;
}
</style>
