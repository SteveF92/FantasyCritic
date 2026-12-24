<template>
  <b-popover :title="title" teleport-to="body">
    <template #target>
      <font-awesome-icon color="white" size="lg" :icon="icon" />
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
    title: { type: String, required: true }
  }
});
</script>
