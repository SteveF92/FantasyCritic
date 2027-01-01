<template>
  <div class="slot-area" :class="{ 'unfillable-slot': unfillable }" :style="getSlotBackground(gameSlot.leagueSlot)">
    <slotTypeBadge class="header-badge" :league-slot="gameSlot.leagueSlot" hide-background stretched></slotTypeBadge>
    <div class="game-image-area" :class="{ 'small-game-image-area': useSmallImages }">
      <masterGamePopover v-if="masterGame" :master-game="masterGame" hide-image>
        <img v-if="ggCoverArtLink" :src="ggCoverArtLink" :alt="masterGame.gameName" class="game-image" />
        <span v-else class="outlined-text game-text game-name">{{ masterGame.gameName }}</span>
      </masterGamePopover>
      <div v-else-if="game" class="outlined-text game-text game-name">{{ game.gameName }}</div>
      <template v-else>
        <div v-if="!unfillable" class="outlined-text game-text game-name">[Slot Empty]</div>
        <span v-if="emptySlotStatus" class="empty-slot-icon" :class="{ 'instead-of-game': unfillable }">
          <emptySlotIcon :status="emptySlotStatus" :counter-pick="gameSlot.leagueSlot.counterPick"></emptySlotIcon>
        </span>
      </template>
    </div>

    <div class="bottom-text-area">
      <template v-if="game">
        <template v-if="game.willRelease">
          <div class="outlined-text game-text">{{ formatPublisherGameReleaseDate(game, true) }}</div>
          <div v-if="criticScoreIsIgnored(gameSlot.leagueSlot, game)" class="outlined-text game-text">
            <template v-if="typeof game.fantasyPoints === 'number'">Points: {{ roundNumber(game.fantasyPoints, 2) }}</template>
            <template v-else>Score: N/A</template>
          </div>
          <div v-else-if="game.criticScore" class="outlined-text game-text">Score: {{ roundNumber(game.criticScore, 2) }}</div>
          <div v-else class="outlined-text game-text">
            <span v-show="!useSmallImages" class="projection-label">Projection:</span>
            <span v-show="useSmallImages" class="projection-label">Proj.</span>
            <span v-if="gameSlot.projectedFantasyPoints != null" class="projected-text">~{{ roundNumber(gameSlot.projectedFantasyPoints, 2) }}</span>
          </div>
        </template>
        <template v-else>
          <div v-if="leagueYear && !leagueYear.supportedYear.finished" class="outlined-text game-text">Will Not Release</div>
          <div v-else class="outlined-text game-text">Did Not Release</div>
        </template>
      </template>
    </div>
  </div>
</template>

<script lang="ts">
import { defineComponent, type PropType } from 'vue';
import { mapState } from 'pinia';

import type { MasterGameYearViewModel, PublisherGameViewModel, PublisherSlotViewModel } from '@/api/clients';
import { formatPublisherGameReleaseDate, roundNumber } from '@/globalFunctions';
import { usePublisherStore } from '@/store/publisherStore';
import { getGGCoverArtLinkForGame } from '@/utilities/ggLinks';
import { criticScoreIsIgnored, getEmptySlotStatus, getSlotBackground, isUnfillable, type EmptySlotStatus } from '@/utilities/leagueSlots';
import EmptySlotIcon from '@/components/league/gameTables/emptySlotIcon.vue';
import SlotTypeBadge from '@/components/league/gameTables/slotTypeBadge.vue';
import MasterGamePopover from '@/components/shared/masterGamePopover.vue';

export default defineComponent({
  components: {
    EmptySlotIcon,
    MasterGamePopover,
    SlotTypeBadge
  },
  props: {
    gameSlot: { type: Object as PropType<PublisherSlotViewModel>, required: true }
  },
  computed: {
    ...mapState(usePublisherStore, ['leagueYear']),
    useSmallImages(): boolean {
      if (window.innerWidth < 500) {
        return true;
      }

      return false;
    },
    game(): PublisherGameViewModel | undefined {
      return this.gameSlot.publisherGame;
    },
    emptySlotStatus(): EmptySlotStatus | undefined {
      return getEmptySlotStatus(this.gameSlot, this.leagueYear?.drafts ?? []);
    },
    unfillable(): boolean {
      return isUnfillable(this.emptySlotStatus);
    },
    masterGame(): MasterGameYearViewModel | undefined {
      if (!this.game) {
        return;
      }
      if (!this.game.masterGame) {
        return;
      }
      return this.game.masterGame;
    },
    ggCoverArtLink(): string | null {
      let width = 165;
      if (this.useSmallImages) {
        width = 125;
      }

      if (!this.masterGame) {
        return null;
      }

      return getGGCoverArtLinkForGame(this.masterGame, width);
    }
  },
  methods: {
    criticScoreIsIgnored,
    formatPublisherGameReleaseDate,
    getSlotBackground,
    roundNumber
  }
});
</script>

<style scoped>
.slot-area {
  border-radius: 5%;
  display: flex;
  flex-direction: column;
  align-items: center;
  padding-left: 12px;
  padding-right: 12px;
}

.game-text {
  font-weight: bold;
  text-align: center;
  font-size: 1rem;
}

.game-name {
  display: block;
  color: white;
  font-size: 1.5rem;
}

.game-image-area {
  width: 165px;
  height: 248px;
  display: flex;
  flex-direction: column;
  justify-content: center;
  align-items: center;
}

.small-game-image-area {
  width: 125px !important;
  height: 200px !important;
}

.game-image {
  display: block;
  margin: auto;
  border-radius: 5%;
}

.empty-slot-icon {
  font-size: 1.5rem;
}

.empty-slot-icon.instead-of-game {
  font-size: 3.75rem;
}

.small-game-image-area .empty-slot-icon.instead-of-game {
  font-size: 3rem;
}

/* Outlined like the slot's text, so that it shows on a light slot. */
.empty-slot-icon :deep(path) {
  stroke: black;
  stroke-width: 30px;
  paint-order: stroke;
}

.bottom-text-area {
  height: 50px;
  display: flex;
  flex-direction: column;
  justify-content: center;
}

.header-badge :deep(.mg-badge-text) {
  font-size: 20px;
}

.projection-label {
  margin-right: 2px;
}
</style>
