<template>
  <b-popover :title="title" teleport-to="body">
    <template #target>
      <span v-if="number" class="numbered-icon">
        <font-awesome-icon color="white" size="lg" :icon="icon" />
        {{ number }}
      </span>
      <font-awesome-icon v-else color="white" size="lg" :icon="icon" />
    </template>
    <slot></slot>
  </b-popover>
</template>

<script lang="ts">
import { defineComponent } from 'vue';

// An icon beside a game in a publisher's table, with what it means in a popover.
export default defineComponent({
  props: {
    icon: { type: String, required: true },
    title: { type: String, required: true },
    // Which one of several the icon is about, such as the draft.
    number: { type: Number, default: undefined }
  }
});
</script>

<style scoped>
.numbered-icon {
  display: inline-flex;
  align-items: center;
  color: white;
  font-weight: bold;
  margin-right: 5px;
}
</style>
