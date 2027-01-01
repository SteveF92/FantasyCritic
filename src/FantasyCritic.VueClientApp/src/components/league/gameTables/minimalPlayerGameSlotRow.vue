<template>
  <tr :class="{ 'table-warning': gameSlot.showWarningRow, 'unfillable-slot': unfillable, 'align-middle': modelLine }" class="minimal-game-row">
    <td v-if="showsBadge" class="badge-cell">
      <slotTypeBadge :league-slot="gameSlot.leagueSlot" stretched></slotTypeBadge>
    </td>
    <td :colspan="showsBadge ? 1 : 2" :class="{ 'beside-badge': showsBadge }">
      <gameNameColumn hide-badge :league-year="leagueYear" :publisher-game="game" :game-slot="gameSlot" :model-line="modelLine"></gameNameColumn>
    </td>
    <td class="score-column">
      <template v-if="scoreColumnMode === 'RealScore'">
        <template v-if="ignoresCriticScore">N/A</template>
        <template v-else>{{ formatScore(game?.criticScore, decimalsToShow) }}</template>
      </template>
    </td>
    <td class="score-column" :class="{ 'projected-text': showProjectedScore }">
      <template v-if="scoreColumnMode === 'RealScore'">{{ formatScore(game?.fantasyPoints, decimalsToShow) }}</template>
      <template v-else-if="scoreColumnMode === 'ProjectedPoints'">~{{ formatScore(gameSlot.projectedFantasyPoints, decimalsToShow) }}</template>
      <template v-else>{{ emptySlotScore }}</template>
    </td>
  </tr>
</template>

<script lang="ts">
import { defineComponent, type PropType } from 'vue';
import { mapState } from 'pinia';

import type { PublisherGameViewModel, PublisherSlotViewModel } from '@/api/clients';
import { useAuthStore } from '@/store/authStore';
import type { GameTableLeagueYear } from '@/types/gameTableLeagueYear';
import { formatScore } from '@/utilities/formatters';
import { criticScoreIsIgnored, getEmptySlotStatus, isUnfillable } from '@/utilities/leagueSlots';
import type { ModelSlotLine } from '@/utilities/modelPublisher';
import GameNameColumn from '@/components/league/gameTables/gameNameColumn.vue';
import SlotTypeBadge from '@/components/league/gameTables/slotTypeBadge.vue';

type ScoreColumnMode = 'RealScore' | 'ProjectedPoints' | 'Empty';

export default defineComponent({
  components: {
    GameNameColumn,
    SlotTypeBadge
  },
  props: {
    gameSlot: { type: Object as PropType<PublisherSlotViewModel>, required: true },
    leagueYear: { type: Object as PropType<GameTableLeagueYear>, required: true },
    showProjections: { type: Boolean },
    modelLine: { type: Object as PropType<ModelSlotLine>, default: undefined }
  },
  computed: {
    ...mapState(useAuthStore, ['decimalsToShow']),
    game(): PublisherGameViewModel | undefined {
      return this.gameSlot.publisherGame;
    },
    unfillable(): boolean {
      return isUnfillable(getEmptySlotStatus(this.gameSlot, this.leagueYear.drafts));
    },
    showsBadge(): boolean {
      return this.leagueYear.settings.hasSpecialSlots || this.gameSlot.leagueSlot.counterPick;
    },
    ignoresCriticScore(): boolean {
      return !!this.game && criticScoreIsIgnored(this.gameSlot.leagueSlot, this.game);
    },
    // Bonus points of 0 are a result too.
    hasPoints(): boolean {
      return !!this.game?.fantasyPoints || typeof this.game?.manualBonusFantasyPoints === 'number';
    },
    scoreColumnMode(): ScoreColumnMode {
      const hasCriticScore = !!this.game?.criticScore && !this.ignoresCriticScore;
      if (this.game && (this.hasPoints || !this.game.willRelease || hasCriticScore || this.game.released || this.leagueYear.supportedYear.finished)) {
        return 'RealScore';
      }
      if (this.showProjections) {
        return 'ProjectedPoints';
      }

      return 'Empty';
    },
    showProjectedScore(): boolean {
      return this.showProjections && !(this.game && (this.hasPoints || !this.game.willRelease));
    },
    emptySlotScore(): string {
      if (this.gameSlot.leagueSlot.counterPick && this.leagueYear.supportedYear.finished) {
        return '-15';
      }

      return '';
    }
  },
  methods: {
    formatScore
  }
});
</script>

<style scoped>
.minimal-game-row {
  height: 35px;
}

.minimal-game-row td {
  font-size: 10pt;
}

/* As narrow as the widest badge. */
.minimal-game-row td.badge-cell {
  width: 1px;
  border-right: 0;
}

.minimal-game-row td.beside-badge {
  border-left: 0;
}

.score-column {
  width: 30px;
  text-align: center;
  font-weight: bold;
  height: 20px;
  line-height: 20px;
}
</style>
