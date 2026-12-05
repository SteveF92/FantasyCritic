<template>
  <div class="hall-of-fame-game">
    <div class="game-image-area" :class="{ 'small-game-image-area': useSmallImages }">
      <masterGamePopover :master-game="masterGame" hide-image>
        <img v-if="ggCoverArtLink" :src="ggCoverArtLink" :alt="masterGame.gameName" class="game-image" />
        <span v-else class="game-text game-name">{{ masterGame.gameName }}</span>
      </masterGamePopover>
    </div>

    <div>
      <dl class="stats">
        <div v-for="(stat, statName) in hallOfFameGame.stats" :key="statName" class="game-text">
          <dt>{{ statName }}:</dt>
          <dd>{{ formatStat(stat) }}</dd>
        </div>
      </dl>
      <hr class="divider" />
      <div class="game-text">
        Picked by
        <router-link :to="{ name: 'publisher', params: { publisherid: hallOfFameGame.pickedBy.publisherID } }">
          {{ hallOfFameGame.pickedBy.playerName }}
        </router-link>
        in {{ hallOfFameGame.pickedBy.year }}
      </div>
    </div>
  </div>
</template>

<script lang="ts">
import { defineComponent, type PropType } from 'vue';

import type { HallOfFameGameResponse, HallOfFameGameStatResponse, MasterGameYearViewModel } from '@/api/clients';
import { formatMoney, roundNumber } from '@/globalFunctions';
import { getGGCoverArtLinkForGame } from '@/utilities/ggLinks';
import MasterGamePopover from '@/components/shared/masterGamePopover.vue';

export default defineComponent({
  components: {
    MasterGamePopover
  },
  props: {
    hallOfFameGame: { type: Object as PropType<HallOfFameGameResponse>, required: true }
  },
  computed: {
    masterGame(): MasterGameYearViewModel {
      return this.hallOfFameGame.masterGame;
    },
    useSmallImages(): boolean {
      if (window.innerWidth < 500) {
        return true;
      }

      return false;
    },
    ggCoverArtLink(): string | null {
      let width = 165;
      if (this.useSmallImages) {
        width = 125;
      }

      return getGGCoverArtLinkForGame(this.masterGame, width);
    }
  },
  methods: {
    formatStat(stat: HallOfFameGameStatResponse): unknown {
      const statValue = stat.stat;
      const statType = stat.statType;
      if (statValue === 'DNR' || statValue == 'None') {
        return statValue;
      }
      if (statType === 'Score' || statType === 'Factor') {
        return roundNumber(statValue, 2);
      }
      if (statType === 'Budget') {
        return formatMoney(statValue, 0);
      }

      return statValue;
    }
  }
});
</script>

<style scoped>
.hall-of-fame-game {
  border-radius: 5%;
  display: flex;
  flex-direction: column;
  align-items: center;
  background-color: #333333;
  padding: 12px;

  text-align: center;
  width: 200px;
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

.game-text {
  text-shadow:
    0 0 2px black,
    0 0 2px black,
    0 0 2px black,
    0 0 2px black;
  font-weight: bold;
  text-align: center;
  font-size: 1rem;
}

.game-name {
  display: block;
  color: white;
}

.stats {
  margin-bottom: 0;
}

.stats dt,
.stats dd {
  display: inline;
  margin: 0;
  font-weight: bold;
}

.stats dd::before {
  content: ' ';
}

.divider {
  margin-top: 5px;
  margin-bottom: 5px;
}
</style>
