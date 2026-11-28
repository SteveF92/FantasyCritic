<template>
  <div class="col-md-10 offset-md-1 col-sm-12">
    <h1>Woops!</h1>
    <h2>There isn't a page here.</h2>
    <b-button variant="primary" :to="{ name: 'welcome' }">Go back home</b-button>
  </div>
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
