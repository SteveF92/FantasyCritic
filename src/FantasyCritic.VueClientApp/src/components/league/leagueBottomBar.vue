<template>
  <!-- A visitor: anyone without a publisher who isn't the manager. -->
  <template v-if="!userPublisher && !isManager">
    <sidebarBarItem :action="actions.leagueHistory(requiredLeagueYear)" />
    <sidebarBarItem :action="actions.leagueOptions(requiredLeagueYear)" />
    <sidebarBarItem v-if="requiredLeague.years.length > 2" :action="actions.allTimeStats(requiredLeague)" />
  </template>

  <template v-else-if="yearIsFinished">
    <sidebarBarItem v-if="userPublisher" :action="actions.myPublisher(userPublisher)" />
    <sidebarBarItem v-if="isManager && canStartNewYear" :action="actions.startNewYear(requiredLeagueYear)" />
    <sidebarBarItem :action="actions.leagueHistory(requiredLeagueYear)" />
    <sidebarBarItem v-if="requiredLeague.years.length > 2" :action="actions.allTimeStats(requiredLeague)" />
    <sidebarBarItem :action="actions.leagueOptions(requiredLeagueYear)" />
  </template>

  <!-- A manager drafts for whoever is next, unless that's them. -->
  <template v-else-if="activeDraft">
    <sidebarBarItem v-if="userPublisher" :action="actions.myPublisher(userPublisher)" />
    <sidebarBarItem v-if="isManager && !userIsNextInDraft" :action="actions.managerDraftPick(activeDraft)" />
    <sidebarBarItem v-else :action="actions.playerDraftPick(activeDraft, userIsNextInDraft)" />
    <sidebarBarItem v-if="userPublisher" :action="actions.watchlist()" />
    <sidebarBarItem v-if="isManager" :action="actions.setPause(activeDraft)" />
    <sidebarBarItem v-else :action="actions.setAutoDraft()" />
  </template>

  <template v-else-if="!playStarted">
    <sidebarBarItem v-if="userPublisher" :action="actions.myPublisher(userPublisher)" />
    <sidebarBarItem v-if="userPublisher" :action="actions.watchlist()" />
    <template v-if="isManager">
      <sidebarBarItem :action="actions.invitePlayer()" />
      <sidebarBarItem v-if="readyToSetDraftOrder" :action="actions.editDraftOrder()" />
      <sidebarBarItem v-else :action="actions.manageDrafts(requiredLeagueYear)" />
    </template>
    <template v-else>
      <sidebarBarItem v-if="hasPendingOrActiveDraft" :action="actions.setAutoDraft()" />
      <sidebarBarItem :action="actions.leagueOptions(requiredLeagueYear)" />
    </template>
  </template>

  <!-- In season, for a player, manager or not. -->
  <template v-else-if="userPublisher">
    <sidebarBarItem :action="actions.myPublisher(userPublisher)" />
    <template v-if="biddingAllowed">
      <sidebarBarItem :action="actions.placeBid()" />
      <sidebarBarItem :action="actions.currentBids()" />
    </template>
    <sidebarBarItem :action="actions.watchlist()" />
  </template>

  <!-- In season, for a manager who doesn't play. -->
  <template v-else>
    <sidebarBarItem :action="actions.postMessage()" />
    <sidebarBarItem :action="actions.changeLeagueOptions(requiredLeagueYear, yearIsFinished)" />
    <sidebarBarItem :action="actions.leagueHistory(requiredLeagueYear)" />
    <sidebarBarItem v-if="requiredLeague.years.length > 2" :action="actions.allTimeStats(requiredLeague)" />
  </template>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapState } from 'pinia';

import { useLeagueStore } from '@/store/leagueStore';
import { leagueSidebarActions } from '@/utilities/leagueSidebarActions';
import SidebarBarItem from '@/components/generic/sidebarBarItem.vue';

// The League page's phone bar: the few actions that matter most to this person in this phase, My Publisher always at
// the far left when there is one. The layout shows the first four; the sidebar's sheet has the rest.
export default defineComponent({
  components: {
    SidebarBarItem
  },
  setup() {
    return { actions: leagueSidebarActions };
  },
  computed: {
    ...mapState(useLeagueStore, [
      'requiredLeague',
      'requiredLeagueYear',
      'userPublisher',
      'isManager',
      'activeDraft',
      'userIsNextInDraft',
      'playStarted',
      'yearIsFinished',
      'readyToSetDraftOrder',
      'hasPendingOrActiveDraft',
      'biddingAllowed',
      'canStartNewYear'
    ])
  }
});
</script>
