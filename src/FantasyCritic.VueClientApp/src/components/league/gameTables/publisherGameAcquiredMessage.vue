<template>
  <span>
    <template v-if="publisherGame.overallPickNumber">
      Drafted {{ ordinal_suffix_of(publisherGame.overallPickNumber) }}
      <template v-if="draft">in {{ draft.name }}</template>
    </template>
    <template v-else-if="publisherGame.bidAmount || publisherGame.bidAmount === 0">Picked up for ${{ publisherGame.bidAmount }}</template>
    <template v-else-if="publisherGame.acquiredInTradeID">Acquired in a trade</template>
    <template v-else>Acquired</template>
    on {{ formatLongDate(publisherGame.timestamp) }}
  </span>
</template>

<script lang="ts">
import { defineComponent, type PropType } from 'vue';

import type { LeagueDraftViewModel, PublisherGameViewModel } from '@/api/clients';
import { formatLongDate, ordinal_suffix_of } from '@/globalFunctions';

export default defineComponent({
  props: {
    publisherGame: { type: Object as PropType<PublisherGameViewModel>, required: true },
    drafts: { type: Array as PropType<LeagueDraftViewModel[]>, required: true }
  },
  computed: {
    // Only named when the league has more than one.
    draft(): LeagueDraftViewModel | undefined {
      return this.drafts.length >= 2 ? this.drafts.find((draft) => draft.draftID === this.publisherGame.draftID) : undefined;
    }
  },
  methods: {
    formatLongDate,
    ordinal_suffix_of
  }
});
</script>
