<template>
  <header class="page-header">
    <h1>Woops!</h1>
  </header>
  <p>There isn't a page here.</p>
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
