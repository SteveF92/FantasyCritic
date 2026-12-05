<template>
  <section>
    <h2>{{ hallOfFameList.name }}</h2>
    <ul role="list" class="hall-of-fame-container">
      <li v-for="game in hallOfFameList.games" :key="`${game.masterGame.masterGameID}-${game.pickedBy.publisherID}`">
        <HallOfFameGame :hallOfFameGame="game"></HallOfFameGame>
      </li>
    </ul>
  </section>
</template>

<script lang="ts">
import { defineComponent, type PropType } from 'vue';

import type { HallOfFameGameListResponse } from '@/api/clients';
import HallOfFameGame from '@/components/leagueAllTimeStats/hallOfFameGame.vue';

export default defineComponent({
  components: {
    HallOfFameGame
  },
  props: {
    hallOfFameList: { type: Object as PropType<HallOfFameGameListResponse>, required: true }
  }
});
</script>

<style scoped>
.hall-of-fame-container {
  display: flex;
  flex-wrap: wrap;
  justify-content: center;
  gap: 6px;
  list-style: none;
  padding-left: 0;
  margin-bottom: 0;
}

.hall-of-fame-container > li {
  display: flex;
}
</style>
