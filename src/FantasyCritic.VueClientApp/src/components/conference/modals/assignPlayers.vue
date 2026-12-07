<template>
  <responsiveModal id="assignPlayers" ref="modal" v-slot="{ isFullScreen }" title="Assign Players" size="xl" no-footer @show="initialize">
    <p>
      This form allows you to assign each of your conference's players to a league. If you want a player to be in more than one league, you'll need to do that manually by inviting them to the league
      directly, using the normal (non-conference) invite system.
    </p>
    <p>If you are getting errors with this form, try using the direct league invite system, as that should handle more complex cases. We're still working out the bugs in the conference system.</p>

    <form @submit.prevent="submitAssignments">
      <div class="assignments" :class="{ 'side-by-side': !isFullScreen }">
        <section class="unassigned-players" aria-labelledby="unassigned-players-heading">
          <div class="list-header">
            <h3 id="unassigned-players-heading">Unassigned Players</h3>
            <span class="badge text-bg-secondary">{{ unassignedPlayers.length }}</span>
          </div>
          <assignedPlayerList v-model:players="unassignedPlayers" :leagues="leagues" :disabled="submit.isBusy" :use-dropdowns="isFullScreen" @move="(player, to) => movePlayer(player, null, to)" />
        </section>

        <div class="leagues">
          <section v-for="league in leagues" :key="league.leagueID" :aria-labelledby="`assign-league-${league.leagueID}`">
            <div class="list-header">
              <button
                v-if="!league.draftStarted"
                type="button"
                class="font-awesome-button"
                :aria-label="league.locked ? `Unlock ${league.leagueName}` : `Lock ${league.leagueName}`"
                :disabled="submit.isBusy"
                v-b-popover.hover.focus.top="league.locked ? 'Unlock league (Enables Player Re-Assignment)' : 'Lock League (Enables Drafting)'"
                @click="setLockStatus(league, !league.locked)">
                <font-awesome-icon :icon="league.locked ? 'lock' : 'lock-open'" fixed-width />
              </button>
              <span v-else v-b-popover.hover.top="'League has already started drafting'" class="draft-lock">
                <font-awesome-icon icon="lock" fixed-width />
                <span class="visually-hidden">League has already started drafting</span>
              </span>
              <h3 :id="`assign-league-${league.leagueID}`" class="text-primary">{{ league.leagueName }}</h3>
              <span class="badge text-bg-secondary">{{ league.players.length }}</span>
              <button
                type="button"
                class="font-awesome-button"
                :aria-label="league.collapsed ? `Expand ${league.leagueName}` : `Collapse ${league.leagueName}`"
                :aria-expanded="!league.collapsed"
                @click="league.collapsed = !league.collapsed">
                <font-awesome-icon :icon="league.collapsed ? 'plus-circle' : 'minus-circle'" />
              </button>
            </div>
            <assignedPlayerList
              v-if="!league.collapsed"
              v-model:players="league.players"
              :league-id="league.leagueID"
              :leagues="leagues"
              :locked="league.locked"
              :disabled="submit.isBusy"
              :use-dropdowns="isFullScreen"
              @move="(player, to) => movePlayer(player, league.leagueID, to)" />
          </section>
        </div>
      </div>

      <div class="actions" :class="{ 'full-screen': isFullScreen }">
        <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true">{{ submit.errorInfo }}</b-alert>
        <div class="button-row flex-nowrap">
          <b-button variant="secondary" :disabled="!canSubmit" @click="resetChanges">Reset Changes</b-button>
          <b-button type="submit" variant="primary" class="flex-grow-1" :disabled="!canSubmit">Assign Players to Leagues</b-button>
        </div>
      </div>
    </form>
  </responsiveModal>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapActions, mapState } from 'pinia';

import { conferenceClient, type AssignLeaguePlayersRequest, type ConferenceYearPlayerViewModel, type SetConferenceLeagueLockStatusRequest } from '@/api/clients';
import { useConferenceStore } from '@/store/conferenceStore';
import type { AssignedPlayer, LeagueAssignment } from '@/types/leagueAssignment';
import AssignedPlayerList from '@/components/conference/assignedPlayerList.vue';
import ResponsiveModal from '@/components/generic/responsiveModal.vue';
import { useRequest } from '@/composables/useRequest';

interface AssignPlayersData {
  unassignedPlayers: AssignedPlayer[];
  leagues: LeagueAssignment[];
  // Each league's players as the lists were last filled.
  savedAssignments: Record<string, string[]>;
}

export default defineComponent({
  components: {
    AssignedPlayerList,
    ResponsiveModal
  },
  setup() {
    return { submit: useRequest() };
  },
  data(): AssignPlayersData {
    return {
      unassignedPlayers: [],
      leagues: [],
      savedAssignments: {}
    };
  },
  computed: {
    ...mapState(useConferenceStore, ['requiredConference', 'requiredConferenceYear']),
    hasChanges(): boolean {
      return this.leagues.some((league) => {
        const saved = this.savedAssignments[league.leagueID];
        return league.players.length !== saved.length || league.players.some((x) => !saved.includes(x.userID));
      });
    },
    canSubmit(): boolean {
      return this.hasChanges && !this.submit.isBusy;
    }
  },
  methods: {
    ...mapActions(useConferenceStore, ['notifyAction', 'refreshConferenceYear']),
    initialize(): void {
      const leagues = this.requiredConferenceYear.leagueYears.map((leagueYear) => ({
        leagueID: leagueYear.leagueID,
        leagueName: leagueYear.leagueName,
        locked: leagueYear.conferenceLocked,
        draftStarted: leagueYear.draftStarted,
        collapsed: false,
        players: []
      }));
      this.fillLists(leagues);
      this.submit.reset();
    },
    resetChanges(): void {
      this.fillLists(this.leagues);
      this.submit.reset();
    },
    fillLists(leagues: LeagueAssignment[]): void {
      const players = this.requiredConferenceYear.playersForYear;
      const getEntries = (listID: string, inList: (player: ConferenceYearPlayerViewModel) => boolean): AssignedPlayer[] =>
        players.filter(inList).map((x) => ({ entryID: `${listID}-${x.userID}`, userID: x.userID, displayName: x.displayName }));

      this.unassignedPlayers = getEntries('unassigned', (x) => x.leaguesActiveIn.length === 0);
      this.leagues = leagues.map((league) => ({ ...league, players: getEntries(league.leagueID, (x) => x.leaguesActiveIn.includes(league.leagueID)) }));
      this.savedAssignments = this.getAssignments();
    },
    getAssignments(): Record<string, string[]> {
      return Object.fromEntries(this.leagues.map((league) => [league.leagueID, league.players.map((x) => x.userID)]));
    },
    movePlayer(player: AssignedPlayer, fromLeagueID: string | null, toLeagueID: string | null): void {
      const from = this.getPlayers(fromLeagueID);
      from.splice(from.indexOf(player), 1);
      this.getPlayers(toLeagueID).push(player);
    },
    getPlayers(leagueID: string | null): AssignedPlayer[] {
      return this.leagues.find((x) => x.leagueID === leagueID)?.players ?? this.unassignedPlayers;
    },
    async setLockStatus(league: LeagueAssignment, locked: boolean): Promise<void> {
      // The server refuses changes to a locked league, so what's been moved is saved before it's locked.
      const savesFirst = locked && this.hasChanges;
      if (savesFirst && !(await this.saveAssignments())) {
        return;
      }

      const request: SetConferenceLeagueLockStatusRequest = {
        conferenceID: this.requiredConference.conferenceID,
        year: this.requiredConferenceYear.year,
        leagueID: league.leagueID,
        locked
      };

      const result = await this.submit.makeRequest(() => conferenceClient.setConferenceLeagueLockStatus(request), 'Something went wrong when changing the lock status.');
      if (result.ok) {
        league.locked = locked;
      }

      if (savesFirst) {
        await this.notifyAssignmentsSaved();
      } else if (result.ok) {
        await this.refreshConferenceYear();
      }
    },
    async submitAssignments(): Promise<void> {
      if (!this.canSubmit || !(await this.saveAssignments())) {
        return;
      }

      (this.$refs.modal as InstanceType<typeof ResponsiveModal> | undefined)?.hide();
      await this.notifyAssignmentsSaved();
    },
    async saveAssignments(): Promise<boolean> {
      const leagueAssignments = this.getAssignments();
      const request: AssignLeaguePlayersRequest = {
        conferenceID: this.requiredConference.conferenceID,
        year: this.requiredConferenceYear.year,
        leagueAssignments
      };

      const result = await this.submit.makeRequest(() => conferenceClient.assignLeaguePlayers(request), 'Something went wrong when assigning the players.');
      if (result.ok) {
        this.savedAssignments = leagueAssignments;
      }
      return result.ok;
    },
    async notifyAssignmentsSaved(): Promise<void> {
      await this.notifyAction('Player Assignments have been updated.');
    }
  }
});
</script>

<style scoped>
.assignments,
.leagues {
  display: grid;
  gap: 1rem;
}

/* The players in no league stay in view beside the leagues they're dragged to. */
.side-by-side {
  grid-template-columns: 15rem 1fr;
  align-items: start;
}

.side-by-side .leagues {
  grid-template-columns: repeat(auto-fill, minmax(13rem, 1fr));
}

.side-by-side .unassigned-players {
  position: sticky;
  top: 0;
  max-height: calc(100vh - 6rem);
  overflow-y: auto;
}

.list-header {
  display: flex;
  align-items: center;
  gap: 0.5rem;
  margin-bottom: 0.375rem;
}

.list-header h3 {
  flex: 1 1 0;
  min-width: 0;
  margin-bottom: 0;
  overflow-wrap: anywhere;
  font-size: 1.125rem;
}

.draft-lock {
  position: relative;
  opacity: 0.5;
}

/* Kept in view at the bottom of a long list. The margins take back the modal's padding, so nothing shows around it. */
.actions {
  position: sticky;
  bottom: 0;
  z-index: 1;
  margin: 0 -1rem -1rem;
  padding: 1rem;
  background-color: var(--bs-modal-bg);
}

/* Full screen it's the modal's body that scrolls, and sticking to its bottom would leave its padding below. */
.actions.full-screen {
  bottom: -1rem;
}
</style>
