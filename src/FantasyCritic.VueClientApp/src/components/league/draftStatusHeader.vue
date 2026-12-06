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
        <div v-if="skippedPicksMessage" class="mt-1">{{ skippedPicksMessage }}</div>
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
      <div v-if="skippedPicksMessage" class="mt-1">{{ skippedPicksMessage }}</div>
      <div v-if="isManager">To select the next player's game for them, select 'Draft Game for Next Player' under 'Draft Management' in the sidebar!</div>
    </div>
  </template>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapState } from 'pinia';

import { useLeagueStore } from '@/store/leagueStore';

export default defineComponent({
  computed: {
    ...mapState(useLeagueStore, ['userPublisher', 'isManager', 'activeDraft', 'nextPublisherUp', 'userIsNextInDraft', 'pendingDraftCalloutVisible']),
    userHasAutoDraft(): boolean {
      if (!this.userPublisher) return false;
      if (this.userPublisher.autoDraftMode === 'Off') return false;
      if (this.activeDraft) return true;
      return this.pendingDraftCalloutVisible;
    },
    skippedPicksMessage(): string {
      const skips = this.activeDraft?.skippedPicksSinceLastRealPick;
      if (!skips || skips.length === 0) return '';

      const counts: Record<string, number> = {};
      for (const skip of skips) {
        counts[skip.publisherName] = (counts[skip.publisherName] || 0) + 1;
      }

      const distinctNames = Object.keys(counts);

      if (distinctNames.length === 1) {
        const name = distinctNames[0];
        const count = counts[name];
        const hasManual = skips.some((s) => s.publisherName === name && s.isManualSkip);

        if (hasManual) {
          return `${name}'s pick was skipped by the league manager.`;
        }

        if (count === 1) {
          return `${name}'s pick was auto-skipped because they have no open slots.`;
        }

        const timesWord = count === 2 ? 'twice' : `${count} times`;
        return `${name}'s pick was auto-skipped ${timesWord} because they have no open slots.`;
      }

      const nameList = distinctNames.join(', ');
      return `The following players had their draft picks skipped: ${nameList}. See the History page for more information.`;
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
