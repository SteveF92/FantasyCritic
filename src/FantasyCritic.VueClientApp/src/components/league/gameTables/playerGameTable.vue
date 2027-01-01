<template>
  <b-table
    v-if="publisher && leagueYear"
    :items="tableItems"
    :fields="tableFields"
    bordered
    responsive
    striped
    v-model:sort-by="sortBy"
    :primary-key="getRowKey"
    :tbody-tr-class="publisherGameRowClass">
    <template #head(projectedFantasyPoints)>
      Projected points
      <b-popover placement="top" title="Projected Points" teleport-to="body">
        <template #target>
          <font-awesome-icon color="black" size="lg" icon="info-circle" />
        </template>
        <p>
          This is the amount of fantasy points that our algorithm believes this game will result in. If the game already has a critic score, then this was our final projection before the score came
          in.
        </p>
        <p>The number at the bottom is this player's projected final score, which is not the sum of all the numbers above it. Instead, it is the sum of three things:</p>
        <ul>
          <li>Any real points acquired from games that have already released.</li>
          <li>Expected points from games releasing soon (games that have a critic score but have not yet released).</li>
          <li>Projected points for any remaining games.</li>
        </ul>
      </b-popover>
    </template>

    <template #head(publisherGame.timestamp)>
      <template v-if="sortOrderMode && includeRemovedInSorted">Acquired/Dropped</template>
      <template v-else>Acquired</template>
    </template>

    <template #cell(publisherGame.gameName)="data">
      <gameNameColumn :league-year="leagueYear" :game-slot="data.item.slot" :publisher-game="data.item.publisherGame"></gameNameColumn>
    </template>

    <template #cell(publisherGame.masterGame.maximumReleaseDate)="data">
      <template v-if="data.item.publisherGame">
        {{ getReleaseDate(data.item.publisherGame) }}
      </template>
    </template>

    <template #cell(publisherGame.criticScore)="data">
      <template v-if="data.item.publisherGame">
        <template v-if="criticScoreIsIgnored(data.item.slot?.leagueSlot, data.item.publisherGame)">N/A</template>
        <template v-else>{{ formatScore(data.item.publisherGame.criticScore, 2) }}</template>
      </template>
    </template>

    <template #cell(projectedFantasyPoints)="data">~{{ formatScore(data.item.projectedFantasyPoints, 2) }}</template>

    <template #cell(publisherGame.fantasyPoints)="data">
      <template v-if="data.item.publisherGame">
        {{ formatScore(data.item.publisherGame.fantasyPoints, 2) }}
      </template>
      <template v-if="!data.item.publisherGame && data.item.slot?.leagueSlot.counterPick && leagueYear.supportedYear.finished">-15</template>
    </template>

    <template #cell(publisherGame.timestamp)="data">
      <template v-if="data.item.publisherGame">
        <publisherGameAcquiredMessage :publisher-game="data.item.publisherGame" :drafts="leagueYear.drafts" />
        <div v-if="data.item.publisherGame.removedTimestamp">{{ data.item.publisherGame.removedNote }} on {{ getRemovedDate(data.item.publisherGame) }}</div>
      </template>
    </template>

    <template #custom-foot>
      <b-tr>
        <b-th scope="row" class="total-description">Total Fantasy Points</b-th>
        <b-td></b-td>
        <b-td></b-td>
        <b-td class="average-critic-column">{{ formatScore(publisher.averageCriticScore, 2) }} (Average)</b-td>
        <b-td class="total-column projected-text bg-info">~{{ formatScore(publisher.totalProjectedPoints, 2) }}</b-td>
        <b-td class="total-column bg-success">{{ formatScore(publisher.totalFantasyPoints, 2) }}</b-td>
      </b-tr>
    </template>
  </b-table>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapState } from 'pinia';
import type { BTableSortBy, TableField, TableRowType, TableStrictClassValue } from 'bootstrap-vue-next';

import type { PublisherGameViewModel, PublisherSlotViewModel } from '@/api/clients';
import { formatPublisherGameReleaseDate, formatPublisherGameRemovedDate, numericComparer } from '@/globalFunctions';
import { usePublisherStore } from '@/store/publisherStore';
import { formatScore } from '@/utilities/formatters';
import { criticScoreIsIgnored, getEmptySlotStatus, isUnfillable } from '@/utilities/leagueSlots';
import GameNameColumn from '@/components/league/gameTables/gameNameColumn.vue';
import PublisherGameAcquiredMessage from '@/components/league/gameTables/publisherGameAcquiredMessage.vue';

type PlayerGameTableRow =
  | { key: string; slot: PublisherSlotViewModel; publisherGame: PublisherGameViewModel | undefined; projectedFantasyPoints: number | undefined }
  | { key: string; slot: null; publisherGame: PublisherGameViewModel; projectedFantasyPoints: undefined };

interface PlayerGameTableData {
  sortBy: BTableSortBy[];
}

export default defineComponent({
  components: {
    GameNameColumn,
    PublisherGameAcquiredMessage
  },
  data(): PlayerGameTableData {
    return {
      sortBy: []
    };
  },
  computed: {
    ...mapState(usePublisherStore, ['publisher', 'leagueYear', 'gameSlots', 'sortOrderMode', 'includeRemovedInSorted']),
    tableItems(): PlayerGameTableRow[] {
      if (!this.publisher || !this.gameSlots) {
        return [];
      }

      const slotRows: PlayerGameTableRow[] = this.gameSlots.map((x) => ({
        key: x.leagueSlot.leagueSlotID,
        slot: x,
        publisherGame: x.publisherGame,
        projectedFantasyPoints: x.projectedFantasyPoints
      }));

      if (!this.sortOrderMode) {
        return slotRows;
      }

      const slotsWithGames: PlayerGameTableRow[] = slotRows.filter((x) => !!x.publisherGame);
      if (!this.includeRemovedInSorted) {
        return slotsWithGames;
      }

      const formerGamesAsSlots: PlayerGameTableRow[] = this.publisher.formerGames.map((x) => ({ key: x.publisherGameID, slot: null, publisherGame: x, projectedFantasyPoints: undefined }));
      return slotsWithGames.concat(formerGamesAsSlots);
    },
    tableFields(): TableField<PlayerGameTableRow>[] {
      return [
        { key: 'publisherGame.gameName', label: 'Game Name', sortable: this.sortOrderMode, thClass: ['bg-primary', 'btable-player-table-header'], class: ['full-table-game-name-column'] },
        { key: 'publisherGame.masterGame.maximumReleaseDate', label: 'Release Date', sortable: this.sortOrderMode, thClass: ['bg-primary', 'btable-player-table-header', 'release-date-column'] },
        { key: 'publisherGame.timestamp', sortable: this.sortOrderMode, thClass: ['bg-primary', 'btable-player-table-header', 'acquired-column'] },
        {
          key: 'publisherGame.criticScore',
          label: 'Critic Score',
          sortable: this.sortOrderMode,
          thClass: ['bg-primary', 'btable-player-table-header'],
          class: ['numeric-column'],
          sortCompare: numericComparer
        },
        {
          key: 'projectedFantasyPoints',
          sortable: this.sortOrderMode,
          thClass: ['bg-primary', 'btable-player-table-header'],
          class: ['numeric-column', 'projected-text'],
          sortCompare: numericComparer
        },
        {
          key: 'publisherGame.fantasyPoints',
          label: 'Fantasy Points',
          sortable: this.sortOrderMode,
          thClass: ['bg-primary', 'btable-player-table-header'],
          class: ['numeric-column'],
          sortCompare: numericComparer
        }
      ];
    }
  },
  watch: {
    sortOrderMode: function (): void {
      if (!this.sortOrderMode) {
        this.sortBy = [];
      }
    }
  },
  methods: {
    criticScoreIsIgnored,
    formatScore,
    publisherGameRowClass(item: PlayerGameTableRow | null, type: TableRowType): TableStrictClassValue {
      if (!item || type !== 'row') {
        return '';
      }
      if (item.publisherGame && item.slot?.showWarningRow && !item.slot?.gameIsCancelled) {
        return ['btable-player-game-row', 'table-warning'];
      }
      if (item.slot && this.leagueYear && isUnfillable(getEmptySlotStatus(item.slot, this.leagueYear.drafts))) {
        return ['btable-player-game-row', 'unfillable-slot'];
      }

      return 'btable-player-game-row';
    },
    getRowKey(row: PlayerGameTableRow): string {
      return row.key;
    },
    getReleaseDate(publisherGame: PublisherGameViewModel): string {
      return formatPublisherGameReleaseDate(publisherGame, false);
    },
    getRemovedDate(publisherGame: PublisherGameViewModel): string {
      return formatPublisherGameRemovedDate(publisherGame);
    }
  }
});
</script>

<style scoped>
.total-description {
  text-align: right;
  vertical-align: middle;
  font-weight: bold;
}

.average-critic-column {
  text-align: center;
  vertical-align: middle;
  font-weight: bold;
}

.total-column {
  text-align: center;
  font-weight: bold;
  vertical-align: middle;
}

@media only screen and (max-width: 459px) {
  .average-critic-column {
    font-size: 14px;
  }

  .total-description {
    font-size: 14px;
  }

  .total-column {
    font-size: 20px;
  }
}

@media only screen and (min-width: 460px) {
  .average-critic-column {
    font-size: 20px;
  }

  .total-description {
    font-size: 20px;
  }

  .total-column {
    font-size: 25px;
  }
}

/* These classes are given to b-table through its fields and tbody-tr-class, so BTable renders them. */
:deep(.btable-player-game-row) {
  height: 40px;
}

:deep(.btable-player-game-row td),
:deep(th.btable-player-table-header) {
  padding: 0.3rem;
}

:deep(th.btable-player-table-header) {
  text-align: center;
  font-weight: bold;
}

:deep(.full-table-game-name-column) {
  min-width: 300px;
}

:deep(.release-date-column) {
  min-width: 200px;
}

:deep(.acquired-column) {
  min-width: 250px;
}

:deep(.numeric-column) {
  text-align: center;
  font-weight: bold;
  width: 80px;
}
</style>
