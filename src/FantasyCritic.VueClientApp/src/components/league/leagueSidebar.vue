<template>
  <div class="league-sidebar">
    <sidebarSection>
      <sidebarItem v-if="isManager && canStartNewYear" :action="actions.startNewYear(requiredLeagueYear)" />
      <sidebarItem v-if="userPublisher" :action="actions.myPublisher(userPublisher)" />
      <sidebarItem v-if="requiredLeague.years.length > 2" :action="actions.allTimeStats(requiredLeague)" />
      <sidebarItem v-if="royale && 'link' in royale" :action="actions.royaleGroup(royale.link)" />
      <sidebarItem v-else-if="royale" :action="actions.enableRoyale(royale.enable, royale.busy)" />
      <sidebarItem :action="actions.leagueHistory(requiredLeagueYear)" />
      <sidebarItem :action="actions.leagueOptions(requiredLeagueYear)" />
    </sidebarSection>

    <!-- Bids, trades and drops are allowed only once the first draft is done and while no draft is running. Player
         Actions starts open, so its items show in the rail too. -->
    <sidebarSection v-if="userPublisher">
      <sidebarActionGroup v-if="!yearIsFinished" text="Player Actions" :icon="{ fontAwesome: 'gamepad' }" start-expanded>
        <sidebarItem v-if="activeDraft" :action="actions.playerDraftPick(activeDraft, userIsNextInDraft)" />
        <sidebarItem :action="actions.watchlist()" />
        <sidebarItem v-if="biddingAllowed" :action="actions.placeBid()" />
        <sidebarItem v-if="counterPickBiddingAllowed" :action="actions.placeCounterPickBid()" />
        <sidebarItem v-if="biddingAllowed" :action="actions.currentBids()" />
        <template v-if="tradesAllowed">
          <sidebarItem :action="actions.proposeTrade()" />
          <sidebarItem :action="actions.activeTrades()" />
        </template>
        <sidebarItem v-if="dropsAllowed" :action="actions.dropGame()" />
        <sidebarItem v-if="superDropsAllowed && userPublisher.superDropsAvailable > 0" :action="actions.useSuperDrop()" />
        <sidebarItem v-if="dropsAllowed" :action="actions.pendingDrops()" />
        <sidebarItem v-if="hasPendingOrActiveDraft" :action="actions.setAutoDraft()" />
      </sidebarActionGroup>
      <sidebarActionGroup text="My Publisher Settings" :icon="{ fontAwesome: 'user-gear' }">
        <sidebarItem :action="actions.changePublisherName()" />
        <template v-if="isPlusUser">
          <sidebarItem :action="actions.changePublisherIcon()" />
          <sidebarItem :action="actions.changePublisherSlogan()" />
        </template>
      </sidebarActionGroup>
    </sidebarSection>

    <sidebarSection v-if="isManager && activeDraft">
      <sidebarItem :action="actions.managerDraftPick(activeDraft)" />
      <sidebarItem :action="actions.setPause(activeDraft)" />
      <sidebarItem :action="actions.undoLastDraftAction(activeDraft)" />
      <sidebarItem :action="actions.skipCurrentPick(activeDraft)" />
      <sidebarItem :action="actions.resetDraft()" />
      <sidebarItem :action="actions.managerSetAutoDraft()" />
    </sidebarSection>

    <!-- Setting the league up, before the draft. -->
    <sidebarSection v-if="isManager && !playStarted">
      <sidebarItem :action="actions.invitePlayer()" />
      <sidebarItem v-if="readyToSetDraftOrder" :action="actions.editDraftOrder()" />
      <sidebarItem v-if="!yearIsFinished" :action="actions.manageDrafts(requiredLeagueYear)" />
      <sidebarItem :action="actions.manageActivePlayers()" />
      <sidebarItem v-if="hasPendingOrActiveDraft" :action="actions.managerSetAutoDraft()" />
    </sidebarSection>

    <sidebarSection>
      <sidebarItem v-if="requiredLeagueYear.drafts.length >= 2" :action="actions.draftSchedule()" />
      <sidebarActionGroup v-if="!isManager || yearIsFinished" text="Overrides" :icon="{ fontAwesome: 'screwdriver-wrench' }">
        <sidebarItem :action="actions.eligibilityOverrides()" />
        <sidebarItem :action="actions.tagOverrides()" />
      </sidebarActionGroup>
    </sidebarSection>

    <!-- The rest of the manager's actions, less any already shown above. -->
    <sidebarSection v-if="isManager">
      <sidebarActionGroup text="League Management" :icon="{ fontAwesome: 'gear' }">
        <sidebarItem :action="actions.postMessage()" />
        <sidebarItem :action="actions.changeGeneralLeagueOptions(requiredLeagueYear)" />
        <sidebarItem v-if="!yearIsFinished" :action="actions.changeYearSpecificOptions(requiredLeagueYear)" />
        <template v-if="playStarted">
          <sidebarItem v-if="!yearIsFinished" :action="actions.manageDrafts(requiredLeagueYear)" />
          <sidebarItem v-if="readyToSetDraftOrder" :action="actions.editDraftOrder()" />
        </template>
        <sidebarItem v-if="postDraftPlayable" :action="actions.specialAuctions()" />
        <sidebarItem v-if="hasOtherPlayers" :action="actions.promoteManager()" />
        <sidebarItem v-if="firstDraftFinished && yearIsFinished" :action="actions.setUnderReview(requiredLeagueYear)" />
      </sidebarActionGroup>
      <sidebarActionGroup text="Player Management" :icon="{ fontAwesome: 'users' }">
        <sidebarItem v-if="playStarted" :action="actions.invitePlayer()" />
        <sidebarItem v-if="!playStarted && playersWithoutPublishers.length > 0" :action="actions.createPublisherForUser()" />
        <sidebarItem v-if="playStarted && !activeDraft && hasPendingOrActiveDraft" :action="actions.managerSetAutoDraft()" />
        <sidebarItem v-if="!yearIsFinished" :action="actions.editPublishers()" />
        <template v-if="postDraftEditable">
          <sidebarItem :action="actions.addPublisherGame()" />
          <sidebarItem :action="actions.removePublisherGame()" />
        </template>
        <sidebarItem v-if="postDraftEditable || activeDraft" :action="actions.associateUnlinkedGame()" />
        <template v-if="!yearIsFinished && !activeDraft">
          <sidebarItem :action="actions.reassignPublisher()" />
          <sidebarItem v-if="disconnectablePublishers.length > 0" :action="actions.disconnectPlayer()" />
          <sidebarItem v-if="hasPublisherWithNoPlayer" :action="actions.removePublisher()" />
        </template>
        <sidebarItem v-if="hasOtherPlayers" :action="actions.removePlayer()" />
      </sidebarActionGroup>
      <sidebarActionGroup v-if="!yearIsFinished || postDraftEditable" text="Override Actions" :icon="{ fontAwesome: 'screwdriver-wrench' }">
        <template v-if="postDraftEditable">
          <sidebarItem :action="actions.scoreGameManually()" />
        </template>
        <sidebarItem v-if="!yearIsFinished" :action="actions.overrideWillNotRelease()" />
        <template v-if="!yearIsFinished">
          <sidebarItem :action="actions.manageEligibilityOverrides()" />
          <sidebarItem :action="actions.manageTagOverrides()" />
        </template>
      </sidebarActionGroup>
    </sidebarSection>
  </div>
</template>

<script lang="ts">
import { defineComponent, type PropType } from 'vue';
import { mapState } from 'pinia';

import { useAuthStore } from '@/store/authStore';
import { useLeagueStore } from '@/store/leagueStore';
import { leagueSidebarActions, type LeagueRoyale } from '@/utilities/leagueSidebarActions';
import SidebarActionGroup from '@/components/generic/sidebarActionGroup.vue';
import SidebarItem from '@/components/generic/sidebarItem.vue';
import SidebarSection from '@/components/generic/sidebarSection.vue';

// The League page's sidebar: a new year to start, you and the league's own pages, what you can do as a player and your
// publisher's settings, the manager's draft controls or setup, the draft schedule and overrides, then the rest of the
// manager's actions in groups. Each action shows in one place at a time.
export default defineComponent({
  components: {
    SidebarActionGroup,
    SidebarItem,
    SidebarSection
  },
  props: {
    // The league's Royale group, which the page finds.
    royale: { type: [Object, null] as PropType<LeagueRoyale>, required: true }
  },
  setup() {
    return { actions: leagueSidebarActions };
  },
  computed: {
    ...mapState(useAuthStore, ['isPlusUser']),
    ...mapState(useLeagueStore, [
      'requiredLeague',
      'requiredLeagueYear',
      'publishers',
      'playersWithoutPublishers',
      'disconnectablePublishers',
      'userPublisher',
      'isManager',
      'activeDraft',
      'userIsNextInDraft',
      'playStarted',
      'firstDraftFinished',
      'yearIsFinished',
      'readyToSetDraftOrder',
      'hasPendingOrActiveDraft',
      'biddingAllowed',
      'counterPickBiddingAllowed',
      'tradesAllowed',
      'dropsAllowed',
      'superDropsAllowed',
      'postDraftPlayable',
      'postDraftEditable',
      'canStartNewYear'
    ]),
    hasOtherPlayers(): boolean {
      return (this.requiredLeague.players ?? []).some((x) => x.userID !== this.requiredLeague.leagueManager.userID);
    },
    hasPublisherWithNoPlayer(): boolean {
      return (this.publishers ?? []).some((x) => !x.userID);
    }
  }
});
</script>

<style scoped>
.league-sidebar {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
}
</style>
