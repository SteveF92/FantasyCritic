<template>
  <div>
    <h3>{{ title }}</h3>
    <div class="mb-3">
      <label for="slotName" class="form-label">Slot Name (Optional)</label>
      <input id="slotName" :value="modelValue.slotName" type="text" class="form-control" :maxlength="maxSlotNameLength" @input="updateName" @change="trimName" />
    </div>
    <div v-if="!counterPick">
      <label for="slotRequiredTags" class="form-label">Required Tags</label>
      <masterGameTagSelector id="slotRequiredTags" :model-value="getMatchingTags(modelValue.requirements.requiredTags)" @update:model-value="updateTags"></masterGameTagSelector>
      <p class="tags-hint">
        If you choose more than one tag for a single slot, then a game only needs to have at least ONE of those tags, not all of them. You can use this to say "this game must be a remake or a
        remaster", for example.
      </p>
      <b-alert v-if="modelValue.requirements.requiredTags.includes('Port')" variant="danger" class="mt-3 mb-0" :model-value="true">
        Please, please, don't allow the tag 'Port'. These games very very rarely get new OpenCritic pages, so we usually end up assigning the points from the original game. You're free to allow the
        tag, but please be aware that this is an "unsupported" feature.
      </b-alert>
    </div>
  </div>
</template>

<script lang="ts">
import { defineComponent, type PropType } from 'vue';

import type { LeagueSlotRequest, MasterGameTagViewModel } from '@/api/clients';
import { getMatchingTags } from '@/utilities/masterGameTags';
import MasterGameTagSelector from '@/components/shared/masterGameTagSelector.vue';

export default defineComponent({
  setup() {
    // The length of the database column.
    const maxSlotNameLength = 50;
    return { maxSlotNameLength };
  },
  components: {
    MasterGameTagSelector
  },
  props: {
    modelValue: { type: Object as PropType<LeagueSlotRequest>, required: true },
    title: { type: String, required: true },
    counterPick: { type: Boolean }
  },
  emits: {
    'update:modelValue': (_value: LeagueSlotRequest) => true
  },
  methods: {
    getMatchingTags,
    updateName(event: Event): void {
      this.setName((event.target as HTMLInputElement).value);
    },
    trimName(event: Event): void {
      this.setName((event.target as HTMLInputElement).value.trim());
    },
    setName(slotName: string): void {
      this.$emit('update:modelValue', { ...this.modelValue, slotName: slotName || undefined });
    },
    updateTags(tags: MasterGameTagViewModel[]): void {
      this.$emit('update:modelValue', { ...this.modelValue, requirements: { ...this.modelValue.requirements, requiredTags: tags.map((tag) => tag.name) } });
    }
  }
});
</script>

<style scoped>
.tags-hint {
  margin: 0.5rem 0 0;
}
</style>
