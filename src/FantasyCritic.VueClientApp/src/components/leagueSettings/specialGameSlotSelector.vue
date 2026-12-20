<template>
  <div>
    <div class="alert alert-info">
      If you choose more than one tag for a single slot, then a game only needs to have at least ONE of those tags, not all of them. You can use this to say "this game must be a remake or a remaster",
      for example.
    </div>
    <b-alert v-if="showNoTagsWarning" variant="warning" :model-value="true">All of your special game slots should have at least one tag listed.</b-alert>
    <b-alert v-if="showPortDanger" variant="danger" :model-value="true">
      Please, please, don't allow the tag 'Port'. These games very very rarely get new OpenCritic pages, so we usually end up assigning the points from the original game. You're free to allow the tag,
      but please be aware that this is an "unsupported" feature.
    </b-alert>
    <section v-for="(specialSlot, index) in specialSlots" :key="specialSlot.key" class="special-game-slot">
      <div class="special-slot-header">
        <h3>Special Slot {{ index + 1 }}</h3>
        <b-button variant="danger" size="sm" @click="$emit('remove', specialSlot.key)">
          Remove
          <span class="visually-hidden">Special Slot {{ index + 1 }}</span>
        </b-button>
      </div>
      <label :for="`specialSlotTags-${index}`" class="visually-hidden">Tags for Special Slot {{ index + 1 }}</label>
      <masterGameTagSelector
        :id="`specialSlotTags-${index}`"
        :model-value="getMatchingTags(specialSlot.requiredTags)"
        @update:model-value="
          (tags) =>
            $emit(
              'update-tags',
              specialSlot.key,
              tags.map((tag) => tag.name)
            )
        "></masterGameTagSelector>
    </section>
    <div>
      <b-button variant="primary" :disabled="!canAdd" @click="$emit('add')">Add Special Slot</b-button>
    </div>
  </div>
</template>

<script lang="ts">
import { defineComponent, type PropType } from 'vue';

import { getMatchingTags } from '@/utilities/masterGameTags';
import MasterGameTagSelector from '@/components/shared/masterGameTagSelector.vue';

interface SpecialSlotRow {
  key: number;
  requiredTags: string[];
}

export default defineComponent({
  components: {
    MasterGameTagSelector
  },
  props: {
    specialSlots: { type: Array as PropType<SpecialSlotRow[]>, required: true },
    canAdd: { type: Boolean, required: true }
  },
  emits: {
    add: () => true,
    remove: (_key: number) => true,
    'update-tags': (_key: number, _requiredTags: string[]) => true
  },
  computed: {
    showNoTagsWarning(): boolean {
      return this.specialSlots.some((x) => x.requiredTags.length === 0);
    },
    showPortDanger(): boolean {
      return this.specialSlots.some((x) => x.requiredTags.some((y) => y === 'Port'));
    }
  },
  methods: {
    getMatchingTags
  }
});
</script>

<style scoped>
.special-game-slot {
  background: #404040;
  border-radius: 10px;
  padding: 10px;
  margin-bottom: 15px;
}
.special-slot-header {
  width: 100%;
  display: flex;
  justify-content: space-between;
  margin-bottom: 5px;
}
</style>
