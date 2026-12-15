<template>
  <ul class="cover-art-container" role="list">
    <li v-for="gameSlot in gameSlots" :key="gameSlot.leagueSlot.leagueSlotID">
      <publisherCoverViewSlot :game-slot="gameSlot"></publisherCoverViewSlot>
    </li>
  </ul>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapState } from 'pinia';

import { usePublisherStore } from '@/store/publisherStore';
import PublisherCoverViewSlot from '@/components/league/gameTables/publisherCoverViewSlot.vue';

export default defineComponent({
  components: {
    PublisherCoverViewSlot
  },
  computed: {
    ...mapState(usePublisherStore, ['gameSlots'])
  }
});
</script>

<style scoped>
.cover-art-container {
  display: flex;
  flex-wrap: wrap;
  justify-content: center;
  gap: 6px;
  max-width: 1500px;
  margin: 0;
  padding: 0;
  list-style: none;
}
</style>
