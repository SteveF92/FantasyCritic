<template>
  <!-- Beside the table it is always open; above it, it opens and closes -->
  <div class="text-well filter-panel" :class="{ 'filters-beside': filtersBeside }">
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

      <!-- With the panel open its controls say the same, so the chips are for when it is closed. The league's come first, as its options do. -->
      <div v-if="!panelShown" class="filter-chips">
        <template v-if="isPlusUser && selectedLeague">
          <filterChip :label="selectedLeague.leagueName" @remove="$emit('changeLeague', null)" />
          <filterChip v-if="eligibilityText" :label="eligibilityText" @remove="setLeagueFilters({ eligibility: null })" />
          <filterChip v-if="takenStatusText" :label="takenStatusText" @remove="setLeagueFilters({ takenStatus: null })" />
        </template>
        <filterChip v-if="filters.name" :label="`Name: ${filters.name}`" @remove="setFilters({ name: '' })" />
        <!-- The same choice as the panel's, ready to change, for the tags that follow it -->
        <b-form-radio-group
          v-if="filters.tagNames.length > 1"
          id="tag-match-summary-input"
          v-model="tagMatch"
          :options="tagMatchOptions"
          buttons
          button-variant="outline-primary"
          size="sm"
          class="tag-match-summary" />
        <masterGameTagBadge v-for="tagName in filters.tagNames" :key="tagName" :tag-name="tagName" no-popover :remove="() => removeTag(tagName)" />
        <filterChip v-if="releaseDateLabel" :label="`Release Date: ${releaseDateLabel}`" @remove="setFilters({ releaseDateFrom: null, releaseDateTo: null })" />
        <filterChip v-if="filters.unreleasedOnly" :label="unreleasedOnlyText" @remove="setFilters({ unreleasedOnly: false })" />
      </div>

      <!-- A status, so a screen reader hears the count change -->
      <div v-if="anyFilterSet" class="filter-summary">
        <p v-if="!loading" id="result-count" role="status" class="mb-0">Matching Games: {{ matchingGames }} / {{ totalGames }}</p>
        <b-button id="clear-filters-button" variant="secondary" size="sm" @click="$emit('resetFilters')">Reset Filters</b-button>
      </div>
    </div>

    <b-collapse id="filter-panel-body" :model-value="panelShown" @update:model-value="panelOpen = $event">
      <hr v-if="!filtersBeside || anyFilterSet" class="filter-panel-divider" />

      <!-- The league options, for which games are in the list, come first, set apart from the filters on any list -->
      <template v-if="isPlusUser">
        <b-row class="g-3">
          <b-col cols="12" md="6">
            <b-form-group label="View Games for League" label-for="master-games-league" label-size="sm" class="mb-0">
              <b-form-select id="master-games-league" v-model="league" size="sm">
                <template #first>
                  <option :value="null">-- none --</option>
                </template>
                <option v-for="option in leagues" :key="option.leagueID" :value="option">
                  {{ option.leagueName }}
                </option>
              </b-form-select>
            </b-form-group>
          </b-col>

          <template v-if="selectedLeague">
            <!-- Starts a new line, so the two groups of options sit side by side under the league -->
            <div class="w-100 d-none d-md-block mt-0"></div>

            <b-col cols="12" md="6">
              <b-form-group class="mb-0">
                <b-form-radio v-for="option in eligibilityOptions" :key="option.value" v-model="eligibility" :value="option.value">{{ option.text }}</b-form-radio>
              </b-form-group>
            </b-col>

            <!-- Only where the two groups are one above the other -->
            <b-col cols="12" class="d-md-none d-xl-block">
              <hr class="filter-panel-divider my-0" />
            </b-col>

            <b-col cols="12" md="6">
              <b-form-group class="mb-0">
                <b-form-radio v-for="option in takenStatusOptions" :key="option.value" v-model="takenStatus" :value="option.value">{{ option.text }}</b-form-radio>
              </b-form-group>
            </b-col>

            <b-col v-if="anyLeagueFilterSet" cols="12">
              <b-button variant="info" size="sm" @click="setLeagueFilters({ eligibility: null, takenStatus: null })">Clear League Filter</b-button>
            </b-col>
          </template>
        </b-row>
        <hr class="filter-panel-divider" />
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
              <masterGameTagSelector id="tag-filter-input" v-model="selectedTags" include-system size="sm" class="tag-filter-selector" />
              <!-- With one tag or none, all and any are the same, so the choice waits for two. It stays in place so the field keeps its width. -->
              <b-form-radio-group
                id="tag-match-input"
                v-model="tagMatch"
                :options="tagMatchOptions"
                :disabled="filters.tagNames.length < 2"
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
              <dateInput id="release-date-from-input" v-model="releaseDateFrom" :max="filters.releaseDateTo ?? undefined" aria-label="From Date" class="form-control-sm" />
              <span aria-hidden="true">&ndash;</span>
              <dateInput id="release-date-to-input" v-model="releaseDateTo" :min="filters.releaseDateFrom ?? undefined" aria-label="To Date" class="form-control-sm" />
            </div>
          </b-form-group>
          <b-form-checkbox id="unreleased-only-input" v-model="unreleasedOnly" class="mt-2">{{ unreleasedOnlyText }}</b-form-checkbox>
        </b-col>
      </b-row>
    </b-collapse>
  </div>
</template>

<script lang="ts">
import { defineComponent, type PropType } from 'vue';
import { mapState } from 'pinia';

import type { LeagueWithStatusViewModel, MasterGameTagViewModel } from '@/api/clients';
import { useAuthStore } from '@/store/authStore';
import { useInterLeagueStore } from '@/store/interLeagueStore';
import { queryFromFilters, type EligibilityFilter, type LeagueGameFilters, type MasterGameFilters, type TagMatch, type TakenStatusFilter } from '@/utilities/masterGameFilters';
import DateInput from '@/components/generic/dateInput.vue';
import FilterChip from '@/components/generic/filterChip.vue';
import MasterGameTagBadge from '@/components/shared/masterGameTagBadge.vue';
import MasterGameTagSelector from '@/components/shared/masterGameTagSelector.vue';
import { useMediaQuery } from '@/composables/useMediaQuery';

interface MasterGameFilterPanelData {
  panelOpen: boolean;
}

interface FilterOption<T> {
  value: T;
  text: string;
}

// The words of each option, once, for its control and for its chip while the panel is closed
const eligibilityOptions: FilterOption<EligibilityFilter>[] = [
  { value: 'eligibleOnly', text: 'Show only eligible games' },
  { value: 'eligibleInOpenSlotOnly', text: 'Show only games eligible in open slot' },
  { value: 'ineligibleOnly', text: 'Show only ineligible games' }
];

const takenStatusOptions: FilterOption<TakenStatusFilter>[] = [
  { value: 'taken', text: 'Show only games currently taken' },
  { value: 'notTaken', text: 'Show only games not currently taken' }
];

const unreleasedOnlyText = 'Show only unreleased games';

// The controls for the Master Games filters. The page holds the filters and applies them.
export default defineComponent({
  setup() {
    const tagMatchOptions: { text: string; value: TagMatch }[] = [
      { text: 'ALL', value: 'all' },
      { text: 'ANY', value: 'any' }
    ];

    return {
      tagMatchOptions,
      eligibilityOptions,
      takenStatusOptions,
      unreleasedOnlyText,
      filtersBeside: useMediaQuery('(min-width: 1200px)')
    };
  },
  components: {
    DateInput,
    FilterChip,
    MasterGameTagBadge,
    MasterGameTagSelector
  },
  props: {
    filters: { type: Object as PropType<MasterGameFilters>, required: true },
    // The league options, shown only to Plus users
    leagues: { type: Array as PropType<LeagueWithStatusViewModel[]>, required: true },
    selectedLeague: { type: Object as PropType<LeagueWithStatusViewModel | null>, default: null },
    leagueFilters: { type: Object as PropType<LeagueGameFilters>, required: true },
    // How many games the filters leave, out of how many
    matchingGames: { type: Number, required: true },
    totalGames: { type: Number, required: true },
    // While the page fetches a new list, there is no count to show
    loading: { type: Boolean, default: false }
  },
  emits: {
    // Only what changed, for the page to merge. Leaving the name box applies it at once, so two changes can come before the
    // prop follows the first, and a whole set of filters made from the prop would undo it.
    changeFilters: (_changes: Partial<MasterGameFilters>) => true,
    changeLeagueFilters: (_changes: Partial<LeagueGameFilters>) => true,
    changeLeague: (_league: LeagueWithStatusViewModel | null) => true,
    // Every filter, the league's included
    resetFilters: () => true
  },
  data(): MasterGameFilterPanelData {
    return {
      // Closed to begin with, even when the URL sets filters: their chips show what is applied
      panelOpen: false
    };
  },
  computed: {
    ...mapState(useAuthStore, ['isPlusUser']),
    league: {
      get(): LeagueWithStatusViewModel | null {
        return this.selectedLeague;
      },
      set(league: LeagueWithStatusViewModel | null) {
        this.$emit('changeLeague', league);
      }
    },
    eligibility: {
      get(): EligibilityFilter | null {
        return this.leagueFilters.eligibility;
      },
      set(eligibility: EligibilityFilter | null) {
        this.setLeagueFilters({ eligibility });
      }
    },
    takenStatus: {
      get(): TakenStatusFilter | null {
        return this.leagueFilters.takenStatus;
      },
      set(takenStatus: TakenStatusFilter | null) {
        this.setLeagueFilters({ takenStatus });
      }
    },
    nameFilter: {
      get(): string {
        return this.filters.name;
      },
      set(name: string) {
        this.setFilters({ name });
      }
    },
    // The filters hold the tags' names, and the selector takes the tags themselves
    selectedTags: {
      get(): MasterGameTagViewModel[] {
        const allTags = useInterLeagueStore().allTags;
        return this.filters.tagNames.flatMap((tagName) => allTags.filter((tag) => tag.name === tagName));
      },
      set(tags: MasterGameTagViewModel[]) {
        this.setFilters({ tagNames: tags.map((x) => x.name) });
      }
    },
    tagMatch: {
      get(): TagMatch {
        return this.filters.tagMatch;
      },
      set(tagMatch: TagMatch) {
        this.setFilters({ tagMatch });
      }
    },
    releaseDateFrom: {
      get(): string | null {
        return this.filters.releaseDateFrom;
      },
      set(releaseDateFrom: string | null) {
        this.setFilters({ releaseDateFrom });
      }
    },
    releaseDateTo: {
      get(): string | null {
        return this.filters.releaseDateTo;
      },
      set(releaseDateTo: string | null) {
        this.setFilters({ releaseDateTo });
      }
    },
    unreleasedOnly: {
      get(): boolean {
        return this.filters.unreleasedOnly;
      },
      set(unreleasedOnly: boolean) {
        this.setFilters({ unreleasedOnly });
      }
    },
    // Without a league its filters do nothing, whatever they were left at
    anyLeagueFilterSet(): boolean {
      return this.selectedLeague !== null && (this.leagueFilters.eligibility !== null || this.leagueFilters.takenStatus !== null);
    },
    anyFilterSet(): boolean {
      return this.anyLeagueFilterSet || Object.keys(queryFromFilters(this.filters)).length > 0;
    },
    eligibilityText(): string | undefined {
      return eligibilityOptions.find((x) => x.value === this.leagueFilters.eligibility)?.text;
    },
    takenStatusText(): string | undefined {
      return takenStatusOptions.find((x) => x.value === this.leagueFilters.takenStatus)?.text;
    },
    // Beside the table the filters are always shown; above it, only once opened
    panelShown(): boolean {
      return this.filtersBeside || this.panelOpen;
    },
    // The range as the panel shows it, an open end left blank
    releaseDateLabel(): string {
      const { releaseDateFrom, releaseDateTo } = this.filters;
      if (!releaseDateFrom && !releaseDateTo) {
        return '';
      }

      return `${releaseDateFrom ?? ''} – ${releaseDateTo ?? ''}`.trim();
    }
  },
  methods: {
    setFilters(changes: Partial<MasterGameFilters>) {
      this.$emit('changeFilters', changes);
    },
    removeTag(tagName: string) {
      this.setFilters({ tagNames: this.filters.tagNames.filter((x) => x !== tagName) });
    },
    setLeagueFilters(changes: Partial<LeagueGameFilters>) {
      this.$emit('changeLeagueFilters', changes);
    }
  }
});
</script>

<style scoped>
@media (min-width: 1200px) {
  .filter-panel.filters-beside {
    margin-bottom: 0;
  }

  /* Tighter than the panel above the table, so that with a league chosen the column fits a 1080p screen */
  .filters-beside :deep(.row) {
    --bs-gutter-y: 0.75rem;
  }

  .filters-beside :deep(.col-form-label-sm) {
    margin-bottom: 0;
  }

  .filters-beside .filter-panel-divider {
    margin: 0.75rem 0;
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

  /* One control to a line in the column, the league options included, whatever widths their columns ask for */
  .filters-beside :deep(.row > *) {
    flex: 0 0 100%;
    max-width: 100%;
  }
}

.filter-panel {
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

.filter-panel-divider {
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
</style>
