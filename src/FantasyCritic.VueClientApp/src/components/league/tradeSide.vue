<template>
  <section class="trade-side" :aria-labelledby="`${baseID}-heading`">
    <h3 :id="`${baseID}-heading`" class="text-center">{{ heading }}</h3>

    <ul role="list" class="games">
      <li v-for="game in games" :key="game.publisherGameID" class="game">
        <masterGamePopover v-if="game.masterGame" :master-game="game.masterGame" hide-image>
          <tradeGameCover :master-game="game.masterGame" :counter-pick="game.counterPick"></tradeGameCover>
        </masterGamePopover>
        <button type="button" class="remove-button" :aria-label="`Remove ${game.gameName}`" :disabled="disabled" @click="removeGame(game)">
          <font-awesome-icon icon="times" class="me-0" />
        </button>
      </li>
    </ul>

    <b-button :id="`${baseID}-add`" variant="secondary" class="w-100 mb-3" :disabled="disabled || !canAddGame" @click="$emit('add')">Add Game</b-button>

    <label :for="`${baseID}-budget`" class="form-label">Budget (Current Budget: {{ formatCurrency(currentBudget, 0) }})</label>
    <ValidationField v-slot="{ errors }" :model-value="budget" :name="`${baseID}-budget`" label="Budget" :rules="`integer|min_value:0|max_value:${currentBudget}`" validate-on-mount>
      <input :id="`${baseID}-budget`" v-model.number="budget" type="number" min="0" class="form-control" :aria-describedby="`${baseID}-budget-error`" />
      <span :id="`${baseID}-budget-error`" class="text-danger">{{ errors[0] }}</span>
    </ValidationField>
  </section>
</template>

<script lang="ts">
import { defineComponent, useId, type PropType } from 'vue';

import type { PublisherGameViewModel } from '@/api/clients';
import { formatCurrency } from '@/utilities/formatters';
import TradeGameCover from '@/components/league/tradeGameCover.vue';
import MasterGamePopover from '@/components/shared/masterGamePopover.vue';

// What one publisher sends in a trade being proposed: its games, and the budget as its v-model.
export default defineComponent({
  setup() {
    return { baseID: `trade-side-${useId()}` };
  },
  components: {
    MasterGamePopover,
    TradeGameCover
  },
  props: {
    modelValue: { type: [Number, String] as PropType<number | ''>, required: true },
    heading: { type: String, required: true },
    games: { type: Array as PropType<PublisherGameViewModel[]>, required: true },
    canAddGame: { type: Boolean, required: true },
    currentBudget: { type: Number, required: true },
    // While the trade is being proposed.
    disabled: { type: Boolean, default: false }
  },
  emits: {
    'update:modelValue': (_value: number | '') => true,
    add: () => true,
    remove: (_game: PublisherGameViewModel) => true
  },
  computed: {
    budget: {
      get(): number | '' {
        return this.modelValue;
      },
      set(value: number | '') {
        this.$emit('update:modelValue', value);
      }
    }
  },
  methods: {
    formatCurrency,
    async removeGame(game: PublisherGameViewModel): Promise<void> {
      this.$emit('remove', game);
      // The button that had the focus is gone.
      await this.$nextTick();
      this.focusAddButton();
    },
    focusAddButton(): void {
      document.getElementById(`${this.baseID}-add`)?.focus();
    }
  }
});
</script>

<style scoped>
.trade-side {
  display: flex;
  flex-direction: column;
  min-width: 0;
}

/* Takes up what the other side's games need beyond its own, so what's below lines up on both sides. */
.games {
  flex-grow: 1;
  display: flex;
  flex-wrap: wrap;
  justify-content: center;
  align-content: flex-start;
  gap: 0.75rem;
  margin: 0 0 0.75rem;
  padding: 0;
  list-style: none;
}

.game {
  position: relative;
  width: 7rem;
}

.game :deep(.link-button) {
  width: 100%;
}

.remove-button {
  position: absolute;
  top: 0.25rem;
  right: 0.25rem;
  display: flex;
  justify-content: center;
  align-items: center;
  width: 2rem;
  height: 2rem;
  padding: 0;
  border: 1px solid white;
  border-radius: 50%;
  background-color: rgba(0, 0, 0, 0.75);
  color: white;
}

.remove-button:hover {
  background-color: var(--bs-danger);
}
</style>
