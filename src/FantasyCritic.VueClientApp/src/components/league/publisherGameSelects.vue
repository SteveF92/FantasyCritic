<template>
  <div class="mb-3">
    <label :for="`${baseID}-publisher`" class="form-label">Publisher</label>
    <b-form-select :id="`${baseID}-publisher`" v-model="publisherID" :disabled="disabled">
      <option v-for="publisher in requiredLeagueYear.publishers" :key="publisher.publisherID" :value="publisher.publisherID">{{ publisher.publisherName }}</option>
    </b-form-select>
  </div>
  <div v-if="modelValue.publisher" class="mb-3">
    <label :for="`${baseID}-game`" class="form-label">Game</label>
    <b-form-select :id="`${baseID}-game`" v-model="publisherGameID" :disabled="disabled">
      <option v-for="game in modelValue.publisher.games" :key="game.publisherGameID" :value="game.publisherGameID">{{ game.counterPick ? `${game.gameName} (Counter Pick)` : game.gameName }}</option>
    </b-form-select>
  </div>
</template>

<script lang="ts">
import { defineComponent, useId, type PropType } from 'vue';
import { mapState } from 'pinia';

import { useLeagueStore } from '@/store/leagueStore';
import type { PublisherGameChoice } from '@/types/publisherGameChoice';

// Chooses a game on someone's roster. Choosing another publisher clears the game.
export default defineComponent({
  setup() {
    return { baseID: `publisher-game-${useId()}` };
  },
  props: {
    modelValue: { type: Object as PropType<PublisherGameChoice>, required: true },
    disabled: { type: Boolean, default: false }
  },
  emits: {
    'update:modelValue': (_value: PublisherGameChoice) => true
  },
  computed: {
    ...mapState(useLeagueStore, ['requiredLeagueYear']),
    publisherID: {
      get(): string | null {
        return this.modelValue.publisher?.publisherID ?? null;
      },
      set(publisherID: string | null): void {
        const publisher = this.requiredLeagueYear.publishers.find((x) => x.publisherID === publisherID) ?? null;
        this.$emit('update:modelValue', { publisher, game: null });
      }
    },
    publisherGameID: {
      get(): string | null {
        return this.modelValue.game?.publisherGameID ?? null;
      },
      set(publisherGameID: string | null): void {
        const publisher = this.modelValue.publisher;
        this.$emit('update:modelValue', { publisher, game: publisher?.games.find((x) => x.publisherGameID === publisherGameID) ?? null });
      }
    }
  }
});
</script>
