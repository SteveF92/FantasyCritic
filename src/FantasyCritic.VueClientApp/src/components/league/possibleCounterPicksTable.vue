<template>
  <div>
    <b-pagination v-model="currentPage" :total-rows="possibleGames.length" :per-page="perPage" :aria-controls="tableID"></b-pagination>

    <b-table :id="tableID" v-model:sort-by="sortBy" :items="possibleGames" :fields="gameFields" :per-page="perPage" :current-page="currentPage" bordered small responsive striped>
      <template #cell(gameName)="data">
        <masterGamePopover v-if="data.item.masterGame" :master-game="data.item.masterGame"></masterGamePopover>
        <template v-else>{{ data.item.gameName }}</template>
      </template>
      <template #cell(masterGame.maximumReleaseDate)="data">
        <div v-if="data.item.masterGame" :class="{ 'text-danger': data.item.released }" class="release-date">
          <span>{{ data.item.masterGame.estimatedReleaseDate }}</span>
          <span v-if="data.item.released" class="release-date-qualifier">(Released)</span>
        </div>
        <div v-else class="release-date">{{ data.item.estimatedReleaseDate || 'TBD' }}</div>
      </template>
      <template #cell(masterGame.dateAdjustedHypeFactor)="data">
        {{ data.item.masterGame ? formatScore(data.item.masterGame.dateAdjustedHypeFactor, 1) : 'N/A' }}
      </template>
      <template #cell(action)="data">
        <b-button :id="selectButtonID(data.item.publisherGameID)" size="sm" variant="info" class="position-relative" @click="selectGame(data.item)">
          Select
          <span class="visually-hidden">{{ data.item.gameName }}</span>
        </b-button>
      </template>
    </b-table>
  </div>
</template>

<script lang="ts">
import { defineComponent, useId, type PropType } from 'vue';
import type { BTableSortBy, TableField } from 'bootstrap-vue-next';

import type { PublisherGameViewModel } from '@/api/clients';
import { numericComparer } from '@/globalFunctions';
import { formatScore } from '@/utilities/formatters';
import MasterGamePopover from '@/components/shared/masterGamePopover.vue';

interface PossibleCounterPicksTableData {
  perPage: number;
  currentPage: number;
  sortBy: BTableSortBy[];
}

export default defineComponent({
  setup() {
    const gameFields: TableField<PublisherGameViewModel>[] = [
      { key: 'gameName', label: 'Name', sortable: true, thClass: 'bg-primary' },
      { key: 'masterGame.maximumReleaseDate', label: 'Release Date', sortable: true, thClass: 'bg-primary' },
      {
        key: 'masterGame.dateAdjustedHypeFactor',
        label: 'Hype Factor',
        sortable: true,
        thClass: ['bg-primary', 'd-none', 'd-lg-table-cell'],
        tdClass: ['d-none', 'd-lg-table-cell'],
        sortCompare: numericComparer
      },
      { key: 'publisherName', label: 'Owned By', sortable: true, thClass: ['bg-primary', 'd-none', 'd-lg-table-cell'], tdClass: ['d-none', 'd-lg-table-cell'] },
      { key: 'action', label: 'Action', thClass: 'bg-primary' }
    ];

    return { gameFields, tableID: `possible-counter-picks-table-${useId()}` };
  },
  components: {
    MasterGamePopover
  },
  props: {
    modelValue: { type: Object as PropType<PublisherGameViewModel | null>, default: null },
    possibleGames: { type: Array as PropType<PublisherGameViewModel[]>, required: true }
  },
  emits: {
    'update:modelValue': (_value: PublisherGameViewModel) => true
  },
  data(): PossibleCounterPicksTableData {
    return {
      perPage: 10,
      currentPage: 1,
      sortBy: [{ key: 'gameName', order: 'asc' }]
    };
  },
  methods: {
    formatScore,
    selectGame(publisherGame: PublisherGameViewModel): void {
      this.$emit('update:modelValue', publisherGame);
    },
    selectButtonID(publisherGameID: string): string {
      return `${this.tableID}-${publisherGameID}`;
    },
    focusGame(publisherGameID: string): void {
      document.getElementById(this.selectButtonID(publisherGameID))?.focus();
    }
  }
});
</script>

<style scoped>
.release-date {
  font-weight: bold;
}

.release-date-qualifier {
  margin-left: 5px;
}
</style>
