<template>
  <span class="trade-game-cover">
    <img v-if="coverArtLink" :src="coverArtLink" alt="" loading="lazy" class="cover" />
    <span v-else class="cover no-cover"><font-awesome-icon icon="gamepad" size="2x" class="me-0" /></span>
    <span class="name">{{ masterGame.gameName }}</span>
    <span v-if="counterPick" class="name">(Counter Pick)</span>
  </span>
</template>

<script lang="ts">
import { defineComponent, type PropType } from 'vue';

import type { MasterGameYearViewModel } from '@/api/clients';
import { getGGCoverArtLinkForGame } from '@/utilities/ggLinks';

// A game's cover over its name. All phrasing content, to go in a button.
export default defineComponent({
  props: {
    masterGame: { type: Object as PropType<MasterGameYearViewModel>, required: true },
    counterPick: { type: Boolean, required: true }
  },
  computed: {
    coverArtLink(): string | null {
      return getGGCoverArtLinkForGame(this.masterGame, 165);
    }
  }
});
</script>

<style scoped>
.trade-game-cover {
  display: flex;
  flex-direction: column;
  align-items: center;
}

.cover {
  width: 100%;
  aspect-ratio: 2 / 3;
  margin-bottom: 0.25rem;
  border-radius: 5%;
  object-fit: cover;
}

.no-cover {
  display: flex;
  justify-content: center;
  align-items: center;
  background-color: var(--bs-tertiary-bg);
  color: var(--bs-body-color);
}

.name {
  max-width: 100%;
  overflow-wrap: break-word;
  font-size: 0.875rem;
  line-height: 1.25;
  text-align: center;
}
</style>
