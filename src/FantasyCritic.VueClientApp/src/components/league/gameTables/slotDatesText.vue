<template>
  <p v-if="openingDate && openingDate > today">This slot will open up on {{ formatDateLong(openingDate) }}.</p>
  <p v-else-if="openingDate">This slot opened up on {{ formatDateLong(openingDate) }}.</p>
  <p v-if="closingDate && closingDate > today">This slot must be filled before {{ formatDateLong(closingDate) }}.</p>
  <p v-else-if="closingDate">This slot became locked on {{ formatDateLong(closingDate) }}.</p>
</template>

<script lang="ts">
import { defineComponent } from 'vue';

import { getEasternToday } from '@/utilities/easternToday';
import { formatDateLong } from '@/utilities/formatters';

// When a slot can first be filled, and when it no longer can. Each date is worded for being ahead, then for having passed.
export default defineComponent({
  props: {
    openingDate: { type: String, default: undefined },
    closingDate: { type: String, default: undefined }
  },
  computed: {
    today(): string {
      return getEasternToday();
    }
  },
  methods: {
    formatDateLong
  }
});
</script>
