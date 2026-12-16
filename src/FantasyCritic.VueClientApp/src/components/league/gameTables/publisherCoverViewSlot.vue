<template>
  <div class="slot-area" :style="slotColor">
    <slotTypeBadge class="header-badge" :game-slot="gameSlot" hide-background></slotTypeBadge>
    <div class="game-image-area" :class="{ 'small-game-image-area': useSmallImages }">
      <masterGamePopover v-if="masterGame" :master-game="masterGame" hide-image>
        <img v-if="ggCoverArtLink" :src="ggCoverArtLink" :alt="masterGame.gameName" class="game-image" />
        <span v-else class="outlined-text game-text game-name">{{ masterGame.gameName }}</span>
      </masterGamePopover>
      <div v-else-if="game" class="outlined-text game-text game-name">{{ game.gameName }}</div>
      <div v-else class="outlined-text game-text game-name">[Slot Empty]</div>
    </div>

    <div class="bottom-text-area">
      <template v-if="game">
        <template v-if="game.willRelease">
          <div class="outlined-text game-text">{{ formatPublisherGameReleaseDate(game, true) }}</div>
          <div v-if="game.criticScore" class="outlined-text game-text">Score: {{ roundNumber(game.criticScore, 2) }}</div>
          <div v-if="!game.criticScore" class="outlined-text game-text">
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
import { defineComponent, type CSSProperties, type PropType } from 'vue';
import { mapState } from 'pinia';

import type { MasterGameYearViewModel, PublisherGameViewModel, PublisherSlotViewModel } from '@/api/clients';
import { formatPublisherGameReleaseDate, roundNumber } from '@/globalFunctions';
import { usePublisherStore } from '@/store/publisherStore';
import { getGGCoverArtLinkForGame } from '@/utilities/ggLinks';
import { slotHasRequirements } from '@/utilities/leagueSlots';
import { getMatchingTag, getMultiBadgeColor } from '@/utilities/masterGameTags';
import SlotTypeBadge from '@/components/league/gameTables/slotTypeBadge.vue';
import MasterGamePopover from '@/components/shared/masterGamePopover.vue';

export default defineComponent({
  components: {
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
    },
    slotColor(): CSSProperties {
      if (this.gameSlot.leagueSlot.counterPick) {
        return {
          backgroundColor: '#aa1e1e'
        };
      }

      if (!slotHasRequirements(this.gameSlot.leagueSlot.requirements)) {
        return {
          backgroundColor: '#cccccc'
        };
      }

      if (this.gameSlot.leagueSlot.requirements.requiredTags.length === 1) {
        const singleTag = getMatchingTag(this.gameSlot.leagueSlot.requirements.requiredTags[0]);
        return {
          backgroundColor: '#' + singleTag.badgeColor
        };
      }

      return getMultiBadgeColor(this.gameSlot.leagueSlot.requirements.requiredTags);
    }
  },
  methods: {
    formatPublisherGameReleaseDate,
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
