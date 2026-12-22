<template>
  <label for="leagueYearName" class="form-label">League Year Name (Optional)</label>
  <input
    id="leagueYearName"
    v-model="leagueYearName"
    name="League Year Name"
    type="text"
    class="form-control"
    placeholder="Leave blank to use the league name"
    aria-describedby="leagueYearName-hint" />
  <p id="leagueYearName-hint">
    If set, this name will be displayed instead of the league name for this specific year only. Some leagues like to have year-specific names as "flavor", but it's entirely optional.
  </p>
</template>
<script lang="ts">
import { defineComponent } from 'vue';

export default defineComponent({
  props: {
    modelValue: { type: String, required: true }
  },
  emits: {
    'update:modelValue': (_name: string) => true
  },
  computed: {
    leagueYearName: {
      get(): string {
        return this.modelValue;
      },
      set(name: string) {
        this.$emit('update:modelValue', name);
      }
    }
  }
});
</script>
<style scoped>
label {
  font-size: 18px;
}
</style>
