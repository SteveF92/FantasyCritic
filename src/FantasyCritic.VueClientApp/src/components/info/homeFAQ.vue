<template>
  <collapseCard default-visible>
    <template #header>Why should I play FantasyCritic?</template>
    <template #body>
      <p>It’s a great catalyst for discussing video games with your friends, and gets everyone invested in checking out the year’s best video games.</p>
    </template>
  </collapseCard>
  <collapseCard>
    <template #header>Does this cost money?</template>
    <template #body>
      <p>
        Fantasy Critic is free to use. However, if you are able to, we would love it if you would support us on Patreon. Doing so will get you access to special rewards, including
        <router-link :to="{ name: 'fantasyCriticPlus' }">Fantasy Critic Plus.</router-link>
      </p>
    </template>
  </collapseCard>
  <collapseCard>
    <template #header>How many players can be in a league?</template>
    <template #body>
      <p>Anywhere from 2 to 20. Somewhere between 4 and 10 is probably optimal, and I'd be apprehensive about going over 14, but you can do it.</p>
    </template>
  </collapseCard>
  <collapseCard>
    <template #header>How long does a league last?</template>
    <template #body>
      <p>
        Each calendar year is one “game” of Fantasy Critic. Everyone starts fresh with a new roster at the start of each new year, but you are free to keep playing in the same league with the same
        people year after year.
      </p>
    </template>
  </collapseCard>
</template>

<script lang="ts">
import { defineComponent } from 'vue';

import CollapseCard from '@/components/generic/collapseCard.vue';

export default defineComponent({
  components: {
    CollapseCard
  }
});
</script>
