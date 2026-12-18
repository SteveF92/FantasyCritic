<template>
  <multiselect :id="id" v-model="computedModelValue" :options="tagOptions" key-field="name" label-field="readableName" placeholder="Add Tags" :size="size">
    <template #tag="{ option, remove }">
      <masterGameTagBadge :tag-name="option.name" :remove="remove"></masterGameTagBadge>
    </template>
  </multiselect>
</template>

<script lang="ts">
import { defineComponent, type PropType } from 'vue';
import type { Size } from 'bootstrap-vue-next';

import type { MasterGameTagViewModel } from '@/api/clients';
import { useInterLeagueStore } from '@/store/interLeagueStore';
import Multiselect from '@/components/generic/multiselect.vue';
import MasterGameTagBadge from '@/components/shared/masterGameTagBadge.vue';

export default defineComponent({
  components: {
    Multiselect,
    MasterGameTagBadge
  },
  props: {
    modelValue: { type: Array as PropType<MasterGameTagViewModel[]>, required: true },
    id: { type: String, default: undefined },
    includeSystem: { type: Boolean },
    size: { type: String as PropType<Size>, default: undefined }
  },
  emits: {
    'update:modelValue': (_value: MasterGameTagViewModel[]) => true
  },
  computed: {
    tagOptions(): MasterGameTagViewModel[] {
      const interLeagueStore = useInterLeagueStore();
      if (this.includeSystem) {
        return interLeagueStore.allTags;
      }
      return interLeagueStore.allTags.filter((x) => !x.systemTagOnly);
    },
    computedModelValue: {
      get(): MasterGameTagViewModel[] {
        return this.modelValue;
      },
      set(newValue: MasterGameTagViewModel[]): void {
        this.$emit('update:modelValue', newValue);
      }
    }
  }
});
</script>
