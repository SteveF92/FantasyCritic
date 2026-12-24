<template>
  <div v-if="userPublisher && userHasAutoDraft" class="alert alert-info">
    <span v-if="userPublisher.autoDraftMode === 'All'">You have Auto Draft enabled. The site will select your games and counter picks when it is your turn.</span>
    <span v-else>You have Auto Draft enabled for standard games. The site will select standard games for you, but you will need to draft counter picks yourself.</span>
    <div v-if="userPublisher.onlyAutoDraftFromWatchlist" class="mt-1">Only games on your watchlist will be considered. If none are available, you will need to pick manually.</div>
  </div>
  <div v-if="activeDraft?.draftIsPaused" class="alert alert-danger">
    <template v-if="isManager">
      The draft has been paused. You can undo games that have been drafted.
      <b-button v-b-modal="'set-pause-modal'" variant="success" class="ms-2">Resume Draft</b-button>
    </template>
    <template v-else>The draft has been paused. Speak to your league manager for details.</template>
  </div>
  <template v-if="activeDraft?.draftIsActive && nextPublisherUp">
    <div v-if="userIsNextInDraft" class="alert alert-success draft-header">
      <div>
        <div v-if="activeDraft.draftingCounterPicks">It's time to draft Counter Picks!</div>
        <div v-else>The draft is currently in progress!</div>
        <div><strong>It is your turn to draft!</strong></div>
        <recentlySkippedPicksMessage v-if="activeDraft.skippedPicksSinceLastRealPick.length > 0" :skipped-picks="activeDraft.skippedPicksSinceLastRealPick" class="d-block mt-1" />
      </div>
      <div>
        <b-button v-if="activeDraft.draftingCounterPicks" v-b-modal="'player-draft-counter-pick-form'" variant="primary">Draft Counter Pick</b-button>
        <b-button v-else v-b-modal="'player-draft-game-form'" variant="primary">Draft Game</b-button>
      </div>
    </div>
    <div v-else class="alert alert-info">
      <div v-if="activeDraft.draftingCounterPicks">It's time to draft Counter Picks!</div>
      <div v-else>The draft is currently in progress!</div>
      <div>
        Next to draft:
        <strong>{{ nextPublisherUp.publisherName }}</strong>
      </div>
      <recentlySkippedPicksMessage v-if="activeDraft.skippedPicksSinceLastRealPick.length > 0" :skipped-picks="activeDraft.skippedPicksSinceLastRealPick" class="d-block mt-1" />
      <div v-if="isManager">To select the next player's game for them, select 'Draft Game for Next Player' in the sidebar!</div>
    </div>
  </template>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapState } from 'pinia';

import { useLeagueStore } from '@/store/leagueStore';
import RecentlySkippedPicksMessage from '@/components/league/recentlySkippedPicksMessage.vue';

export default defineComponent({
  components: {
    RecentlySkippedPicksMessage
  },
  computed: {
    ...mapState(useLeagueStore, ['userPublisher', 'isManager', 'activeDraft', 'nextPublisherUp', 'userIsNextInDraft', 'pendingDraftCalloutVisible']),
    userHasAutoDraft(): boolean {
      if (!this.userPublisher) return false;
      if (this.userPublisher.autoDraftMode === 'Off') return false;
      if (this.activeDraft) return true;
      return this.pendingDraftCalloutVisible;
    }
  }
});
</script>

<style scoped>
.draft-header {
  display: flex;
  gap: 20px;
}
</style>
