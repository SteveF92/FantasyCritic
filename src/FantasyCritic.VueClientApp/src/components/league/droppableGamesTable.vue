<template>
  <b-table :items="games" :fields="gameFields" bordered small responsive striped>
    <template #cell(gameName)="data">
      <masterGamePopover v-if="data.item.masterGame" :master-game="data.item.masterGame"></masterGamePopover>
      <template v-else>{{ data.item.gameName }}</template>
      <template v-if="data.item.counterPick">{{ ' (Counter Pick)' }}</template>
    </template>
    <template #cell(masterGame.maximumReleaseDate)="data">
      {{ data.item.masterGame?.estimatedReleaseDate ?? data.item.estimatedReleaseDate ?? 'TBD' }}
      <template v-if="data.item.released">(Released)</template>
    </template>
    <template #cell(masterGame.dateAdjustedHypeFactor)="data">
      {{ data.item.masterGame ? formatScore(data.item.masterGame.dateAdjustedHypeFactor, 1) : 'N/A' }}
    </template>
    <template #cell(action)="data">
      <b-button :id="selectButtonID(data.item)" size="sm" variant="info" class="position-relative" @click="$emit('select', data.item)">
        Select
        <span class="visually-hidden">{{ data.item.gameName }}</span>
      </b-button>
    </template>
  </b-table>
</template>

<script lang="ts">
import { defineComponent, useId, type PropType } from 'vue';
import type { TableField } from 'bootstrap-vue-next';

import type { PublisherGameViewModel } from '@/api/clients';
import { numericComparer } from '@/globalFunctions';
import { formatScore } from '@/utilities/formatters';
import MasterGamePopover from '@/components/shared/masterGamePopover.vue';

// A publisher's own games, to choose one to drop. In the publisher's order until a heading is clicked.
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
      { key: 'action', label: 'Action', thClass: 'bg-primary' }
    ];

    return { gameFields, baseID: useId() };
  },
  components: {
    MasterGamePopover
  },
  props: {
    games: { type: Array as PropType<PublisherGameViewModel[]>, required: true }
  },
  emits: {
    select: (_game: PublisherGameViewModel) => true
  },
  methods: {
    formatScore,
    selectButtonID(game: PublisherGameViewModel): string {
      return `${this.baseID}-${game.publisherGameID}`;
    },
    focusGame(game: PublisherGameViewModel): void {
      document.getElementById(this.selectButtonID(game))?.focus();
    }
  }
});
</script>
