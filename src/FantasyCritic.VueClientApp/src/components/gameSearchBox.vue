<template>
  <form role="search" class="game-search-box" @submit.prevent="submitSearch">
    <label :for="inputID">Game Name</label>
    <div class="input-group">
      <input :id="inputID" v-model="name" type="text" class="form-control" />
      <b-button type="submit" variant="info" :disabled="!canSearch">Search Game</b-button>
    </div>
  </form>
</template>

<script lang="ts">
import { defineComponent, useId } from 'vue';

export default defineComponent({
  setup() {
    return { inputID: `game-search-${useId()}` };
  },
  props: {
    modelValue: { type: String, required: true },
    busy: { type: Boolean }
  },
  emits: {
    'update:modelValue': (_value: string) => true,
    search: (_name: string) => true
  },
  computed: {
    name: {
      get(): string {
        return this.modelValue;
      },
      set(value: string) {
        this.$emit('update:modelValue', value);
      }
    },
    trimmedName(): string {
      return this.modelValue.trim();
    },
    canSearch(): boolean {
      return !this.busy && this.trimmedName.length > 0;
    }
  },
  methods: {
    submitSearch() {
      if (this.canSearch) {
        this.$emit('search', this.trimmedName);
      }
    }
  }
});
</script>

<style scoped>
.game-search-box {
  margin-bottom: 15px;
}
</style>
