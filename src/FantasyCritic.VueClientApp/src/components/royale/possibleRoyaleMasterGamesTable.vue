<template>
  <div>
    <b-pagination v-model="currentPage" :total-rows="rows" :per-page="perPage" aria-controls="possible-royale-master-games-table"></b-pagination>

    <b-table id="possible-royale-master-games-table" small bordered striped responsive :items="possibleGames" :fields="gameFields" :per-page="perPage" :current-page="currentPage">
      <template #cell(masterGame.gameName)="data">
        <masterGamePopover :master-game="data.item.masterGame"></masterGamePopover>
      </template>
      <template #cell(masterGame.maximumReleaseDate)="data">
        <div :class="{ 'text-danger': data.item.masterGame.isReleased }" class="release-date">
          <span>{{ data.item.masterGame.estimatedReleaseDate }}</span>
          <span v-if="data.item.masterGame.isReleased">(Released)</span>
        </div>
      </template>
      <template #cell(masterGame.dateAdjustedHypeFactor)="data">
        {{ formatScore(data.item.masterGame.dateAdjustedHypeFactor, 1) }}
      </template>
      <template #cell(status)="data">
        <statusBadge :possible-master-game="data.item" strip-that></statusBadge>
      </template>
      <template #cell(cost)="data">
        {{ formatCurrency(data.item.cost) }}
      </template>
      <template #cell(action)="data">
        <b-button :id="selectButtonID(data.item.masterGame.masterGameID)" size="sm" variant="info" class="position-relative" @click="selectGame(data.item)">
          Select
          <span class="visually-hidden">{{ data.item.masterGame.gameName }}</span>
        </b-button>
      </template>
    </b-table>
  </div>
</template>
<script lang="ts">
import { defineComponent, type PropType } from 'vue';
import type { TableField } from 'bootstrap-vue-next';

import type { PossibleRoyaleMasterGameViewModel } from '@/api/clients';
import { numericComparer } from '@/globalFunctions';
import { formatCurrency, formatScore } from '@/utilities/formatters';
import MasterGamePopover from '@/components/shared/masterGamePopover.vue';
import StatusBadge from '@/components/shared/statusBadge.vue';

interface PossibleRoyaleMasterGamesTableData {
  currentPage: number;
}

export default defineComponent({
  setup() {
    const perPage: number = 10;
    const gameFields: TableField<PossibleRoyaleMasterGameViewModel>[] = [
      { key: 'masterGame.gameName', label: 'Name', sortable: true, thClass: 'bg-primary' },
      { key: 'masterGame.maximumReleaseDate', label: 'Release Date', sortable: true, thClass: 'bg-primary' },
      {
        key: 'masterGame.dateAdjustedHypeFactor',
        label: 'Hype Factor',
        sortable: true,
        thClass: ['bg-primary', 'd-none', 'd-lg-table-cell'],
        tdClass: ['d-none', 'd-lg-table-cell'],
        sortCompare: numericComparer
      },
      { key: 'cost', label: 'Cost', sortable: true, thClass: 'bg-primary', sortCompare: numericComparer },
      { key: 'status', label: 'Status', thClass: ['bg-primary', 'd-none', 'd-lg-table-cell'], tdClass: ['d-none', 'd-lg-table-cell'] },
      { key: 'action', label: 'Action', thClass: 'bg-primary' }
    ];

    return { perPage, gameFields };
  },
  components: {
    StatusBadge,
    MasterGamePopover
  },
  props: {
    modelValue: { type: Object as PropType<PossibleRoyaleMasterGameViewModel | null>, default: null },
    possibleGames: { type: Array as PropType<PossibleRoyaleMasterGameViewModel[]>, required: true }
  },
  emits: {
    'update:modelValue': (_possibleRoyaleGame: PossibleRoyaleMasterGameViewModel | null) => true
  },
  data(): PossibleRoyaleMasterGamesTableData {
    return {
      currentPage: 1
    };
  },
  computed: {
    rows(): number {
      return this.possibleGames.length;
    }
  },
  methods: {
    formatCurrency,
    formatScore,
    selectButtonID(masterGameID: string): string {
      return `possible-royale-game-${masterGameID}`;
    },
    selectGame(possibleRoyaleGame: PossibleRoyaleMasterGameViewModel): void {
      this.$emit('update:modelValue', possibleRoyaleGame);
    },
    focusGame(masterGameID: string): void {
      document.getElementById(this.selectButtonID(masterGameID))?.focus();
    }
  }
});
</script>
<style scoped>
.release-date {
  font-weight: bold;
}
</style>
