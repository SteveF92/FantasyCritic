<template>
  <h1>Woops!</h1>
  <h2>There isn't a page here.</h2>
  <b-button variant="primary" :to="{ name: 'welcome' }">Go back home</b-button>
</template>
<script lang="ts">
import { defineComponent } from 'vue';

definePage({
  name: 'notFound',
  path: '/:pathMatch(.*)*',
  meta: {
    title: 'Page Not Found',
    isPublic: true
  }
});

export default defineComponent({});
</script>
