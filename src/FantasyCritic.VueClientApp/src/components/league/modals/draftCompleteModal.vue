<template>
  <b-modal id="draft-complete-modal" ref="draftCompleteModalRef" title="Draft Complete!" ok-only>
    <template v-if="requiredLeagueYear.league.userIsInLeague && hasAnotherDraft">
      <p v-if="requiredLeagueYear.enableBids">
        This draft is complete! Your league is set up as a multi-draft league that allows bids between drafts, so think carefully about how you want to use your budget vs what games you might want to
        grab in the next draft!
      </p>
      <p v-else>This draft is complete! Your league is set up as a multi-draft league with no bids in between drafts, so you're good to sit tight until the next draft is scheduled!</p>
    </template>
    <p v-else-if="requiredLeagueYear.league.userIsInLeague && requiredLeagueYear.enableBids && !oneShotMode">
      The draft is complete! From here you can make bids for games that were not drafted, however, you may want to hold onto your available budget until later in the year!
    </p>
    <p v-else>The draft is complete!</p>
  </b-modal>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapState } from 'pinia';
import type { BModal } from 'bootstrap-vue-next';

import { useLeagueStore } from '@/store/leagueStore';

export default defineComponent({
  computed: {
    ...mapState(useLeagueStore, ['requiredLeagueYear', 'oneShotMode']),
    hasAnotherDraft(): boolean {
      return this.requiredLeagueYear.drafts.some((x) => !x.playStarted);
    }
  },
  methods: {
    show(): void {
      (this.$refs.draftCompleteModalRef as InstanceType<typeof BModal> | undefined)?.show();
    }
  }
});
</script>
